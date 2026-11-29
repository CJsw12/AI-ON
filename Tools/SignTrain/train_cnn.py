"""손 이미지(<사람>/<세션>_images/<시도>-<번호>-<L|R>-<글자>.jpg)로 이미지 CNN을 전이학습하고 CPU/GPU 시간을 잰다.

사용: python train_cnn.py --data <녹화 폴더> --device cuda --arch mobilenet_v3_small
평가는 시도 단위로 나눈다(마지막 --test-trials 개 시도 = 검증). 참여자가 한 명이면 같은 사람 안의 수치이므로
사람 단위 일반화 성능이 아니다. 참여자가 2명 이상이면 --holdout-person 으로 사람 단위 평가를 쓴다.
학습된 가중치(.pt)는 저장소에 커밋하지 않는다(--out 은 저장소 밖 경로).
"""
import argparse, json, random, re, sys, time
from collections import Counter, defaultdict
from pathlib import Path

import numpy as np
import torch
from PIL import Image
from torch import nn
from torchvision import models

if hasattr(sys.stdout, 'reconfigure'):
    sys.stdout.reconfigure(encoding='utf-8')

NAME = re.compile(r'^(\d+)-(\d+)-([LR])-(.+)\.jpg$')
MEAN = torch.tensor([0.485, 0.456, 0.406]).view(1, 3, 1, 1)
STD = torch.tensor([0.229, 0.224, 0.225]).view(1, 3, 1, 1)


def load_images(root, size):
    items = []
    for path in sorted(Path(root).glob('*/*_images/*.jpg')):
        m = NAME.match(path.name)
        if not m:
            continue
        person = path.relative_to(root).parts[0]
        image = Image.open(path).convert('RGB').resize((size, size))
        items.append((person, path.parent.name, int(m.group(1)), m.group(3), m.group(4), np.asarray(image)))
    if not items:
        raise SystemExit('이미지가 없습니다. 폴더 구조: <녹화 폴더>/<가명>/<세션>_images/*.jpg')
    return items


def split(items, test_trials, holdout):
    if holdout:
        train = [i for i in items if i[0] != holdout]
        test = [i for i in items if i[0] == holdout]
    else:
        last = defaultdict(set)
        for i in items:
            last[i[4]].add(i[2])
        cut = {label: sorted(t)[-test_trials:] for label, t in last.items()}
        train = [i for i in items if i[2] not in cut[i[4]]]
        test = [i for i in items if i[2] in cut[i[4]]]
    return train, test


def tensors(items, index):
    x = torch.from_numpy(np.stack([i[5] for i in items])).permute(0, 3, 1, 2).contiguous()   # uint8, N x 3 x H x W
    y = torch.tensor([index[i[4]] for i in items], dtype=torch.long)
    return x, y


def normalize(x, device):
    return ((x.to(device).float() / 255) - MEAN.to(device)) / STD.to(device)


def augment(x, generator):
    # 손 좌우를 뒤집으면 왼손/오른손 의미가 바뀌므로 뒤집지 않는다. 밝기·대비·작은 이동만 쓴다.
    n = x.shape[0]
    brightness = (torch.rand(n, 1, 1, 1, device=x.device, generator=generator) - .5) * .4
    contrast = 1 + (torch.rand(n, 1, 1, 1, device=x.device, generator=generator) - .5) * .4
    x = (x * contrast + brightness)
    dx, dy = random.randint(-12, 12), random.randint(-12, 12)
    return torch.roll(x, shifts=(dy, dx), dims=(2, 3))


def build(arch, classes, pretrained):
    if arch == 'mobilenet_v3_small':
        net = models.mobilenet_v3_small(weights=models.MobileNet_V3_Small_Weights.DEFAULT if pretrained else None)
        net.classifier[-1] = nn.Linear(net.classifier[-1].in_features, classes)
    elif arch == 'efficientnet_b0':
        net = models.efficientnet_b0(weights=models.EfficientNet_B0_Weights.DEFAULT if pretrained else None)
        net.classifier[-1] = nn.Linear(net.classifier[-1].in_features, classes)
    else:
        raise SystemExit('지원하지 않는 모델: ' + arch)
    return net


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--data', required=True)
    p.add_argument('--device', choices=['cpu', 'cuda'], default='cuda')
    p.add_argument('--arch', choices=['mobilenet_v3_small', 'efficientnet_b0'], default='mobilenet_v3_small')
    p.add_argument('--epochs', type=int, default=8)
    p.add_argument('--batch', type=int, default=32)
    p.add_argument('--lr', type=float, default=1e-3)
    p.add_argument('--size', type=int, default=224)
    p.add_argument('--seed', type=int, default=1)
    p.add_argument('--test-trials', type=int, default=3)
    p.add_argument('--holdout-person', default='')
    p.add_argument('--no-pretrained', action='store_true')
    p.add_argument('--threads', type=int, default=8)
    p.add_argument('--out', default='')
    p.add_argument('--report', default='')
    a = p.parse_args()
    torch.manual_seed(a.seed)
    random.seed(a.seed)
    torch.set_num_threads(a.threads)
    device = torch.device(a.device)
    items = load_images(a.data, a.size)
    labels = sorted({i[4] for i in items})
    index = {l: i for i, l in enumerate(labels)}
    train, test = split(items, a.test_trials, a.holdout_person)
    xtr, ytr = tensors(train, index)
    xte, yte = tensors(test, index)
    print(f'images {len(items)} train {len(train)} test {len(test)} labels {labels} people {sorted({i[0] for i in items})}', flush=True)
    net = build(a.arch, len(labels), not a.no_pretrained).to(device)
    opt = torch.optim.AdamW(net.parameters(), lr=a.lr, weight_decay=1e-4)
    gen = torch.Generator(device=device).manual_seed(a.seed)
    if device.type == 'cuda':
        torch.cuda.reset_peak_memory_stats()
    use_amp = device.type == 'cuda'
    times, history = [], []
    for epoch in range(a.epochs):
        start = time.perf_counter()
        net.train()
        order = torch.randperm(len(xtr))
        total = 0.0
        for s in range(0, len(order), a.batch):
            b = order[s:s + a.batch]
            x = augment(normalize(xtr[b], device), gen)
            y = ytr[b].to(device)
            opt.zero_grad()
            with torch.autocast(device_type=device.type, dtype=torch.bfloat16, enabled=use_amp):
                loss = nn.functional.cross_entropy(net(x), y)
            loss.backward()
            opt.step()
            total += loss.item() * len(b)
        if device.type == 'cuda':
            torch.cuda.synchronize()
        elapsed = time.perf_counter() - start
        if epoch > 0:
            times.append(elapsed)
        net.eval()
        pred = []
        with torch.no_grad(), torch.autocast(device_type=device.type, dtype=torch.bfloat16, enabled=use_amp):
            for s in range(0, len(xte), 64):
                pred.append(net(normalize(xte[s:s + 64], device)).argmax(1).cpu())
        pred = torch.cat(pred)
        acc = float((pred == yte).float().mean())
        history.append({'loss': total / len(xtr), 'test_accuracy': acc})
        print(f'epoch {epoch + 1}/{a.epochs} loss {total / len(xtr):.4f} test_acc {acc:.4f} {elapsed:.1f}s', flush=True)
    confusion = defaultdict(Counter)
    for t, q in zip(yte.tolist(), pred.tolist()):
        confusion[labels[t]][labels[q]] += 1
    per = {l: confusion[l][l] / max(1, sum(confusion[l].values())) for l in labels}
    result = {'arch': a.arch, 'device': a.device, 'epochs': a.epochs, 'batch': a.batch, 'train': len(train), 'test': len(test),
              'split': ('holdout ' + a.holdout_person) if a.holdout_person else f'last {a.test_trials} trials per label (same person)',
              'final_test_accuracy': history[-1]['test_accuracy'], 'per_label': {k: round(v, 3) for k, v in per.items()},
              'confusion': {k: dict(v) for k, v in confusion.items()},
              'seconds_per_epoch': sum(times) / len(times) if times else None, 'training_seconds_excl_first_epoch': sum(times),
              'peak_gpu_mb': torch.cuda.max_memory_allocated() / 1e6 if device.type == 'cuda' else None,
              'torch': torch.__version__, 'gpu': torch.cuda.get_device_name(0) if device.type == 'cuda' else None}
    print(json.dumps(result, ensure_ascii=False), flush=True)
    if a.report:
        Path(a.report).write_text(json.dumps(result, ensure_ascii=False, indent=1), encoding='utf-8')
    if a.out:
        torch.save({'state': net.state_dict(), 'labels': labels, 'arch': a.arch}, a.out)


if __name__ == '__main__':
    main()
