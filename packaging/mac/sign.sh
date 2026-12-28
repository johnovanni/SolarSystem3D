#!/bin/bash
# Signs the Mac's application, has Apple check it ("notarization"), and packs it for download. Runs on a Mac with Xcode.
#
#   packaging/mac/sign.sh "out/Qapow Solar System 3D.app" out/SolarSystem3D-mac.zip
#
# From the environment, never from the command line, where other programs could read it:
#   SIGN_IDENTITY                      the certificate's name in the keychain, "Developer ID Application: ..."
#   NOTARY_KEY, NOTARY_KEY_ID, NOTARY_ISSUER   the file of the key for App Store Connect, its id, and the issuer's id
# Without SIGN_IDENTITY the app is signed for a try only: a Mac that downloads it asks before it opens it. How to get all of these: docs/apple-signing.md.
set -euo pipefail

app=$1
zip=$2
entitlements="$(cd "$(dirname "$0")" && pwd)/entitlements.plist"
identity=${SIGN_IDENTITY:-}

if [[ -n $identity ]]; then
  : "${NOTARY_KEY:?is not set}" "${NOTARY_KEY_ID:?is not set}" "${NOTARY_ISSUER:?is not set}"
  how=(--force --options runtime --timestamp --sign "$identity")
else
  echo "No certificate: signing for a try only."
  how=(--force --options runtime --sign -)
fi

# The only right that is asked for in entitlements.plist: .NET turns the code of the app into that of the computer while it runs. (No remarks in that file: macOS cannot read them there.)
# From the inside to the outside: each library, then the program together with the whole application.
find "$app/Contents/MacOS" -type f ! -name SolarSystem3D.App -print0 | while IFS= read -r -d '' file; do
  codesign "${how[@]}" "$file"
done
# Without a certificate the libraries have no team in common with the program, which the hardened runtime would refuse.
if [[ -z $identity ]]; then
  loose="$(mktemp -d)/entitlements.plist"
  cp "$entitlements" "$loose"
  /usr/libexec/PlistBuddy -c "Add :com.apple.security.cs.disable-library-validation bool true" "$loose"
  entitlements=$loose
fi
codesign "${how[@]}" --entitlements "$entitlements" "$app"
codesign --verify --strict --verbose=2 "$app"

if [[ -n $identity ]]; then
  sent="$(mktemp -d)/sent.zip"
  answer="$(mktemp)"
  key=(--key "$NOTARY_KEY" --key-id "$NOTARY_KEY_ID" --issuer "$NOTARY_ISSUER")
  ditto -c -k --keepParent "$app" "$sent"
  xcrun notarytool submit "$sent" "${key[@]}" --wait --timeout 60m --output-format json > "$answer" || true # what went wrong is said below
  status=$(plutil -extract status raw -o - "$answer" || true)
  echo "Apple's check: $status"
  if [[ $status != Accepted ]]; then
    cat "$answer"
    id=$(plutil -extract id raw -o - "$answer") && xcrun notarytool log "$id" "${key[@]}" || true
    exit 1
  fi
  # With the ticket inside, the app also opens on a Mac without the internet.
  xcrun stapler staple "$app"
  xcrun stapler validate "$app"
  spctl --assess --type execute --verbose=2 "$app"
fi

rm -f "$zip"
ditto -c -k --keepParent "$app" "$zip"
ls -l "$zip"
