#!/bin/bash
# Build and publish Tetrar's offline release from a Mac with Unity 2022.3.10f1 and the GitHub CLI.
#
#   ./release.sh build [VERSION]     Build, test and zip every download into Builds/vVERSION
#   ./release.sh publish [VERSION]   Merge into master, tag and publish the GitHub release
#
# Push the branch first. GitHub Actions compiles and tests the offline hand
# tracker natively for each platform (.github/workflows/tracker.yml). This script
# builds the pushed commit in Unity, adds the matching tracker and packages each download.
set -euo pipefail

COMMAND=${1:-}
VERSION=${2:-0.2.0}
ROOT=$(cd "$(dirname "$0")" && pwd)
UNITY=${UNITY:-/Applications/Unity/Hub/Editor/2022.3.10f1/Unity.app}
BRANCH=codex/offline-tracker
OUT="$ROOT/Builds/v$VERSION"
WORK="/private/tmp/tetrar-v$VERSION"
WIN_PKG_URL=https://download.unity3d.com/download_unity/ff3792e53c62/MacEditorTargetInstaller/UnitySetup-Windows-Mono-Support-for-Editor-2022.3.10f1.pkg
WIN_PKG_MD5=FrU6KSr+e/OW8G9YVhkFnw==
MAC_ZIP_ARM="Tetrar-v$VERSION-macOS-Apple-Silicon.zip"
MAC_ZIP_INTEL="Tetrar-v$VERSION-macOS-Intel.zip"
WIN_ZIP="Tetrar-v$VERSION-Windows-x64.zip"

log() { printf '\n==> %s\n' "$*"; }
die() { printf '\nERROR: %s\n' "$*" >&2; exit 1; }
push() { git -C "$ROOT" -c credential.helper= -c 'credential.helper=!gh auth git-credential' push "$@"; }

# Re-sign everything after thinning or adding the tracker. Loose Mach-O files
# first (the tracker's Python and libraries), then the app and its frameworks.
sign_app() {
    local app=$1 file
    find "$app" -type f \( -name '*.so' -o -name '*.dylib' -o -perm -111 \) -print0 |
        while IFS= read -r -d '' file; do
            case "$file" in *.bundle/*|*.framework/*|*/Contents/MacOS/*) continue ;; esac
            case "$(file -b "$file")" in *Mach-O*) codesign --force --sign - "$file" ;; esac
        done
    codesign --force --deep --sign - "$app"
    codesign --verify --deep --strict "$app"
}

# Run the tracker checks with a tracker's own Python, under Rosetta for Intel.
check_tracker() {
    local tracker=$1 arch=$2 python="$1/python/bin/python3.12"
    if [ "$arch" = "$(uname -m)" ]; then
        "$python" -I -B "$ROOT/hand-tracker/check_bundle.py" "$tracker"
    elif [ "$arch" = x86_64 ] && arch -x86_64 /usr/bin/true 2>/dev/null; then
        arch -x86_64 "$python" -I -B "$ROOT/hand-tracker/check_bundle.py" "$tracker"
    else
        echo "Skipping the $arch check on this Mac. GitHub Actions already checked it on $arch."
    fi
}

package_mac() {
    local arch=$1 tracker=$2 zip=$3 dir="$WORK/mac-$1"
    log "Packaging the $arch Mac app"
    rm -rf "$dir" "$WORK/verify-$arch"
    mkdir -p "$dir"
    ditto --arch "$arch" "$WORK/mac/Tetrar.app" "$dir/Tetrar.app"
    ditto "$WORK/tracker-$tracker" "$dir/Tetrar.app/Contents/Resources/Data/StreamingAssets/tracker"
    sign_app "$dir/Tetrar.app"
    ditto -c -k --keepParent --norsrc --noextattr "$dir/Tetrar.app" "$OUT/$zip"

    # Check what people will download, not the folder it came from.
    ditto -x -k "$OUT/$zip" "$WORK/verify-$arch"
    local app="$WORK/verify-$arch/Tetrar.app"
    codesign --verify --deep --strict "$app"
    [ "$(lipo -archs "$app/Contents/MacOS/Tetrar")" = "$arch" ] || die "$zip is not $arch-only"
    check_tracker "$app/Contents/Resources/Data/StreamingAssets/tracker" "$arch"
}

build() {
    mkdir -p "$OUT"
    exec > >(tee "$OUT/build.log") 2>&1
    cd "$ROOT"
    [ "$(git branch --show-current)" = "$BRANCH" ] || die "Switch to the $BRANCH branch first."
    command -v gh >/dev/null || die "Install the GitHub CLI (brew install gh) and run gh auth login."
    [ -x "$UNITY/Contents/MacOS/Unity" ] || die "Unity 2022.3.10f1 not found at $UNITY"

    git fetch origin "$BRANCH"
    [ "$(git rev-parse HEAD)" = "$(git rev-parse "origin/$BRANCH")" ] ||
        die "This checkout doesn't match origin/$BRANCH. Run: git pull --ff-only"
    [ -z "$(git status --porcelain -- Tetrar/Assets Tetrar/Packages Tetrar/ProjectSettings hand-tracker)" ] ||
        echo "Note: uncommitted changes are left out. The build uses the pushed commit."
    local run="" sha=""
    log "Waiting for GitHub Actions to build and test the trackers"
    read -r run sha < <(gh run list --workflow tracker.yml --branch "$BRANCH" --event push --limit 1 \
        --json databaseId,headSha --jq '.[] | "\(.databaseId) \(.headSha)"') || true
    [ -n "${run:-}" ] || die "No tracker workflow run found on $BRANCH."
    git diff --quiet "$sha" HEAD -- hand-tracker .github/workflows/tracker.yml ||
        die "The tracker changed after run $run. Push again and wait for its run to start."
    gh run watch "$run" --exit-status --interval 30 ||
        die "The tracker build failed. See: gh run view $run --log-failed"

    log "Downloading the trackers"
    rm -rf "$WORK"
    mkdir -p "$WORK"
    gh run download "$run" -D "$WORK/artifacts"
    local name
    for name in macos-arm64 macos-x86_64 windows-x64; do
        # The Windows runner writes CRLF. macOS shasum treats CR as part of the filename.
        (cd "$WORK/artifacts/tracker-$name" && tr -d '\r' < "tracker-$name.sha256" | shasum -a 256 -c -)
        mkdir "$WORK/tracker-$name"
        tar -xzf "$WORK/artifacts/tracker-$name/tracker-$name.tar.gz" -C "$WORK/tracker-$name"
    done
    check_tracker "$WORK/tracker-macos-arm64" arm64
    check_tracker "$WORK/tracker-macos-x86_64" x86_64

    log "Preparing a temporary Unity with Windows build support"
    cp -cR "$UNITY" "$WORK/Unity.app"
    local engines="$WORK/Unity.app/Contents/PlaybackEngines"
    if [ ! -d "$engines/WindowsStandaloneSupport" ]; then
        curl --fail --silent --show-error --location --retry 2 -o "$WORK/windows-support.pkg" "$WIN_PKG_URL"
        python3 -c 'import base64,hashlib,sys; d=hashlib.md5(open(sys.argv[1],"rb").read()).digest(); sys.exit(base64.b64encode(d).decode()!=sys.argv[2])' \
            "$WORK/windows-support.pkg" "$WIN_PKG_MD5" || die "Unexpected Windows support package checksum"
        pkgutil --check-signature "$WORK/windows-support.pkg" > "$WORK/windows-support.txt" || true
        grep -q 'Developer ID Installer: Unity Technologies' "$WORK/windows-support.txt" ||
            die "The Windows support package is not signed by Unity"
        pkgutil --expand-full "$WORK/windows-support.pkg" "$WORK/WinModule"
        mv "$WORK/WinModule/TargetSupport.pkg.tmp/Payload" "$engines/WindowsStandaloneSupport"
    fi

    log "Exporting the committed project"
    mkdir "$WORK/source"
    git archive HEAD Tetrar/Assets Tetrar/Packages Tetrar/ProjectSettings hand-tracker | tar -x -C "$WORK/source"
    local unity="$WORK/Unity.app/Contents/MacOS/Unity" project="$WORK/source/Tetrar"

    log "Running the Play Mode tests (the first import takes a few minutes)"
    "$unity" -batchmode -nographics -projectPath "$project" -runTests -testPlatform PlayMode \
        -testResults "$WORK/tests.xml" -logFile "$WORK/tests.log" || die "Play Mode tests failed. See $WORK/tests.log"
    grep -m1 -o '<test-run[^>]*' "$WORK/tests.xml"

    log "Building the Mac and Windows players"
    "$unity" -batchmode -quit -projectPath "$project" -buildOSXUniversalPlayer "$WORK/mac/Tetrar.app" \
        -logFile "$WORK/mac.log" || die "Mac build failed. See $WORK/mac.log"
    "$unity" -batchmode -quit -projectPath "$project" -buildWindows64Player "$WORK/win/Tetrar/Tetrar.exe" \
        -logFile "$WORK/win.log" || die "Windows build failed. See $WORK/win.log"
    [ -x "$WORK/mac/Tetrar.app/Contents/MacOS/Tetrar" ] && [ -f "$WORK/win/Tetrar/Tetrar.exe" ] ||
        die "Unity finished without producing both players"

    rm -f "$OUT"/*.zip "$OUT/SHA256SUMS.txt"
    package_mac arm64 macos-arm64 "$MAC_ZIP_ARM"
    package_mac x86_64 macos-x86_64 "$MAC_ZIP_INTEL"

    log "Packaging the Windows build"
    ditto "$WORK/tracker-windows-x64" "$WORK/win/Tetrar/Tetrar_Data/StreamingAssets/tracker"
    rm -rf "$WORK/win/Tetrar/Tetrar_BurstDebugInformation_DoNotShip"
    ditto -c -k --keepParent --norsrc --noextattr "$WORK/win/Tetrar" "$OUT/$WIN_ZIP"
    unzip -l "$OUT/$WIN_ZIP" 'Tetrar/Tetrar_Data/StreamingAssets/tracker/python/python.exe' > /dev/null ||
        die "The Windows ZIP is missing the tracker"

    (cd "$OUT" && shasum -a 256 *.zip > SHA256SUMS.txt && cat SHA256SUMS.txt && ls -lh *.zip)
    log "Done. Downloads are in $OUT. Publish them with: ./release.sh publish $VERSION"
}

publish() {
    cd "$ROOT"
    local file
    for file in "$MAC_ZIP_ARM" "$MAC_ZIP_INTEL" "$WIN_ZIP" SHA256SUMS.txt; do
        [ -f "$OUT/$file" ] || die "Missing $OUT/$file. Run ./release.sh build $VERSION first."
    done
    (cd "$OUT" && shasum -a 256 -c SHA256SUMS.txt)
    [ "$(git branch --show-current)" = "$BRANCH" ] || die "Switch to the $BRANCH branch first."
    git fetch origin master "$BRANCH"
    [ "$(git rev-parse HEAD)" = "$(git rev-parse "origin/$BRANCH")" ] || die "Push $BRANCH first."
    git merge-base --is-ancestor origin/master HEAD || die "master has new commits. Merge them and rebuild."

    log "Updating master and tagging v$VERSION"
    push origin "HEAD:master"
    git tag -a "v$VERSION" -m "Tetrar v$VERSION for macOS and Windows" HEAD
    push origin "v$VERSION"

    log "Uploading the draft release"
    cat > "$WORK/notes.md" <<EOF
Catch falling blocks with your hand, twist your wrist to rotate them, and open your fingers to drop them.

**The hand tracker works offline from the first launch.** Each download includes Python, the MediaPipe hand models and a custom OpenCV build. No separate installation is needed.

- **Mac with Apple silicon (M1 or later):** \`$MAC_ZIP_ARM\`
- **Intel Mac:** \`$MAC_ZIP_INTEL\`
- **Windows 10 or 11 (64-bit):** \`$WIN_ZIP\`. Extract the whole ZIP, then run \`Tetrar.exe\` inside the Tetrar folder.

We recommend macOS 14.6 or later for the bundled MediaPipe libraries. The Mac apps are ad hoc signed and have not been notarized. The Windows game executable is unsigned. Your operating system may show a warning. Allow camera access when prompted.

Press **C** to switch the camera on or off and **R** to restart the game. \`SHA256SUMS.txt\` lists the checksum of each download.
EOF
    gh release create "v$VERSION" --draft --verify-tag --title "Tetrar v$VERSION" --notes-file "$WORK/notes.md" \
        "$OUT/$MAC_ZIP_ARM" "$OUT/$MAC_ZIP_INTEL" "$OUT/$WIN_ZIP" "$OUT/SHA256SUMS.txt"

    log "Checking the uploaded files"
    for file in "$MAC_ZIP_ARM" "$MAC_ZIP_INTEL" "$WIN_ZIP" SHA256SUMS.txt; do
        local remote local_sum
        # Draft releases can't be looked up by tag, so search the list.
        remote=$(gh api 'repos/{owner}/{repo}/releases' --jq \
            ".[] | select(.tag_name == \"v$VERSION\") | .assets[] | select(.name == \"$file\") | .digest")
        local_sum="sha256:$(shasum -a 256 "$OUT/$file" | cut -d' ' -f1)"
        [ "$remote" = "$local_sum" ] || die "$file on GitHub doesn't match the local file ($remote)"
        echo "$file matches"
    done
    gh release edit "v$VERSION" --draft=false --latest
    gh release view "v$VERSION" --json url --jq .url
}

case "$COMMAND" in
    build) build ;;
    publish) publish ;;
    *) sed -n '2,6p' "$0"; exit 1 ;;
esac
