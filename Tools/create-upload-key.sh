#!/bin/bash
# Creates the Google Play upload key for Planet Defender (roadmap phase 4, signing).
# Run once, by the developer, from the repository root:  Tools/create-upload-key.sh
# keytool asks for the passwords and the certificate name; nothing is stored in the repository.
#
# Keep Keystore/planetdefender-upload.keystore and its passwords in a password manager and a backup.
# With Play App Signing, Google holds the real app signing key; a lost upload key can be reset from Play Console.
set -euo pipefail
cd "$(dirname "$0")/.."

KEYSTORE="Keystore/planetdefender-upload.keystore"
ALIAS="upload"

if [ -f "$KEYSTORE" ]; then
  echo "$KEYSTORE already exists; not overwriting it." >&2
  exit 1
fi

KEYTOOL="$(ls -d /Applications/Unity/Hub/Editor/6000.4.8f1/PlaybackEngines/AndroidPlayer/OpenJDK/bin/keytool 2>/dev/null || true)"
[ -x "$KEYTOOL" ] || KEYTOOL="$(command -v keytool || true)"
if [ -z "$KEYTOOL" ]; then
  echo "keytool not found: install Unity's Android module or a JDK." >&2
  exit 1
fi

mkdir -p Keystore
"$KEYTOOL" -genkeypair -v -keystore "$KEYSTORE" -alias "$ALIAS" -keyalg RSA -keysize 2048 -validity 10000

cat <<EOF

Created $KEYSTORE (alias "$ALIAS"). Release builds read the passwords from the environment:
  export PD_KEYSTORE_PASS='...'
  export PD_KEY_PASS='...'        # same as the keystore password unless you chose a different one
Then use Planet Defender > Release Build Android (AAB) in Unity, or Tools/build-release-android.sh.
EOF
