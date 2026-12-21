# Tetrar

Tetris that you play with your hands, made at **Bath Hack 2024**. A webcam tracks your hand, and a 3D copy of it appears in the game. Pinch a falling block between your thumb and index finger to grab it, then move and twist your hand to position and rotate it. Blocks that land straight snap into the grid, and your score is the number of blocks you've placed.

## Playing

1. Open the Tetrar app, or open the `Tetrar` folder with Unity 2022.3.10f1, load `Assets/Scenes/SampleScene.unity` and press Play.
2. Allow camera access when prompted. The game starts the Python tracker and shows a mirrored camera preview in the upper left. It uses `uv` to load Python 3.12, MediaPipe and OpenCV. The first run needs internet access if the dependencies have not been cached.
3. Hold up one open hand near the middle of the frame. Dots and lines should follow your fingers. **Tracking hand** confirms Unity is receiving the landmarks.
4. Touch your thumb to your index finger to see **Pinching**. Pinch over a loose block to see **Holding block**. Move and twist your wrist, then open your fingers to drop the block.

Press **R** to clear the board, reset the score and start with a fresh block. The camera stays in its current state.

Press **C** or use the camera button to stop or restart the camera. Quitting the game or leaving Play Mode stops the tracker. The game keeps running if camera access is unavailable.

## Troubleshooting

- If the camera is unavailable, close other camera apps and any separate tracker window. Check camera access for Tetrar or Unity, then press **C** to retry.
- If the tracker cannot start, check that `uv` is installed. The macOS build looks in the usual Homebrew and user installation folders as well as the executable search path.
- Run one instance at a time. The game receives hand landmarks on `127.0.0.1:5052`. Video frames go directly from the child process to Unity through a local pipe. The tracker does not record them.
- For a separate camera test, quit the game first and run `uv run --python 3.12 hand-tracker/track_hands.py` from the repository root. Press Esc in the preview to stop it before launching the game.

## Development

Unity includes the Python script in standalone builds via `IncludeHandTracker.cs`. Keep the `hand-tracker` and `Tetrar` folders next to each other when building from source. Run the PlayMode tests in Unity Test Runner with the standalone game closed. They use synthetic hand data and do not open the webcam.

## Team

A group project made at Bath Hack 2024.
