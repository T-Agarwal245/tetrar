# /// script
# requires-python = ">=3.10,<3.13"
# dependencies = ["mediapipe==0.10.21", "opencv-contrib-python==4.11.0.86"]
# ///
"""Stream a mirrored hand to Tetrar, with an embedded or standalone preview."""

import argparse
import base64
import os
import socket
import sys
import threading
import time

import cv2
import mediapipe as mp

WINDOW = "Tetrar - Hand Tracker"


def encode_pose(world_hand, image_hand):
    """21 world landmarks, followed by the wrist in normalized image coordinates."""
    points = [*world_hand.landmark, image_hand.landmark[0]]
    return ",".join(
        f"{value:.7g}" for point in points for value in (point.x, point.y, point.z)
    ).encode("ascii")


def watch_game(stop):
    # Unity closes its end of stdin on quit, scene unload or camera toggle.
    try:
        os.read(0, 1)
    finally:
        stop.set()


def send_preview(frame):
    # Only the game that launched us can read this pipe. No video goes over UDP.
    height, width = frame.shape[:2]
    if width > 480:
        frame = cv2.resize(frame, (480, round(480 * height / width)), interpolation=cv2.INTER_AREA)
    ok, image = cv2.imencode(".jpg", frame, [cv2.IMWRITE_JPEG_QUALITY, 80])
    if ok:
        sys.stdout.buffer.write(b"frame " + base64.b64encode(image) + b"\n")
        sys.stdout.buffer.flush()


def main(embedded=False, port=5052):
    hands_api = mp.solutions.hands
    stop = threading.Event()
    if embedded:
        threading.Thread(target=watch_game, args=(stop,), daemon=True).start()
        print("opening", flush=True)
    camera = cv2.VideoCapture(0)
    try:
        if not camera.isOpened():
            raise SystemExit("Cannot open camera 0. Check camera access and close other camera apps.")
        with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as sender, hands_api.Hands(
            max_num_hands=1,
            min_detection_confidence=0.5,
            min_tracking_confidence=0.5,
        ) as hands:
            if not embedded:
                print("Tracking one hand. Press Esc in the preview to stop.")
            next_preview = 0
            while not stop.is_set():
                ok, frame = camera.read()
                if not ok:
                    raise SystemExit("Lost the camera feed. Check that the camera is available.")
                frame = cv2.flip(frame, 1)
                result = hands.process(cv2.cvtColor(frame, cv2.COLOR_BGR2RGB))
                if result.multi_hand_landmarks and result.multi_hand_world_landmarks:
                    hand = result.multi_hand_landmarks[0]
                    packet = encode_pose(result.multi_hand_world_landmarks[0], hand)
                    sender.sendto(packet, ("127.0.0.1", port))
                    mp.solutions.drawing_utils.draw_landmarks(frame, hand, hands_api.HAND_CONNECTIONS)
                if embedded:
                    if time.monotonic() >= next_preview:
                        send_preview(frame)
                        next_preview = time.monotonic() + 1 / 24
                else:
                    cv2.imshow(WINDOW, frame)
                    if cv2.waitKey(1) == 27 or cv2.getWindowProperty(WINDOW, cv2.WND_PROP_VISIBLE) == 0:
                        break
    finally:
        camera.release()
        if not embedded:
            cv2.destroyAllWindows()


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--embedded", action="store_true", help="Send preview frames to the game over stdout")
    parser.add_argument("--port", type=int, default=5052)
    args = parser.parse_args()
    try:
        main(args.embedded, args.port)
    except (KeyboardInterrupt, BrokenPipeError):
        pass
