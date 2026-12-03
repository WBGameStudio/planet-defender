#!/bin/bash
# Store builds from the command line. Close the Unity editor for this project first.
#   Tools/build-release.sh android   -> Builds/Android/PlanetDefender-<version>-<code>.aab (signed with the upload key)
#   Tools/build-release.sh ios       -> Builds/iOS/PlanetDefender (Xcode project; archive and upload from Xcode)
# Android needs PD_KEYSTORE_PASS (and PD_KEY_PASS if different); see Tools/create-upload-key.sh.
# Optional: PD_VERSION_CODE (Android), PD_BUILD_NUMBER and PD_APPLE_TEAM_ID (iOS).
set -euo pipefail
cd "$(dirname "$0")/.."

UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.4.8f1/Unity.app/Contents/MacOS/Unity}"
case "${1:-}" in
  android) TARGET=Android; METHOD=BatchAndroidRelease ;;
  ios)     TARGET=iOS;     METHOD=BatchIosRelease ;;
  *) echo "usage: $0 android|ios" >&2; exit 2 ;;
esac

mkdir -p Builds
LOG="Builds/release-${1}.log"
echo "Building $TARGET; log: $LOG"
# CocoaPods (iOS) fails with a Ruby encoding error without a UTF-8 locale.
export LANG="${LANG:-en_US.UTF-8}"
"$UNITY" -batchmode -nographics -projectPath "$PWD" -buildTarget "$TARGET" \
  -executeMethod "PlanetDefender.EditorTools.MobileBuildSetup.$METHOD" -logFile "$LOG"
grep -E "PD_(ANDROID|IOS)_(RELEASE|BUILD)" "$LOG" | tail -3
