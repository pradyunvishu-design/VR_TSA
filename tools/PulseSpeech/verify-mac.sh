#!/bin/bash
# Static builds only. No Unity Editor, device connection, microphone, or paid service.
set -euo pipefail
cd "$(dirname "$0")/../.."
version="$(awk '/m_EditorVersion:/ {gsub(/\r/,"",$2); print $2}' "New Unity Project/ProjectSettings/ProjectVersion.txt")"
editor="${UNITY_EDITOR_ROOT:-/Applications/Unity/Hub/Editor/$version}"
r="$editor/Unity.app/Contents/Resources/Scripting"
sdk="$r/DotNetSdk"
s="New Unity Project/Assets/Practice/Scripts/LocalSpeech"
p="New Unity Project/Assets/Plugins/PulseSpeech"
t="$PWD/tmp/speech-verify"
mkdir -p "$t"
export DOTNET_CLI_HOME="$t/.dotnet" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
compiler=("$sdk/dotnet" "$sdk"/sdk/*/Roslyn/bincore/csc.dll -nologo -nostdlib+ -warnaserror+ -langversion:9.0)
unity=("${compiler[@]}" -target:library -r:"$r/NetStandard/ref/2.1.0/netstandard.dll")
for f in "$r/Managed/UnityEngine/"{UnityEngine.CoreModule,UnityEngine.AndroidJNIModule,UnityEngine.SharedInternalsModule,UnityEditor.CoreModule,Unity.Scripting}.dll; do
    unity+=(-r:"$f")
done
for flag in UNITY_ANDROID UNITY_STANDALONE_OSX UNITY_STANDALONE_WIN UNITY_STANDALONE_LINUX \
            UNITY_EDITOR,UNITY_EDITOR_WIN,UNITY_STANDALONE_WIN UNITY_EDITOR,UNITY_EDITOR_OSX,UNITY_ANDROID; do
    echo "Checking $flag"
    "${unity[@]}" -out:"$t/$flag.dll" -define:"$flag" "$s"/*.cs
done
echo 'Checking macOS build callback'
"${unity[@]}" -define:UNITY_EDITOR,UNITY_EDITOR_OSX \
    -r:"$editor/PlaybackEngines/MacStandaloneSupport/UnityEditor.OSXStandalone.Extensions.dll" \
    -out:"$t/Editor.dll" "$s"/Editor/*.cs
runtime=()
for f in "$sdk"/packs/Microsoft.NETCore.App.Ref/*/ref/net8.0/*.dll; do runtime+=(-r:"$f"); done
"${compiler[@]}" "${runtime[@]}" -target:exe -out:"$t/SpeechTests.dll" \
    tools/PulseSpeech/SpeechTests.cs "$s/SpeechCapture.cs" "$s/Editor/PulseSpeechMacBuild.cs"
echo '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' \
    > "$t/SpeechTests.runtimeconfig.json"
"$sdk/dotnet" "$t/SpeechTests.dll" "$t"
/usr/bin/plutil -lint "$t/Fixture.plist"
tools/PulseSpeech/build-mac.sh "$t/libPulseSpeech.dylib"
cmp "$t/libPulseSpeech.dylib" "$p/macOS/libPulseSpeech.dylib"
xcrun --sdk macosx clang -fobjc-arc -Wall -Wextra -Werror -framework Foundation \
    -Wl,-rpath,@executable_path -L"$t" -lPulseSpeech tools/PulseSpeech/PrivacyGuard.m -o "$t/PrivacyGuard"
"$t/PrivacyGuard"
/usr/bin/xmllint --noout "$p/PulsePermissions.androidlib/src/main/AndroidManifest.xml"
echo 'Speech verification complete.'
