#!/bin/bash
set -u

BUILD_TYPE="${1:-Dev_MyKet}"
EXPORT_TAKER="${2:-CLI}"
PROJECT="$(cd "$(dirname "$0")/../.." && pwd)"
SETTINGS="$PROJECT/Assets/Settings/BuildPipeline"
LOG="$PROJECT/Build/unity-build.log"

fail() {
  echo "$1"
  exit 1
}

if ! [[ "$BUILD_TYPE" =~ ^[A-Za-z][A-Za-z0-9_]*$ ]]; then
  fail "Unknown build type: $BUILD_TYPE"
fi

UNITY_VERSION="$(sed -n 's/^m_EditorVersion: *//p' "$PROJECT/ProjectSettings/ProjectVersion.txt" | tr -d '\r')"
[ -n "$UNITY_VERSION" ] || fail "No Unity version in $PROJECT/ProjectSettings/ProjectVersion.txt"
UNITY="/Applications/Unity/Hub/Editor/$UNITY_VERSION/Unity.app/Contents/MacOS/Unity"

ENUM_FILE="$(ls "$PROJECT"/Packages/noname-oneup-build-pipeline/Editor/BuildConfigs/BuildConfig.cs "$PROJECT"/Library/PackageCache/noname-oneup-build-pipeline@*/Editor/BuildConfigs/BuildConfig.cs 2>/dev/null | head -1)"
[ -n "$ENUM_FILE" ] || fail "Build pipeline package not found. Open the project in Unity once, then run this again."

TYPE_NUMBER="$(sed -n -E "s/^[[:space:]]*${BUILD_TYPE}[[:space:]]*=[[:space:]]*([0-9]+).*/\1/p" "$ENUM_FILE" | head -1)"
[ -n "$TYPE_NUMBER" ] || fail "Unknown build type: $BUILD_TYPE"

GUID="$(awk -v n="$TYPE_NUMBER" '
  /^  buildTypesConfig:/ { inList = 1; next }
  inList && /^  [^ -]/ { inList = 0 }
  inList && $0 ~ "^  - buildType: " n "$" { found = 1; next }
  found && /buildConfig:/ { if (match($0, /guid: [0-9a-f]+/)) print substr($0, RSTART + 6, RLENGTH - 6); exit }
' "$SETTINGS/BuildTypesConfig.asset" 2>/dev/null)"
[ -n "$GUID" ] || fail "No build config for $BUILD_TYPE in $SETTINGS/BuildTypesConfig.asset"

META="$(grep -rlx "guid: $GUID" "$SETTINGS" --include='*.asset.meta' 2>/dev/null | head -1)"
[ -n "$META" ] || META="$(grep -rlx "guid: $GUID" "$PROJECT/Assets" --include='*.asset.meta' 2>/dev/null | head -1)"
[ -n "$META" ] || fail "Build config of $BUILD_TYPE not found (guid $GUID)"
CONFIG="${META%.meta}"

case "$(sed -n -E 's/^  buildTarget: ([0-9]+).*/\1/p' "$CONFIG" | head -1)" in
  13) TARGET="Android" ;;
  9) TARGET="iOS" ;;
  20) TARGET="WebGL" ;;
  *) fail "Unsupported build target in $CONFIG" ;;
esac

NEEDS_PASSWORDS="no"
if [ "$TARGET" = "Android" ] && grep -q '^  hasCustomKeystore: 1' "$CONFIG"; then
  NEEDS_PASSWORDS="yes"
fi

PROJECT_OPEN="no"
if [ -f "$PROJECT/Temp/UnityLockfile" ] && lsof -t "$PROJECT/Temp/UnityLockfile" >/dev/null 2>&1; then
  PROJECT_OPEN="yes"
fi

if [ "${ONEUP_BUILD_DRY_RUN:-0}" = "1" ]; then
  echo "type=$BUILD_TYPE"
  echo "config=$CONFIG"
  echo "target=$TARGET"
  echo "passwords=$NEEDS_PASSWORDS"
  echo "unity=$UNITY"
  echo "projectOpen=$PROJECT_OPEN"
  exit 0
fi

[ -x "$UNITY" ] || fail "Unity $UNITY_VERSION not found at $UNITY"

if [ "$PROJECT_OPEN" = "yes" ]; then
  fail "This project is open in Unity. Close it first, then run this again."
fi

if [ "$NEEDS_PASSWORDS" = "yes" ]; then
  read -r -s -p "Keystore password: " ONEUP_KEYSTORE_PASS; echo
  read -r -s -p "Key alias password: " ONEUP_KEYALIAS_PASS; echo
  export ONEUP_KEYSTORE_PASS ONEUP_KEYALIAS_PASS
fi

mkdir -p "$PROJECT/Build"
MARKER="$(mktemp)"
echo "Building $BUILD_TYPE ($TARGET) on branch $(git -C "$PROJECT" branch --show-current 2>/dev/null). Log: $LOG"

"$UNITY" -batchmode -projectPath "$PROJECT" -buildTarget "$TARGET" \
  -executeMethod CommandLineBuild.Build \
  -oneupBuildType "$BUILD_TYPE" -oneupExportTaker "$EXPORT_TAKER" \
  -logFile "$LOG"
RESULT=$?

unset ONEUP_KEYSTORE_PASS ONEUP_KEYALIAS_PASS

if [ $RESULT -ne 0 ]; then
  rm -f "$MARKER"
  echo "Build failed (exit $RESULT). Errors:"
  grep -E "error|Error|CommandLineBuild" "$LOG" | tail -20
  exit $RESULT
fi

OUTPUT="$(find "$PROJECT/Build" -maxdepth 2 \( -name "*.apk" -o -name "*.aab" -o -name "*.xcodeproj" -o -name "index.html" \) -newer "$MARKER" 2>/dev/null | head -1)"
rm -f "$MARKER"
if [ -z "$OUTPUT" ]; then
  echo "Build finished. Output is in $PROJECT/Build"
else
  echo "Build done: $OUTPUT"
fi
