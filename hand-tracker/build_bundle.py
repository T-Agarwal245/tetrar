"""Assemble the offline hand tracker that ships inside Tetrar.

Run on the target OS, after build_opencv.py:

    python hand-tracker/build_bundle.py OUT --opencv extension

OUT receives a portable CPython 3.12 (python/), with MediaPipe, NumPy, protobuf
and the minimal OpenCV extension installed into it, plus track_hands.py and the
third-party licenses. Everything the hand tracker doesn't use is removed.
"""
import argparse
import hashlib
import io
import pathlib
import platform
import re
import shutil
import subprocess
import sys
import tarfile
import urllib.request

HERE = pathlib.Path(__file__).resolve().parent

# python-build-standalone, pinned with the hashes uv publishes for these files.
RUNTIME_URL = ('https://github.com/astral-sh/python-build-standalone/releases/download/20261215/'
               'cpython-3.12.16%2B20261215-{}-install_only_stripped.tar.gz')
RUNTIMES = {
    ('Darwin', 'arm64'): ('aarch64-apple-darwin', '608715a9847420a9928bdf8d2fb8138b85fdd688880a5f957c25513160597255'),
    ('Darwin', 'x86_64'): ('x86_64-apple-darwin', 'c6383b7e07bfda82bde259e716b1a66b57e794601bc883c4a60a14d5685fa995'),
    ('Windows', 'AMD64'): ('x86_64-pc-windows-msvc', '51ce1061f62891598a63d3adefd55d4e6381ac82f2d2dbc7fe352511789831da'),
    ('Linux', 'x86_64'): ('x86_64-unknown-linux-gnu', '482ab7e324d42b0701f9ae88a8a86e9591b84a9a89d69e91d760796474609aad'),
}

# The tracker needs MediaPipe's hand graph, NumPy and protobuf. MediaPipe's other
# dependencies (JAX, SciPy, Matplotlib, sounddevice...) are only used elsewhere.
PACKAGES = HERE / 'bundle-requirements.txt'

# Only the hand graph's models. Its .binarypb also references the
# holistic_landmark and objectron calculator options, so those stay.
KEEP_MODULES = {'hand_landmark', 'holistic_landmark', 'objectron', 'palm_detection'}
KEEP_MODELS = {'hand_landmark_full.tflite', 'palm_detection_full.tflite', 'hand_recrop.tflite'}

# Standard library parts that a headless tracker never imports.
STDLIB_UNUSED = ['idlelib', 'ensurepip', 'tkinter', 'turtledemo', 'turtle.py', 'test',
                 'lib2to3', 'pydoc_data', 'site-packages/pip']


def log(message):
    print(f'[bundle] {message}', flush=True)


def remove(path):
    path = pathlib.Path(path)
    if path.is_dir() and not path.is_symlink():
        shutil.rmtree(path)
    elif path.exists() or path.is_symlink():
        path.unlink()


def fetch_runtime(out, archive=None):
    key = (platform.system(), platform.machine())
    if key not in RUNTIMES:
        raise SystemExit(f'No pinned Python runtime for {key}')
    triple, digest = RUNTIMES[key]
    if archive:
        data = pathlib.Path(archive).read_bytes()
    else:
        url = RUNTIME_URL.format(triple)
        log(f'Downloading {url}')
        with urllib.request.urlopen(url) as response:
            data = response.read()
    if hashlib.sha256(data).hexdigest() != digest:
        raise SystemExit(f'Unexpected digest for the {triple} Python runtime')
    with tarfile.open(fileobj=io.BytesIO(data)) as tar:
        tar.extractall(out, filter='tar')
    return out / 'python'


def interpreter(runtime):
    windows = runtime / 'python.exe'
    return windows if windows.exists() else runtime / 'bin' / 'python3.12'


def paths(python):
    script = 'import sysconfig; print(sysconfig.get_path("stdlib")); print(sysconfig.get_path("purelib"))'
    stdlib, site = subprocess.run([python, '-I', '-c', script], check=True, capture_output=True,
                                  text=True).stdout.split('\n')[:2]
    return pathlib.Path(stdlib), pathlib.Path(site)


def install_packages(python, site):
    log('Installing MediaPipe, NumPy and protobuf')
    subprocess.run([python, '-I', '-m', 'pip', 'install', '--disable-pip-version-check', '--no-deps',
                    '--only-binary', ':all:', '--require-hashes', '--no-compile',
                    '--target', site, '-r', PACKAGES], check=True)


def prune_packages(site):
    log('Removing unused MediaPipe models and tests')
    mediapipe = site / 'mediapipe'
    remove(mediapipe / 'tasks')
    for module in (mediapipe / 'modules').iterdir():
        if module.is_dir() and module.name not in KEEP_MODULES:
            remove(module)
    for model in (mediapipe / 'modules').rglob('*.tflite'):
        if model.name not in KEEP_MODELS:
            remove(model)
    for path in sorted(site.rglob('tests')):
        if path.is_dir():
            remove(path)
    for path in list(site.rglob('*_test.py')):
        remove(path)
    remove(site / 'bin')  # Console scripts pip writes with --target

    # Import only the hands solution. Upstream also imports mediapipe.tasks,
    # every other solution and Matplotlib, none of which are bundled.
    (mediapipe / '__init__.py').write_text(
        '# Tetrar bundle: only the hand tracking solution is included.\n'
        'import mediapipe.python.solutions as solutions\n')
    (mediapipe / 'python' / 'solutions' / '__init__.py').write_text(
        '# Tetrar bundle: only the hand tracking solution is included.\n'
        'from . import hands, drawing_utils\n')
    drawing = mediapipe / 'python' / 'solutions' / 'drawing_utils.py'
    source = drawing.read_text()
    patched = source.replace('import matplotlib.pyplot as plt\n', '')
    if patched == source:
        raise SystemExit('drawing_utils.py no longer imports Matplotlib; review the bundle patches')
    drawing.write_text(patched)


def prune_runtime(runtime, stdlib, site):
    log('Removing unused parts of the Python runtime')
    for name in STDLIB_UNUSED:
        remove(stdlib / name)
    for path in list(site.glob('pip-*.dist-info')) + list(stdlib.glob('EXTERNALLY-MANAGED')):
        remove(path)
    for name in ['include', 'share', 'Scripts', 'libs', 'tcl', 'lib/pkgconfig']:
        remove(runtime / name)
    # Tcl/Tk for tkinter. Windows paths ignore case, so match Lib/ with care:
    # a loose 'lib/thread*' would also remove the standard library's threading.py.
    if (runtime / 'python.exe').exists():
        patterns = ['DLLs/_tkinter.pyd', 'DLLs/tcl86t.dll', 'DLLs/tk86t.dll']
    else:
        patterns = ['lib/libtcl*', 'lib/libtk*', 'lib/tcl[0-9]*', 'lib/tk[0-9]*', 'lib/itcl[0-9]*',
                    'lib/thread[0-9]*', 'lib/python3.12/lib-dynload/_tkinter*']
    for pattern in patterns:
        for path in runtime.glob(pattern):
            remove(path)
    bin_dir = runtime / 'bin'
    if bin_dir.exists():
        for path in bin_dir.iterdir():
            if path.name not in {'python3.12', 'python3'}:
                remove(path)
    for cache in list(runtime.rglob('__pycache__')):
        remove(cache)


def add_opencv(site, extension, licenses):
    found = [p for p in pathlib.Path(extension).iterdir() if re.match(r'cv2.*\.(so|pyd)$', p.name)]
    if len(found) != 1:
        raise SystemExit(f'Expected one OpenCV extension in {extension}, found {found}')
    shutil.copy2(found[0], site / found[0].name)
    for path in pathlib.Path(extension).iterdir():
        if path not in found:
            shutil.copy2(path, licenses / path.name)


def thin_macos(runtime):
    """Keep only this Mac's architecture in universal binaries, then re-sign them."""
    if sys.platform != 'darwin':
        return
    arch = platform.machine()
    for path in runtime.rglob('*'):
        if path.is_symlink() or not path.is_file() or path.suffix not in {'.so', '.dylib', ''}:
            continue
        archs = subprocess.run(['lipo', '-archs', path], capture_output=True, text=True)
        if archs.returncode or len(archs.stdout.split()) < 2:
            continue
        thin = path.with_name(path.name + '.thin')
        subprocess.run(['lipo', path, '-thin', arch, '-output', thin], check=True)
        thin.replace(path)
        subprocess.run(['codesign', '--force', '--sign', '-', path], check=True)


def compile_bytecode(python, runtime):
    # The app bundle is read-only, so precompile everything. Unchecked hashes
    # stay valid after ZIP extraction changes the source timestamps.
    log('Precompiling bytecode')
    subprocess.run([python, '-I', '-m', 'compileall', '-q', '-j', '0', '-f',
                    '--invalidation-mode', 'unchecked-hash', runtime], check=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('out', type=pathlib.Path)
    parser.add_argument('--opencv', type=pathlib.Path, required=True, help='Output of build_opencv.py')
    parser.add_argument('--archive', help='Use a downloaded python-build-standalone archive')
    args = parser.parse_args()

    out = args.out.resolve()
    if out.exists():
        raise SystemExit(f'{out} already exists')
    out.mkdir(parents=True)
    licenses = out / 'licenses'
    licenses.mkdir()

    runtime = fetch_runtime(out, args.archive)
    python = interpreter(runtime)
    stdlib, site = paths(python)
    install_packages(python, site)
    prune_packages(site)
    prune_runtime(runtime, stdlib, site)
    add_opencv(site, args.opencv, licenses)
    thin_macos(runtime)
    compile_bytecode(python, runtime)
    shutil.copy2(HERE / 'track_hands.py', out / 'track_hands.py')
    size = sum(p.stat().st_size for p in out.rglob('*') if p.is_file() and not p.is_symlink())
    log(f'Bundle ready in {out} ({size / 2**20:.0f} MB)')


if __name__ == '__main__':
    main()
