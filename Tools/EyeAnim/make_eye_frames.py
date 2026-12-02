"""Pre-render looking-around eye frames for a professor portrait (눈빛 맞추기, professors without an eye video).

MediaPipe Face Landmarker (the webcam's own model, Assets/StreamingAssets/face_landmarker_v2_with_blendshapes.bytes)
finds the eye openings and irises in the neutral portrait. Each frame then pushes the pixels inside each eye
opening toward a look direction with a smooth falloff (a liquify warp): the iris moves, the eye white squeezes on
one side and stretches on the other, and the lids follow a little when looking up or down. Nothing is cut out or
painted in, so the eyes keep the photo's own texture.

Output in Assets/Resources/EyeAnim/:
  <key>_EyeFrames.jpg  atlas: Columns vertical steps (up, middle, down) x Rows horizontal steps (left .. right)
  <key>_Eyes.txt       "crop x y w h" (source pixels) and "grid rows cols"

Run (needs uv; first run downloads mediapipe):
  uv run --python 3.12 --with mediapipe --with opencv-python-headless --with numpy python Tools/EyeAnim/make_eye_frames.py ProfessorShinTransparent
"""
import sys
from pathlib import Path

import cv2
import mediapipe as mp
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
MODEL = ROOT / "Assets/StreamingAssets/face_landmarker_v2_with_blendshapes.bytes"
OUT = ROOT / "Assets/Resources/EyeAnim"
ROWS, COLUMNS = 9, 3              # horizontal look steps (rows), vertical look steps (columns)
REACH_X, REACH_Y = .45, .35       # how far the iris travels, as a share of the eye opening's half width/height

EYES = [  # MediaPipe face mesh: eye opening contour, iris centre
    ([33, 7, 163, 144, 145, 153, 154, 155, 133, 173, 157, 158, 159, 160, 161, 246], 468),
    ([263, 249, 390, 373, 374, 380, 381, 382, 362, 398, 384, 385, 386, 387, 388, 466], 473),
]


def read(path):
    return cv2.imdecode(np.fromfile(str(path), np.uint8), cv2.IMREAD_UNCHANGED)   # cv2.imread fails on Korean paths


def write(path, image, ext, params=()):
    ok, data = cv2.imencode(ext, image, list(params))
    if not ok:
        raise SystemExit(f"could not encode {path}")
    data.tofile(str(path))


def detect(rgb):
    options = mp.tasks.vision.FaceLandmarkerOptions(
        base_options=mp.tasks.BaseOptions(model_asset_buffer=MODEL.read_bytes()),
        running_mode=mp.tasks.vision.RunningMode.IMAGE, num_faces=1)
    with mp.tasks.vision.FaceLandmarker.create_from_options(options) as detector:
        result = detector.detect(mp.Image(image_format=mp.ImageFormat.SRGB, data=np.ascontiguousarray(rgb)))
    if not result.face_landmarks or len(result.face_landmarks[0]) < 478:
        return None
    h, w = rgb.shape[:2]
    return np.array([[p.x * w, p.y * h] for p in result.face_landmarks[0]], dtype=np.float32)


def known_eyes(key):
    """Pupil centres measured earlier (Assets/Scripts/ProfessorMatchEyes.cs), or None."""
    import re
    text = (ROOT / "Assets/Scripts/ProfessorMatchEyes.cs").read_text(encoding="utf-8")
    m = re.search(r'\["' + re.escape(key) + r'"\] = new Entry\([^,]+, [^,]+, new Vector2\(([\d.]+)f, ([\d.]+)f\), new Vector2\(([\d.]+)f, ([\d.]+)f\)', text)
    return None if m is None else [float(v) for v in m.groups()]


def landmarks(rgba, key):
    # Transparent pixels composited on white: a black background around the cut-out confuses the detector.
    alpha = rgba[:, :, 3:4].astype(np.float32) / 255.0
    rgb = cv2.cvtColor((rgba[:, :, :3] * alpha + 255 * (1 - alpha)).astype(np.uint8), cv2.COLOR_BGR2RGB)
    pts = detect(rgb)
    if pts is not None:
        return pts
    # Full-body portraits have faces too small to detect (eyes ~35 px apart): crop around the face and enlarge.
    h, w = rgb.shape[:2]
    eyes = known_eyes(key)
    if eyes:
        cx, cy, dist = (eyes[0] + eyes[2]) / 2, (eyes[1] + eyes[3]) / 2, max(10.0, abs(eyes[2] - eyes[0]))
    else:
        cx, cy, dist = w / 2, h * .15, w * .03
    half = max(80.0, dist * 3.5)
    x0, y0 = int(max(0, cx - half)), int(max(0, cy - half))
    x1, y1 = int(min(w, cx + half)), int(min(h, cy + half))
    scale = max(1.0, 640.0 / max(1, x1 - x0))
    crop = cv2.resize(rgb[y0:y1, x0:x1], None, fx=scale, fy=scale, interpolation=cv2.INTER_CUBIC)
    pts = detect(crop)
    if pts is None:
        raise SystemExit("no face found (also after enlarging the face area)")
    return pts / scale + np.array([x0, y0], dtype=np.float32)


def make(key):
    rgba = read(ROOT / "Assets/Resources" / f"{key}.png")
    if rgba is None or rgba.ndim != 3 or rgba.shape[2] != 4:
        raise SystemExit(f"{key}.png: expected an RGBA PNG")
    pts = landmarks(rgba, key)
    allc = np.vstack([pts[c] for c, _ in EYES])
    x0, y0 = allc.min(0)
    x1, y1 = allc.max(0)
    eye_w = (x1 - x0) / 3.0
    pad_x, pad_y = eye_w * .5, (y1 - y0) * 1.2 + eye_w * .25
    cx0, cy0 = int(max(0, x0 - pad_x)), int(max(0, y0 - pad_y))
    cx1, cy1 = int(min(rgba.shape[1], x1 + pad_x)), int(min(rgba.shape[0], y1 + pad_y))
    crop = rgba[cy0:cy1, cx0:cx1, :3].astype(np.float32)
    ch, cw = crop.shape[:2]

    eyes = []
    for contour, centre_i in EYES:
        poly = pts[contour] - [cx0, cy0]
        cx, cy = pts[centre_i] - [cx0, cy0]
        eyes.append((cx, cy, float(np.ptp(poly[:, 0])) / 2.0, float(np.ptp(poly[:, 1])) / 2.0))

    yy, xx = np.mgrid[0:ch, 0:cw].astype(np.float32)
    atlas = np.zeros((ch * ROWS, cw * COLUMNS, 3), np.uint8)
    for row in range(ROWS):
        vx = -1 + 2 * row / (ROWS - 1)
        for column in range(COLUMNS):
            vy = -1 + 2 * column / (COLUMNS - 1)
            mapx, mapy = xx.copy(), yy.copy()
            for cx, cy, ow, oh in eyes:
                e = ((xx - cx) / (ow * 1.15)) ** 2 + ((yy - cy) / (oh * 1.9)) ** 2
                w = np.clip(1 - e, 0, 1) ** 1.5
                mapx -= vx * ow * REACH_X * w
                mapy -= vy * oh * REACH_Y * w
            frame = cv2.remap(crop, mapx, mapy, cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)
            atlas[row * ch:(row + 1) * ch, column * cw:(column + 1) * cw] = np.clip(frame, 0, 255).astype(np.uint8)

    write(OUT / f"{key}_EyeFrames.jpg", atlas, ".jpg", (cv2.IMWRITE_JPEG_QUALITY, 96))
    (OUT / f"{key}_Eyes.txt").write_text(f"crop {cx0} {cy0} {cw} {ch}\ngrid {ROWS} {COLUMNS}\n", encoding="utf-8")
    print(f"{key}: crop {cx0} {cy0} {cw}x{ch}, atlas {atlas.shape[1]}x{atlas.shape[0]}")


if __name__ == "__main__":
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    OUT.mkdir(parents=True, exist_ok=True)
    failed = []
    for name in sys.argv[1:]:
        try:
            make(name)
        except SystemExit as error:   # one portrait without a detectable face must not stop the batch
            print(f"{name}: skipped ({error})")
            failed.append(name)
    if failed:
        raise SystemExit(f"skipped {len(failed)}: {' '.join(failed)}")
