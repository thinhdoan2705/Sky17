#!/usr/bin/env bash
# Builds the Express Sky17 iPhone apps (customer, driver, store, admin). Run on a Mac with Xcode.
#
#   Simulator (no Apple account needed):
#     ./mobile/build-ios.sh --simulator --url http://localhost:5271            # all four, installed on the booted simulator
#     ./mobile/build-ios.sh --simulator --apps driver --url http://localhost:5271
#
#   Device / TestFlight / App Store (.ipa, needs an Apple Developer account, one App ID + provisioning profile per app):
#     ./mobile/build-ios.sh --url https://sky17.ten-mien.vn \
#        --sign "Apple Distribution: Cong ty ABC (TEAMID1234)" \
#        --profile-customer "Sky17 Customer AppStore" --profile-driver "Sky17 Driver AppStore" \
#        --profile-seller "Sky17 Store AppStore" --profile-admin "Sky17 Admin AppStore"
#
# Each app opens its own login page (/login, /driver/login, /seller/login, /admin/login).
# Without --url the app asks for the server address on first launch. Output: artifacts/ios/.
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
PROJECT="$ROOT/mobile/Sky17.iOS/Sky17.iOS.csproj"
OUT="$ROOT/artifacts/ios"
APPS="customer driver seller admin"
URL=""
VERSION="1.0.0"
BUILD="1"
SIMULATOR=0
SIGN=""
WEBDEBUG=false
PROFILE_customer=""; PROFILE_driver=""; PROFILE_seller=""; PROFILE_admin=""  # bash 3.2 (macOS): no associative arrays

while [[ $# -gt 0 ]]; do
  case "$1" in
    --apps) APPS="${2//,/ }"; shift 2 ;;
    --url) URL="$2"; shift 2 ;;
    --version) VERSION="$2"; shift 2 ;;
    --build) BUILD="$2"; shift 2 ;;
    --simulator) SIMULATOR=1; shift ;;
    --webdebug) WEBDEBUG=true; shift ;;
    --sign) SIGN="$2"; shift 2 ;;
    --profile-customer) PROFILE_customer="$2"; shift 2 ;;
    --profile-driver) PROFILE_driver="$2"; shift 2 ;;
    --profile-seller) PROFILE_seller="$2"; shift 2 ;;
    --profile-admin) PROFILE_admin="$2"; shift 2 ;;
    -h|--help) sed -n '2,17p' "$0"; exit 0 ;;
    *) echo "Unknown option: $1" >&2; exit 1 ;;
  esac
done

if [[ "$(uname)" != "Darwin" ]]; then echo "iOS apps can only be built on macOS (Xcode)." >&2; exit 1; fi
if [[ -n "$URL" && ! "$URL" =~ ^https?:// ]]; then echo "--url must start with http:// or https://" >&2; exit 1; fi
[[ -z "$URL" ]] && echo "warning: no --url, the apps will ask for the server address on first launch." >&2
[[ "$URL" == http://* ]] && echo "warning: http:// is for testing; GPS and App Store review need https://." >&2
mkdir -p "$OUT"

common=(-f net10.0-ios -p:Sky17BaseUrl="$URL" -p:ApplicationDisplayVersion="$VERSION" -p:ApplicationVersion="$BUILD" -p:Sky17WebDebug="$WEBDEBUG" -nologo -v q)

for app in $APPS; do
  case "$app" in customer|driver|seller|admin) ;; *) echo "Unknown app '$app' (customer | driver | seller | admin)" >&2; exit 1 ;; esac
  echo "==> $app"
  if [[ $SIMULATOR == 1 ]]; then
    rid="iossimulator-$( [[ "$(uname -m)" == arm64 ]] && echo arm64 || echo x64 )"
    dotnet build "$PROJECT" -c Debug -r "$rid" -p:Sky17App="$app" "${common[@]}"
    appdir="$(find "$ROOT/mobile/Sky17.iOS/bin/$app/Debug" -maxdepth 4 -name 'Sky17.app' -type d | head -1)"
    rm -rf "$OUT/sky17-$app-simulator.app"; cp -R "$appdir" "$OUT/sky17-$app-simulator.app"
    if xcrun simctl list devices booted | grep -q Booted; then
      xcrun simctl install booted "$OUT/sky17-$app-simulator.app" && echo "    installed on the booted simulator"
    else
      echo "    boot a simulator (open -a Simulator) and run: xcrun simctl install booted $OUT/sky17-$app-simulator.app"
    fi
  else
    pvar="PROFILE_$app"; profile="${!pvar}"
    if [[ -z "$SIGN" || -z "$profile" ]]; then echo "Device builds need --sign and --profile-$app (see mobile/README.md)." >&2; exit 1; fi
    dotnet publish "$PROJECT" -c Release -r ios-arm64 -p:Sky17App="$app" "${common[@]}" \
      -p:ArchiveOnBuild=false -p:CodesignKey="$SIGN" -p:CodesignProvision="$profile"
    ipa="$(find "$ROOT/mobile/Sky17.iOS/bin/$app/Release" -name '*.ipa' -newer "$PROJECT" | head -1)"
    [[ -z "$ipa" ]] && ipa="$(find "$ROOT/mobile/Sky17.iOS/bin/$app/Release" -name '*.ipa' | head -1)"
    cp "$ipa" "$OUT/sky17-$app.ipa"
    echo "    $OUT/sky17-$app.ipa"
  fi
done
echo "Done. Output in $OUT"
