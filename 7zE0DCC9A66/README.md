# CarX Sport Steering Wheels — Nexus Mods review, mod 15, version 1

Source for the two compiled plugins and the installer in CarX_Full_WT043_Pilot081_TRD02.zip.
Release ZIP SHA-256 ade902c3f06e54344f57aaccb937d1f90e39f65cae77573e318a2e536dc6d043

## Build on Linux x64

The verified rebuild uses the .NET runtime 6.0.36 and Roslyn 4.8.0. Use an isolated build directory. No game installation, game assets or installer execution is needed for review. Run these commands from the directory containing this README, using Bash, curl, tar and unzip.

    mkdir -p runtime compiler
    curl -fL https://builds.dotnet.microsoft.com/dotnet/Runtime/6.0.36/dotnet-runtime-6.0.36-linux-x64.tar.gz -o runtime.tar.gz
    tar -xzf runtime.tar.gz -C runtime
    curl -fL https://api.nuget.org/v3-flatcontainer/microsoft.net.compilers.toolset/4.8.0/microsoft.net.compilers.toolset.4.8.0.nupkg -o compiler.zip
    unzip -q compiler.zip -d compiler
    export PATH="$PWD/runtime:$PATH"
    export RT="$PWD/runtime/shared/Microsoft.NETCore.App/6.0.36"
    export CSC="$PWD/compiler/tasks/netcore/bincore/csc.dll"
    bash build.sh

## Review

- Wheels/WheelTuning.cs builds output/WheelTuning.dll (0.4.3). It implements cockpit wheel selection and stores selections in BepInEx configuration.
- Pilot/S13Pilot.cs and Pilot/Rig.cs build output/S13Pilot.dll (0.8.1). They read S13Pilot.dat and animate the cockpit driver.
- Each folder includes minimal compile-time API stubs in base.cs, core.cs, interop.cs and unity.cs. These are compiled separately in a temporary directory. Never install those reference DLLs. Runtime assemblies come from the game and BepInEx 6 IL2CPP.
- Installer contains copies of the release command scripts, PowerShell installer and file manifest for inspection. It backs up and replaces the local plugins and five Unity bundles and supports rollback. The source package omits the game data bundles and pilot data. These are data inputs, not required to compile either DLL. This source package is not an installer.

Optional verification with Python 3.9+ after building, using the original distribution ZIP as input

    python3 compare.py /path/to/CarX_Full_WT043_Pilot081_TRD02.zip

The comparison ignores only the PE timestamp and the 16-byte module GUID in each compiled assembly. It checks the installer files byte for byte. Release DLL hashes are also in Installer/CarXFull/files.csv.
