#!/bin/sh
##############################################################################
# Publishes the Linux Mods Manager into target/stage/openkh-mods-manager (Avalonia app,
# openkh-mods, Panacea's DLLs, licences) and prints the package version on its last line.
# Used by build-rpm.sh and build-deb.sh.
#   packaging/linux/stage.sh [--panacea-from <dir>]
##############################################################################
set -e

ROOT="$(CDPATH= cd -- "$(dirname -- "$0")/../.." && pwd)"
HERE="$ROOT/packaging/linux"
STAGE="$ROOT/target/stage/openkh-mods-manager"
PANACEA_FROM=""
[ "$1" = "--panacea-from" ] && PANACEA_FROM="$2"

DLLS="OpenKH.Panacea.dll avcodec-vgmstream-59.dll avformat-vgmstream-59.dll avutil-vgmstream-57.dll bass.dll
bass_vgmstream.dll libatrac9.dll libcelt-0061.dll libcelt-0110.dll libg719_decode.dll libmpg123-0.dll
libspeex-1.dll libvorbis.dll swresample-vgmstream-4.dll"

rm -rf "$ROOT/target/stage"
mkdir -p "$STAGE"

for project in OpenKh.Tools.ModsManager.Avalonia OpenKh.Command.ModsManager; do
    DOTNET_ROLL_FORWARD=Major dotnet publish "$ROOT/$project" -c Release \
        -o "$STAGE" -p:DebugType=None -p:DebugSymbols=false --nologo -v q >&2
done
# Only Linux x64 native libraries are used by the package; the others (and debug symbols) are dropped.
find "$STAGE/runtimes" -mindepth 1 -maxdepth 1 ! -name linux-x64 -exec rm -rf {} +
find "$STAGE" -name '*.pdb' -delete

if [ -z "$PANACEA_FROM" ]; then
    TAG="$(cat "$HERE/panacea-release.txt")"
    PANACEA_FROM="$ROOT/target/panacea"
    mkdir -p "$PANACEA_FROM"
    curl -fsSL -o "$ROOT/target/openkh.zip" "https://github.com/OpenKH/OpenKh/releases/download/$TAG/openkh.zip"
    # Panacea is injected into the game: only the release's known file is used.
    (cd "$ROOT/target" && sha256sum -c "$HERE/panacea-release.sha256" >&2)
    for dll in $DLLS; do
        unzip -q -j -o "$ROOT/target/openkh.zip" "openkh/Apps/$dll" -d "$PANACEA_FROM"
    done
    rm "$ROOT/target/openkh.zip"
fi
for dll in $DLLS; do
    cp "$PANACEA_FROM/$dll" "$STAGE/"
done
cp "$ROOT/LICENSE" "$ROOT/NOTICE" "$HERE/THIRD-PARTY.md" "$STAGE/"
mkdir -p "$STAGE/licenses"
cp "$ROOT/OpenKh.Research.Panacea/Dependencies/COPYING_BASS_VGMSTREAM" "$ROOT/OpenKh.Research.Panacea/Dependencies/COPYING_VGMSTREAM" "$STAGE/licenses/"

grep -o '<AssemblyVersion>[^<]*' "$ROOT/OpenKh.Tools.ModsManager/OpenKh.Tools.ModsManager.csproj" | cut -d'>' -f2 | sed 's/\.0$//'
