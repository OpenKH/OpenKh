#!/bin/sh
##############################################################################
# Installs openkh-mods (the OpenKH Mods Manager on the command line) for the
# current user, from this source tree. No root needed; the RPM replaces it.
#   files   -> ~/.local/lib/openkh-mods
#   command -> ~/.local/bin/openkh-mods
#
#   tools/linux/install-openkh-mods.sh              install or update
#   tools/linux/install-openkh-mods.sh --uninstall  remove (mods and settings are kept)
##############################################################################
set -e

LIB="${OPENKH_MODS_LIB:-$HOME/.local/lib/openkh-mods}"
BIN="${OPENKH_MODS_BIN:-$HOME/.local/bin}"
ROOT="$(CDPATH= cd -- "$(dirname -- "$0")/../.." && pwd)"

if [ "$1" = "--uninstall" ]; then
    rm -f "$BIN/openkh-mods"
    rm -rf "$LIB"
    echo "openkh-mods removed."
    exit 0
fi

if ! command -v dotnet >/dev/null 2>&1; then
    echo "The .NET SDK is required to build openkh-mods (Fedora: sudo dnf install dotnet-sdk-10.0)." >&2
    exit 1
fi

rm -rf "$LIB"
DOTNET_ROLL_FORWARD=Major dotnet publish "$ROOT/OpenKh.Command.ModsManager" -c Release -o "$LIB" \
    -p:DebugType=None -p:DebugSymbols=false --nologo -v q
mkdir -p "$BIN"
ln -sf "$LIB/openkh-mods" "$BIN/openkh-mods"
echo "openkh-mods installed: $BIN/openkh-mods"
case ":$PATH:" in
    *":$BIN:"*) ;;
    *) echo "Add $BIN to PATH to run it by name." ;;
esac
