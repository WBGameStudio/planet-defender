#!/bin/sh
# Downloads the Firebase Unity packages the project references from Packages/manifest.json ("file:../GooglePackages/...").
# They are not in git (com.google.firebase.app alone is ~60 MB). Run once after cloning, before opening Unity.
set -e
cd "$(dirname "$0")/.."
mkdir -p GooglePackages
VERSION=14.2.0
for p in com.google.firebase.app com.google.firebase.analytics com.google.firebase.crashlytics; do
  f="GooglePackages/$p-$VERSION.tgz"
  [ -f "$f" ] && { echo "have $f"; continue; }
  curl -fL --retry 3 -o "$f" "https://dl.google.com/games/registry/unity/$p/$p-$VERSION.tgz"
  echo "got $f"
done
