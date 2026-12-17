#!/usr/bin/env bash
set -euo pipefail

# Canal 420 — macOS Developer ID Code Signing, Notarization & Stapling Script (PDR-P04 / B5-01)
# All signing identities and Apple credentials are read strictly from environment variables.
# Never commit certificates, Apple IDs, team IDs, or app-specific passwords into the repository.

usage() {
  cat <<'EOF'
Usage: Tools/sign_notarize_macos.sh [options]

Options:
  --app <path>            Path to .app bundle (default: Builds/macOS/Canal 420.app)
  --entitlements <path>   Optional entitlements .plist for hardened runtime
  --skip-notarize         Sign and verify bundle only (skip notarytool + stapler)
  --dry-run               Validate inputs/architecture and print commands without signing
  -h, --help              Show this help message

Required Environment Variables (unless --dry-run):
  APPLE_SIGN_IDENTITY     Developer ID Application certificate common name or SHA-1
  And for notarization (unless --skip-notarize):
    APPLE_NOTARY_PROFILE  Keychain profile configured with `xcrun notarytool store-credentials`
    OR all three of:
      APPLE_ID            Apple Developer account email
      APPLE_TEAM_ID       10-character Apple Developer Team ID
      APPLE_APP_PASSWORD  App-specific password for notarytool
EOF
}

APP_PATH="Builds/macOS/Canal 420.app"
ENTITLEMENTS_PATH=""
SKIP_NOTARIZE=0
DRY_RUN=0

while [[ $# -gt 0 ]]; do
  case "$1" in
    --app)
      APP_PATH="${2:-}"
      shift 2
      ;;
    --entitlements)
      ENTITLEMENTS_PATH="${2:-}"
      shift 2
      ;;
    --skip-notarize)
      SKIP_NOTARIZE=1
      shift
      ;;
    --dry-run)
      DRY_RUN=1
      shift
      ;;
    -h|--help)
      usage
      exit 0
      ;;
    *)
      echo "[Canal 420 Sign] Unknown argument: $1" >&2
      usage >&2
      exit 2
      ;;
  esac
done

if [[ -z "$APP_PATH" ]]; then
  echo "[Canal 420 Sign] --app path cannot be empty." >&2
  exit 2
fi

if [[ "$DRY_RUN" -eq 0 ]]; then
  if [[ "$(uname -s)" != "Darwin" ]]; then
    echo "[Canal 420 Sign] macOS codesign/notarytool requires macOS (Darwin)." >&2
    exit 1
  fi
  if [[ ! -d "$APP_PATH" ]]; then
    echo "[Canal 420 Sign] App bundle not found: $APP_PATH" >&2
    exit 1
  fi
  if [[ -z "${APPLE_SIGN_IDENTITY:-}" ]]; then
    echo "[Canal 420 Sign] Missing APPLE_SIGN_IDENTITY environment variable." >&2
    exit 1
  fi
  if [[ "$SKIP_NOTARIZE" -eq 0 && -z "${APPLE_NOTARY_PROFILE:-}" ]]; then
    if [[ -z "${APPLE_ID:-}" || -z "${APPLE_TEAM_ID:-}" || -z "${APPLE_APP_PASSWORD:-}" ]]; then
      echo "[Canal 420 Sign] Provide APPLE_NOTARY_PROFILE or APPLE_ID + APPLE_TEAM_ID + APPLE_APP_PASSWORD." >&2
      exit 1
    fi
  fi
fi

if [[ -n "$ENTITLEMENTS_PATH" && ! -f "$ENTITLEMENTS_PATH" ]]; then
  echo "[Canal 420 Sign] Entitlements file not found: $ENTITLEMENTS_PATH" >&2
  exit 1
fi

MACOS_BIN_DIR="$APP_PATH/Contents/MacOS"
if [[ -d "$MACOS_BIN_DIR" ]]; then
  MAIN_EXEC="$(find "$MACOS_BIN_DIR" -maxdepth 1 -type f -perm -111 | head -n 1 || true)"
  if [[ -n "$MAIN_EXEC" && -x /usr/bin/lipo ]]; then
    ARCH_INFO="$(lipo -archs "$MAIN_EXEC" 2>/dev/null || true)"
    echo "[Canal 420 Sign] Detected executable architectures: ${ARCH_INFO:-unknown} ($MAIN_EXEC)"
    if [[ -n "$ARCH_INFO" && "$ARCH_INFO" != *"arm64"* ]]; then
      echo "[Canal 420 Sign] ERROR: Expected arm64 architecture per PDR-P04, found '$ARCH_INFO'." >&2
      exit 1
    fi
  fi
fi

CODESIGN_ARGS=(--force --deep --options runtime --timestamp)
if [[ -n "$ENTITLEMENTS_PATH" ]]; then
  CODESIGN_ARGS+=(--entitlements "$ENTITLEMENTS_PATH")
fi

SIGN_IDENTITY_DISPLAY="${APPLE_SIGN_IDENTITY:-<APPLE_SIGN_IDENTITY>}"
ZIP_PATH="${TMPDIR:-/tmp}/Canal420_Notarize_$(date -u +%Y%m%d_%H%M%SZ).zip"

if [[ "$DRY_RUN" -eq 1 ]]; then
  echo "[Canal 420 Sign] DRY-RUN MODE (no bundle mutations or Apple submissions)"
  echo "  codesign ${CODESIGN_ARGS[*]} --sign \"$SIGN_IDENTITY_DISPLAY\" \"$APP_PATH\""
  echo "  codesign --verify --deep --strict --verbose=2 \"$APP_PATH\""
  if [[ "$SKIP_NOTARIZE" -eq 0 ]]; then
    echo "  /usr/bin/ditto -c -k --keepParent \"$APP_PATH\" \"$ZIP_PATH\""
    if [[ -n "${APPLE_NOTARY_PROFILE:-}" ]]; then
      echo "  xcrun notarytool submit \"$ZIP_PATH\" --keychain-profile \"<APPLE_NOTARY_PROFILE>\" --wait"
    else
      echo "  xcrun notarytool submit \"$ZIP_PATH\" --apple-id \"<APPLE_ID>\" --team-id \"<APPLE_TEAM_ID>\" --password \"<APPLE_APP_PASSWORD>\" --wait"
    fi
    echo "  xcrun stapler staple \"$APP_PATH\""
    echo "  spctl --assess --type execute --verbose=2 \"$APP_PATH\""
  fi
  exit 0
fi

cleanup() {
  rm -f "$ZIP_PATH"
}
trap cleanup EXIT

echo "[Canal 420 Sign] Signing '$APP_PATH' (hardened runtime + timestamp)..."
codesign "${CODESIGN_ARGS[@]}" --sign "$APPLE_SIGN_IDENTITY" "$APP_PATH"

echo "[Canal 420 Sign] Verifying signature..."
codesign --verify --deep --strict --verbose=2 "$APP_PATH"

if [[ "$SKIP_NOTARIZE" -eq 1 ]]; then
  echo "[Canal 420 Sign] Signed & verified (--skip-notarize)."
  exit 0
fi

echo "[Canal 420 Sign] Archiving bundle for notarization..."
/usr/bin/ditto -c -k --keepParent "$APP_PATH" "$ZIP_PATH"

echo "[Canal 420 Sign] Submitting to Apple Notary Service..."
if [[ -n "${APPLE_NOTARY_PROFILE:-}" ]]; then
  xcrun notarytool submit "$ZIP_PATH" --keychain-profile "$APPLE_NOTARY_PROFILE" --wait
else
  xcrun notarytool submit "$ZIP_PATH" \
    --apple-id "$APPLE_ID" \
    --team-id "$APPLE_TEAM_ID" \
    --password "$APPLE_APP_PASSWORD" \
    --wait
fi

echo "[Canal 420 Sign] Stapling notarization ticket..."
xcrun stapler staple "$APP_PATH"

echo "[Canal 420 Sign] Assessing Gatekeeper acceptance..."
spctl --assess --type execute --verbose=2 "$APP_PATH"
echo "[Canal 420 Sign] Completed signing, notarization, and stapling."
