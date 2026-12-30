#!/bin/bash
# Compile the PULSE player plug-in from this repository. No Unity launch or microphone access.
set -euo pipefail
cd "$(dirname "$0")/../.."
out="${1:-New Unity Project/Assets/Plugins/PulseSpeech/macOS/libPulseSpeech.dylib}"
mkdir -p "$(dirname "$out")"
xcrun --sdk macosx clang -dynamiclib -fobjc-arc -Wall -Wextra -Werror -Os \
    -arch arm64 -arch x86_64 -mmacosx-version-min=12.0 -fvisibility=hidden \
    -install_name @rpath/libPulseSpeech.dylib -framework Foundation -framework AVFoundation \
    -framework Speech tools/PulseSpeech/PulseSpeech.m -o "$out"
/usr/bin/codesign --force --sign - --timestamp=none "$out"
/usr/bin/codesign --verify --strict --all-architectures "$out"
