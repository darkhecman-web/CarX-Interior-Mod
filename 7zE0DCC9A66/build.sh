#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")"
: "${CSC:?Set CSC to the absolute path of csc.dll}"
: "${RT:?Set RT to the absolute path of the .NET runtime folder}"
export DOTNET_PROCESSOR_COUNT=2
mkdir -p output
tmp=$(mktemp -d)
compile(){ dotnet "$CSC" -nologo -optimize+ -target:library -nostdlib -r:"$RT/System.Private.CoreLib.dll" -r:"$RT/System.Linq.dll" -r:"$RT/System.Runtime.dll" "$@"; }
for project in Pilot Wheels;do
(
  out="$PWD/output"
  mkdir "$tmp/$project"
  cp "$project"/*.cs "$tmp/$project/"
  cd "$tmp/$project"
  compile -out:Il2CppInterop.Runtime.dll interop.cs
  compile -out:UnityEngine.CoreModule.dll -r:Il2CppInterop.Runtime.dll unity.cs
  compile -out:BepInEx.Core.dll core.cs
  compile -out:BepInEx.Unity.IL2CPP.dll -r:BepInEx.Core.dll base.cs
  refs=BepInEx.Core.dll,BepInEx.Unity.IL2CPP.dll,UnityEngine.CoreModule.dll,Il2CppInterop.Runtime.dll
  if [ "$project" = Pilot ]; then
    compile -out:S13Pilot.dll -r:$refs S13Pilot.cs Rig.cs
    cp S13Pilot.dll "$out/"
  else
    compile -out:WheelTuning.dll -r:$refs WheelTuning.cs
    cp WheelTuning.dll "$out/"
  fi
)
done
echo "Plugins: $PWD/output. Temporary reference files: $tmp"
