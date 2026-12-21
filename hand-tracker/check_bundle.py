"""Check an offline tracker bundle without a webcam.

    BUNDLE/python/bin/python3.12 -I -B hand-tracker/check_bundle.py BUNDLE      (macOS)
    BUNDLE\\python\\python.exe -I -B hand-tracker\\check_bundle.py BUNDLE      (Windows)
"""
import base64
import io
import pathlib
import socket
import sys
from unittest.mock import Mock, patch

bundle = pathlib.Path(sys.argv[1]).resolve()
assert pathlib.Path(sys.executable).absolute().is_relative_to(bundle), 'Run this with the bundled Python'
sys.path.insert(0, str(bundle))

import cv2
import numpy as np
import mediapipe as mp
from mediapipe.framework.formats import landmark_pb2
import track_hands as tracker

for name in ['VideoCapture', 'imencode', 'imdecode', 'resize', 'flip', 'cvtColor', 'line', 'circle']:
    assert hasattr(cv2, name), f'OpenCV is missing {name}'
for module in ['cv2', 'numpy', 'mediapipe', 'google.protobuf']:
    path = pathlib.Path(sys.modules[module].__file__).resolve()
    assert path.is_relative_to(bundle), f'{module} loaded from outside the bundle: {path}'
for unused in ['matplotlib', 'jax', 'scipy', 'mediapipe.tasks']:
    assert unused not in sys.modules, f'{unused} should not be imported'
print('OpenCV', cv2.__version__, 'and MediaPipe load from the bundle')

frame = np.zeros((480, 640, 3), dtype=np.uint8)
with mp.solutions.hands.Hands(max_num_hands=1) as hands:
    assert not hands.process(frame).multi_hand_landmarks
print('Real MediaPipe hand graph processed a blank frame')

image, world = landmark_pb2.NormalizedLandmarkList(), landmark_pb2.LandmarkList()
for i in range(21):
    image.landmark.add(x=0.3 + 0.01 * i, y=0.5, z=0)
    world.landmark.add(x=0.0, y=-0.01 * i, z=0.0)

stdout = io.TextIOWrapper(io.BytesIO(), write_through=True)
with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as udp, \
        patch.object(tracker.cv2, 'VideoCapture') as webcam, \
        patch.object(mp.solutions.hands, 'Hands') as fake_hands, \
        patch.object(tracker, 'watch_game'), \
        patch.object(sys, 'stdout', stdout):
    udp.bind(('127.0.0.1', 0))
    udp.settimeout(2)
    webcam.return_value.isOpened.return_value = True
    # One frame, then the camera stops, which ends the tracker loop.
    webcam.return_value.read.side_effect = [(True, frame.copy()), (False, None)]
    fake_hands.return_value.__enter__.return_value.process.return_value = Mock(
        multi_hand_landmarks=[image], multi_hand_world_landmarks=[world])
    try:
        tracker.main(embedded=True, port=udp.getsockname()[1])
    except SystemExit as stop:
        assert 'Lost the camera feed' in str(stop), stop
    values = list(map(float, udp.recv(4096).decode().split(',')))
    webcam.return_value.release.assert_called_once()

assert len(values) == 66 and values[4] == -0.01 and values[-3:] == [0.3, 0.5, 0], values
# Split lines the way Unity's Process reader does: Windows' print() ends them with \r\n.
lines = [line.rstrip(b'\r') for line in stdout.buffer.getvalue().split(b'\n')]
assert lines[0] == b'opening', lines[0]
preview = next(line for line in lines if line.startswith(b'frame '))
decoded = cv2.imdecode(np.frombuffer(base64.b64decode(preview[6:]), np.uint8), cv2.IMREAD_COLOR)
assert decoded.shape == (360, 480, 3), decoded.shape
assert decoded.any(), 'The preview should show the drawn hand landmarks'
print('Simulated camera frame sent', len(values), 'values over UDP and a', decoded.shape[1], 'x',
      decoded.shape[0], 'preview with landmarks')
