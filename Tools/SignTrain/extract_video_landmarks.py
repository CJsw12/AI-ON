"""Extract per-frame hand landmarks from a sign example video with the game's own hand model.

Usage (separate venv with mediapipe, see AGENTS.md 7절 수어):
  python extract_video_landmarks.py <video> <out.json> [--label ㅂ] [--source <url>] [--license <text>]

Output JSON: { label, video, source, license, fps, width, height, duration, frames: [
  { "t": seconds, "handedness": "Left|Right"|null, "score": float|null, "landmarks": [x,y,z]*21 | null } ] }
Coordinates are MediaPipe normalized image coordinates (0..1, origin top-left), the same as the game's
HandLandmarkSource, so the game can draw the skeleton without re-running detection.
The video itself is not modified (CC BY-NC-ND sources must be shown unchanged).
"""
import argparse
import json
import pathlib
import sys

import cv2
import mediapipe as mp
from mediapipe.tasks import python as mp_python
from mediapipe.tasks.python import vision

REPO = pathlib.Path(__file__).resolve().parents[2]
MODEL = REPO / "Assets" / "StreamingAssets" / "hand_landmarker.bytes"


def main():
    p = argparse.ArgumentParser()
    p.add_argument("video")
    p.add_argument("out")
    p.add_argument("--label", default="")
    p.add_argument("--source", default="")
    p.add_argument("--license", default="")
    a = p.parse_args()

    cap = cv2.VideoCapture(a.video)
    if not cap.isOpened():
        sys.exit("cannot open video: " + a.video)
    fps = cap.get(cv2.CAP_PROP_FPS) or 30.0
    width = int(cap.get(cv2.CAP_PROP_FRAME_WIDTH))
    height = int(cap.get(cv2.CAP_PROP_FRAME_HEIGHT))

    options = vision.HandLandmarkerOptions(
        base_options=mp_python.BaseOptions(model_asset_buffer=MODEL.read_bytes()),
        running_mode=vision.RunningMode.VIDEO, num_hands=1,
        min_hand_detection_confidence=0.5, min_hand_presence_confidence=0.5, min_tracking_confidence=0.5)
    frames = []
    with vision.HandLandmarker.create_from_options(options) as landmarker:
        index = 0
        while True:
            ok, bgr = cap.read()
            if not ok:
                break
            t = index / fps
            rgb = cv2.cvtColor(bgr, cv2.COLOR_BGR2RGB)
            result = landmarker.detect_for_video(mp.Image(image_format=mp.ImageFormat.SRGB, data=rgb), int(t * 1000))
            frame = {"t": round(t, 4), "handedness": None, "score": None, "landmarks": None}
            if result.hand_landmarks:
                pts = result.hand_landmarks[0]
                frame["landmarks"] = [round(v, 5) for pt in pts for v in (pt.x, pt.y, pt.z)]
                if result.handedness:
                    frame["handedness"] = result.handedness[0][0].category_name
                    frame["score"] = round(result.handedness[0][0].score, 3)
            frames.append(frame)
            index += 1
    cap.release()
    data = {"label": a.label, "video": pathlib.Path(a.video).name, "source": a.source, "license": a.license,
            "fps": round(fps, 3), "width": width, "height": height, "duration": round(len(frames) / fps, 3), "frames": frames}
    pathlib.Path(a.out).write_text(json.dumps(data, ensure_ascii=False), encoding="utf-8")
    found = sum(1 for f in frames if f["landmarks"])
    print(f"{len(frames)} frames, hand in {found}, fps {fps:.2f}, {width}x{height} -> {a.out}")


if __name__ == "__main__":
    main()
