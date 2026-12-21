# Tetrar

Tetris that you play with your hands, made at **Bath Hack 2024**. A webcam tracks your hand, and a 3D copy of it appears in the game. Pinch a falling block between your thumb and index finger to grab it, then move and twist your hand to position and rotate it. Blocks that land straight snap into the grid, and your score is the number of blocks you've placed.

## Playing

1. [Download the latest release](https://github.com/T-Agarwal245/tetrar/releases/latest). On macOS, unzip and open `Tetrar.app`. On Windows x64, extract the entire ZIP and run `Tetrar.exe` inside the Tetrar folder. Keep the other files next to the executable.
2. Connect to the internet for the first launch and allow camera access when prompted. The game uses the bundled `uv` to download Python 3.12, MediaPipe and OpenCV as needed. Once the tracker starts, a mirrored camera preview appears in the upper left.
3. Hold up one open hand near the middle of the frame. Dots and lines should follow your fingers. **Tracking hand** confirms Unity is receiving the landmarks.
4. Touch your thumb to your index finger to see **Pinching**. Pinch over a loose block to see **Holding block**. Move and twist your wrist, then open your fingers to drop the block.

Press **R** to clear the board, reset the score and start with a fresh block. The camera stays in its current state.

Press **C** or use the camera button to stop or restart the camera. Quitting the game or leaving Play Mode stops the tracker. The game keeps running if camera access is unavailable.

## Troubleshooting

- If the camera is unavailable, close other camera apps and any separate tracker window. Check camera access for Tetrar or Unity, then press **C** to retry.
- If the tracker cannot start, check your internet connection and make sure the whole archive was extracted. Press **C** to retry. When playing from Unity, install `uv` first.
- Run one instance at a time. The game receives hand landmarks on `127.0.0.1:5052`. Video frames go directly from the child process to Unity through a local pipe. The tracker does not record them.
- For a separate camera test, quit the game first and run `uv run --python 3.12 hand-tracker/track_hands.py` from the repository root. Press Esc in the preview to stop it before launching the game.

## Development

Install `uv`, open the `Tetrar` folder with Unity 2022.3.10f1, load `Assets/Scenes/SampleScene.unity` and press Play. Run the PlayMode tests in Unity Test Runner with the standalone game closed. They use synthetic hand data and do not open the webcam.

Unity includes the Python script in standalone builds via `IncludeHandTracker.cs`. Keep the `hand-tracker` and `Tetrar` folders next to each other when building from source. For a release, set `TETRAR_UV_DIR` before launching Unity to an absolute directory containing the target's `uv` (universal macOS) or `uv.exe` (Windows x64), plus its `LICENSE-MIT` and `LICENSE-APACHE` files. Without this variable the game uses a local installation of `uv`.

## Team

A group project made at Bath Hack 2024.
