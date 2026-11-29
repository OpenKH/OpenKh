#!/bin/sh
##############################################################################
# Builds the openkh-mods-manager .deb (Avalonia app + openkh-mods + Panacea) for Debian / Ubuntu.
#   packaging/linux/build-deb.sh [--panacea-from <dir>]
# Needs dpkg-deb. Output: target/deb/openkh-mods-manager_*_amd64.deb
##############################################################################
set -e

ROOT="$(CDPATH= cd -- "$(dirname -- "$0")/../.." && pwd)"
HERE="$ROOT/packaging/linux"
OUT="$ROOT/target/deb"
PKG="$OUT/root"

VERSION="$(sh "$HERE/stage.sh" "$@" | tail -1)"
DEB_VERSION="$VERSION-1+git$(git -C "$ROOT" rev-parse --short HEAD)"

rm -rf "$OUT"
mkdir -p "$PKG/DEBIAN" "$PKG/usr/lib" "$PKG/usr/bin" "$PKG/usr/share/applications" \
    "$PKG/usr/share/icons/hicolor/256x256/apps" "$PKG/usr/share/doc/openkh-mods-manager"
cp -a "$ROOT/target/stage/openkh-mods-manager" "$PKG/usr/lib/"
ln -s /usr/lib/openkh-mods-manager/openkh-mods-manager "$PKG/usr/bin/openkh-mods-manager"
ln -s /usr/lib/openkh-mods-manager/openkh-mods "$PKG/usr/bin/openkh-mods"
install -m644 "$HERE/openkh-mods-manager.desktop" "$PKG/usr/share/applications/"
install -m644 "$HERE/openkh-mods-manager.png" "$PKG/usr/share/icons/hicolor/256x256/apps/"
install -m644 "$ROOT/LICENSE" "$ROOT/NOTICE" "$HERE/THIRD-PARTY.md" "$PKG/usr/share/doc/openkh-mods-manager/"
cat > "$PKG/usr/share/doc/openkh-mods-manager/copyright" <<COPYRIGHT
Format: https://www.debian.org/doc/packaging-manuals/copyright-format/1.0/
Upstream-Name: OpenKH Mods Manager for Linux
Source: https://github.com/OpenKH/OpenKh

Files: *
Copyright: OpenKH Team and Contributors
License: Apache-2.0
 See /usr/share/doc/openkh-mods-manager/LICENSE and NOTICE.

Files: usr/lib/openkh-mods-manager/*.dll
Comment: OpenKH Panacea and the libraries it loads in the game, from OpenKH's release; see THIRD-PARTY.md and
 /usr/lib/openkh-mods-manager/licenses/.
COPYRIGHT
SIZE="$(du -sk "$PKG/usr" | cut -f1)"
cat > "$PKG/DEBIAN/control" <<CONTROL
Package: openkh-mods-manager
Version: $DEB_VERSION
Architecture: amd64
Maintainer: OpenKH-Linux <noreply@github.com>
Installed-Size: $SIZE
Depends: dotnet-runtime-10.0 | dotnet-runtime-9.0 | dotnet-runtime-8.0, xdg-utils, fontconfig, libx11-6, libice6, libsm6
Section: games
Priority: optional
Homepage: https://github.com/OpenKH/OpenKh
Description: OpenKH Mods Manager for the Kingdom Hearts PC games
 Native Linux Mods Manager for the Kingdom Hearts PC (Steam) games: install, update,
 enable and order mods, build them for Panacea and start the game through Steam.
 Includes openkh-mods, the same Mods Manager on the command line, and OpenKH Panacea.
CONTROL
dpkg-deb --root-owner-group --build "$PKG" "$OUT/openkh-mods-manager_${DEB_VERSION}_amd64.deb" >&2
ls -l "$OUT"/*.deb
