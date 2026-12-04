#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_VERSION_FILE="$SCRIPT_DIR/ProjectSettings/ProjectVersion.txt"
EXECUTE_METHOD="BitCraft.CompilationCheck.BatchModeRunner.Run"

if [[ ! -f "$PROJECT_VERSION_FILE" ]]; then
    echo "Could not find Unity project version file at $PROJECT_VERSION_FILE" >&2
    exit 1
fi

PROJECT_VERSION="$(sed -n 's/^m_EditorVersion: //p' "$PROJECT_VERSION_FILE" | head -n 1)"
if [[ -z "$PROJECT_VERSION" ]]; then
    echo "Could not read m_EditorVersion from $PROJECT_VERSION_FILE" >&2
    exit 1
fi

declare -a UNITY_CANDIDATES=()

append_candidate() {
    local candidate="$1"

    if [[ -n "$candidate" ]]; then
        UNITY_CANDIDATES+=("$candidate")
    fi
}

default_config_name=""
case "$OSTYPE" in
    darwin*)
        default_config_name="MacDevelopment"
        append_candidate "${UNITY_PATH:-}"
        append_candidate "/Applications/Unity/${PROJECT_VERSION}/Unity.app/Contents/MacOS/Unity"
        append_candidate "/Applications/Unity/Hub/Editor/${PROJECT_VERSION}/Unity.app/Contents/MacOS/Unity"
        append_candidate "/Applications/Unity/Unity.app/Contents/MacOS/Unity"
        append_candidate "/Applications/Unity/Contents/MacOS/Unity"
        ;;
    linux*)
        default_config_name="LinuxDevelopment"
        append_candidate "${UNITY_PATH:-}"
        append_candidate "$HOME/.local/bin/Editor/Unity"
        append_candidate "$HOME/Unity/Hub/Editor/${PROJECT_VERSION}/Editor/Unity"
        append_candidate "/opt/Unity/Hub/Editor/${PROJECT_VERSION}/Editor/Unity"
        append_candidate "/opt/Unity/Editor/Unity"
        append_candidate "/usr/local/bin/unity-editor"
        ;;
    msys*|mingw*|cygwin*)
        default_config_name="Windows64Development"
        append_candidate "${UNITY_PATH:-}"
        append_candidate "/c/Program Files/Unity/Hub/Editor/${PROJECT_VERSION}/Editor/Unity.exe"
        append_candidate "/c/Program Files/Unity/Editor/Unity.exe"
        append_candidate "/c/Program Files/Unity/Hub/Editor/${PROJECT_VERSION}/Unity.exe"
        ;;
    *)
        echo "Unsupported platform: $OSTYPE" >&2
        exit 1
        ;;
esac

if command -v unity >/dev/null 2>&1; then
    append_candidate "$(command -v unity)"
fi

if command -v unity-editor >/dev/null 2>&1; then
    append_candidate "$(command -v unity-editor)"
fi

config_name="${COMPILATION_CONFIG:-$default_config_name}"

# --without-vendors: compile the public (vendor-free) project instead of this one. A scripts-only copy of
# what OpenSource/publish.py would publish is written to publish/vendor-free-compile (paid Asset Store packages
# removed, their scripting defines stripped) and compiled there, so this project is left untouched.
WITHOUT_VENDORS=0
if [[ "${1:-}" == "--without-vendors" ]]; then
    WITHOUT_VENDORS=1
    shift
fi

if [[ $# -gt 0 && "${1:-}" != -* ]]; then
    config_name="$1"
    shift
fi

UNITY_BINARY=""
for candidate in "${UNITY_CANDIDATES[@]}"; do
    if [[ -x "$candidate" ]]; then
        UNITY_BINARY="$candidate"
        break
    fi
done

if [[ -z "$UNITY_BINARY" ]]; then
    echo "Could not find a Unity editor binary for version $PROJECT_VERSION." >&2
    echo "Set UNITY_PATH to override discovery." >&2
    printf 'Checked:\n' >&2
    printf '  %s\n' "${UNITY_CANDIDATES[@]}" >&2
    exit 1
fi

PROJECT_PATH="$SCRIPT_DIR"
if [[ $WITHOUT_VENDORS -eq 1 ]]; then
    PROJECT_PATH="$SCRIPT_DIR/publish/vendor-free-compile"
    echo "Building vendor-free compile tree in $PROJECT_PATH"
    python3 "$SCRIPT_DIR/OpenSource/vendor_free_compile_tree.py" "$PROJECT_PATH"
fi
if [[ "$OSTYPE" == msys* || "$OSTYPE" == mingw* || "$OSTYPE" == cygwin* ]]; then
    if command -v cygpath >/dev/null 2>&1; then
        PROJECT_PATH="$(cygpath -w "$PROJECT_PATH")"
    fi
fi

LOCKFILE_PATH="$PROJECT_PATH/Temp/UnityLockfile"
if [[ -f "$LOCKFILE_PATH" ]] && command -v lsof >/dev/null 2>&1; then
    if lsof "$LOCKFILE_PATH" >/dev/null 2>&1; then
        echo "Another Unity instance appears to have this project open." >&2
        echo "Close the other editor or batchmode process and run compilation-check.sh again." >&2
        echo "Lock file: $LOCKFILE_PATH" >&2
        exit 1
    fi
fi

OUTPUT_DIR="$SCRIPT_DIR/Library/ProjectCompilationCheckOutput/${config_name}/${PROJECT_VERSION}"
if [[ $WITHOUT_VENDORS -eq 1 ]]; then
    OUTPUT_DIR="$SCRIPT_DIR/Library/ProjectCompilationCheckOutput/VendorFree-${config_name}/${PROJECT_VERSION}"
fi
LOG_PATH="$OUTPUT_DIR/UnityCompilation.log"
COMPILATION_OUTPUT_PATH="$OUTPUT_DIR/CompilationOutput.json"

rm -rf "$OUTPUT_DIR"
mkdir -p "$OUTPUT_DIR"

echo "Using Unity editor: $UNITY_BINARY"
echo "Using Unity version: $PROJECT_VERSION"
echo "Using compilation config: $config_name"
echo "Writing Unity log to: $LOG_PATH"
echo "Writing compilation output to: $COMPILATION_OUTPUT_PATH"

set +e
"$UNITY_BINARY" \
    -batchmode \
    -nographics \
    -quit \
    -ignorecompileerrors \
    -accept-apiupdate \
    -silent-crashes \
    -projectPath "$PROJECT_PATH" \
    -executeMethod "$EXECUTE_METHOD" \
    -configName "$config_name" \
    -compilationOutput "$COMPILATION_OUTPUT_PATH" \
    -logFile "$LOG_PATH" \
    "$@"
exit_code=$?
set -e

if [[ $exit_code -eq 0 ]]; then
    echo "Compilation succeeded."
else
    echo "Compilation failed."
fi

echo "Unity log: $LOG_PATH"
echo "Compilation output: $COMPILATION_OUTPUT_PATH"

exit "$exit_code"
