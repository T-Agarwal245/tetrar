"""Build the embedded tracker's static OpenCV Python extension on the target OS."""
import hashlib
import pathlib
import shutil
import subprocess
import sys
import sysconfig

import numpy

root = pathlib.Path.cwd()
archive = root / 'opencv.tar.gz'
if not archive.exists():
    subprocess.run(['curl', '--fail', '--location', '--retry', '3',
                    'https://codeload.github.com/opencv/opencv/tar.gz/refs/tags/4.11.0',
                    '-o', str(archive)], check=True)
with archive.open('rb') as stream:
    if hashlib.file_digest(stream, 'sha256').hexdigest() != '9a7c11f924eff5f8d8070e297b322ee68b9227e003fd600d4b8122198091665f':
        raise SystemExit('Unexpected OpenCV archive digest')
source = root / 'opencv-4.11.0'
if not source.exists():
    subprocess.run(['tar', '-xf', archive], check=True)
build = root / 'build-cv'
disabled = '''BUILD_SHARED_LIBS BUILD_TESTS BUILD_PERF_TESTS BUILD_EXAMPLES BUILD_DOCS
BUILD_JAVA BUILD_opencv_apps BUILD_opencv_python2 BUILD_opencv_python_tests
WITH_IPP WITH_OPENCL WITH_ITT WITH_LAPACK WITH_EIGEN WITH_PROTOBUF WITH_TIFF
WITH_WEBP WITH_PNG WITH_OPENJPEG WITH_JASPER WITH_OPENEXR WITH_AVIF WITH_FFMPEG
WITH_GSTREAMER WITH_MSMF_DXVA WITH_DIRECTX WITH_VTK WITH_GDAL WITH_OBSENSOR
WITH_QUIRC WITH_IMGCODEC_HDR WITH_IMGCODEC_SUNRASTER WITH_IMGCODEC_PXM
WITH_IMGCODEC_PFM WITH_WIN32UI INSTALL_PYTHON_EXAMPLES'''.split()
options = dict(CMAKE_POLICY_VERSION_MINIMUM='3.5', CMAKE_BUILD_TYPE='Release',
               BUILD_LIST='core,imgproc,imgcodecs,videoio,python3',
               BUILD_opencv_python3='ON', CPU_DISPATCH='', BUILD_JPEG='ON',
               WITH_JPEG='ON', BUILD_ZLIB='ON', BUILD_WITH_STATIC_CRT='OFF',
               PYTHON3_EXECUTABLE=sys.executable, PYTHON3_INCLUDE_DIR=sysconfig.get_path('include'),
               PYTHON3_NUMPY_INCLUDE_DIRS=numpy.get_include())
if sys.platform == 'win32':
    options['PYTHON3_LIBRARY'] = pathlib.Path(sys.base_prefix) / 'libs/python312.lib'
else:
    options.update(CMAKE_OSX_DEPLOYMENT_TARGET='12.0', CMAKE_DISABLE_FIND_PACKAGE_JPEG='ON')
subprocess.run(['cmake', '-S', source, '-B', build, *[f'-D{k}=OFF' for k in disabled],
                *[f'-D{k}=' + str(v).replace('\\', '/') for k,v in options.items()]], check=True)
subprocess.run(['cmake', '--build', build, '--config', 'Release', '--target', 'opencv_python3',
                '--parallel', '4'], check=True)
extension, = build.rglob('cv2*.pyd' if sys.platform == 'win32' else 'cv2*.so')
out = root / 'extension'
out.mkdir(exist_ok=True)
shutil.copy2(extension, out)
shutil.copy2(source / 'LICENSE', out / 'LICENSE-opencv')
for folder in ['libjpeg-turbo', 'zlib']:
    for pattern in ['LICENSE*', 'README*', 'COPYING*']:
        for f in (source / '3rdparty' / folder).glob(pattern):
            if f.is_file():
                shutil.copy2(f, out / (folder + '-' + f.name))
subprocess.run([sys.executable, '-c', 'import cv2; print(cv2.__version__); assert cv2.VideoCapture and cv2.imencode and cv2.cvtColor and cv2.line'], cwd=out, check=True)
