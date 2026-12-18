# Tetrar

Tetris that you play with your hands, made at **Bath Hack 2024**. A webcam tracks your hand, and a 3D copy of it appears in the game. Pinch a falling block between your thumb and index finger to grab it, then move and twist your hand to position and rotate it. Blocks that land straight snap into the grid, and your score is the number of blocks you've placed.

## How it works

1. `hand-tracker/track_hands.py` reads the webcam with OpenCV and tracks your hand with MediaPipe Hands.
2. It sends the 21 hand landmarks and the wrist position to the game over UDP (`127.0.0.1:5052`).
3. In Unity, `UDPRecieve.cs` receives the data and `HandTracking.cs` moves a 3D hand to match.
4. `ObjectDetector.cs` detects a pinch on a block and moves and rotates it with your hand. `scripts/lockInPlace.cs` snaps landed blocks to the grid.

## Built with

Unity 2022.3.24f1 and C# · Python · MediaPipe · OpenCV

## Running it

1. Install the Python packages:
   ```bash
   pip install opencv-python mediapipe
   ```
   The tracker uses MediaPipe's older `mp.solutions` interface. If that errors, install an older version, such as `mediapipe==0.10.14`, on Python 3.12 or earlier.
2. Start the hand tracker and leave its window open:
   ```bash
   python hand-tracker/track_hands.py
   ```
3. Open the `Tetrar` folder in Unity 2022.3.24f1, open `Assets/Scenes/SampleScene.unity` and press Play.

Press Esc in the tracker window to stop tracking.

## Team

A group project made at Bath Hack 2024.
