# Tetrar

Tetris that you play with your hands, made at **Bath Hack 2024**. A webcam tracks your hand, and a 3D copy of it appears in the game. Pinch a falling block between your thumb and index finger to grab it, then move and twist your hand to position and rotate it. Blocks that land straight snap into the grid, and your score is the number of blocks you've placed.

## Playing

1. [Download the latest release](https://github.com/T-Agarwal245/tetrar/releases/latest): the **Apple Silicon** ZIP for M1 and later Macs, **Intel** for older Macs, or **Windows x64**. On macOS 12 or later, unzip and open `Tetrar.app`. The app isn't notarized, so the first time, Control-click it and choose **Open**. On Windows, extract the entire ZIP and run `Tetrar.exe` inside the Tetrar folder. Keep the other files next to the executable.
2. Allow camera access when prompted. The hand tracker is built in, so no internet connection or Python installation is needed. Once the tracker starts, a mirrored camera preview appears in the upper left.
3. Hold up one open hand near the middle of the frame. Dots and lines should follow your fingers. **Tracking hand** confirms Unity is receiving the landmarks.
4. Touch your thumb to your index finger to see **Pinching**. Pinch over a loose block to see **Holding block**. Move and twist your wrist, then open your fingers to drop the block.

Press **R** to clear the board, reset the score and start with a fresh block. The camera stays in its current state.

Press **C** or use the camera button to stop or restart the camera. Quitting the game or leaving Play Mode stops the tracker. The game keeps running if camera access is unavailable.

## Troubleshooting

- If the camera is unavailable, close other camera apps and any separate tracker window. Check camera access for Tetrar or Unity, then press **C** to retry.
- If the tracker cannot start, extract the whole download again, then press **C** to retry. When playing from Unity, install `uv` first.
- Run one instance at a time. The game receives hand landmarks on `127.0.0.1:5052`. Video frames go directly from the child process to Unity through a local pipe. The tracker does not record them.
- For a separate camera test, quit the game first and run `uv run --python 3.12 hand-tracker/track_hands.py` from the repository root. Press Esc in the preview to stop it before launching the game.

## Development

Install `uv`, open the `Tetrar` folder with Unity 2022.3.10f1, load `Assets/Scenes/SampleScene.unity` and press Play. Run the PlayMode tests in Unity Test Runner with the standalone game closed. They use synthetic hand data and do not open the webcam.

Unity includes the Python script in standalone builds via `IncludeHandTracker.cs`. Keep the `hand-tracker` and `Tetrar` folders next to each other when building from source. A build without the offline tracker uses a local installation of `uv`.

### Releases

Releases carry an offline tracker in `StreamingAssets/tracker`: a portable Python 3.12 with MediaPipe's hand models, NumPy, protobuf and an OpenCV build limited to the camera, image processing and JPEG modules. GitHub Actions builds and tests it on Windows, Intel Macs and Apple silicon Macs (`.github/workflows/tracker.yml`, using `hand-tracker/build_opencv.py`, `build_bundle.py` and `check_bundle.py`). The checks run MediaPipe's real hand graph and a simulated camera frame, without a webcam.

On a Mac with Unity 2022.3.10f1 and the GitHub CLI, push the branch, then run `./release.sh build 0.2.0` to wait for those trackers, run the Play Mode tests, and build and check the three ZIPs in `Builds/v0.2.0`. Then run `./release.sh publish 0.2.0` to update `master`, tag the release and upload the files.

## Team

A group project made at Bath Hack 2024.
