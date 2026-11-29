#!/bin/sh
##############################################################################
# Builds the openkh-mods-manager RPM (Avalonia app + openkh-mods + Panacea).
#   packaging/linux/build-rpm.sh [--panacea-from <dir>]
# Without --panacea-from, Panacea comes from the release in panacea-release.txt.
# Output: target/rpm/RPMS/x86_64/openkh-mods-manager-*.rpm
##############################################################################
set -e

ROOT="$(CDPATH= cd -- "$(dirname -- "$0")/../.." && pwd)"
HERE="$ROOT/packaging/linux"
TOP="$ROOT/target/rpm"

VERSION="$(sh "$HERE/stage.sh" "$@" | tail -1)"
RELEASE="1.git$(git -C "$ROOT" rev-parse --short HEAD)"

rm -rf "$TOP"
mkdir -p "$TOP/SOURCES"
tar -cf "$TOP/SOURCES/openkh-mods-manager.tar" -C "$ROOT/target/stage" openkh-mods-manager
cp "$HERE/openkh-mods-manager.desktop" "$HERE/openkh-mods-manager.png" "$TOP/SOURCES/"
rpmbuild -bb --quiet --define "_topdir $TOP" --define "pkg_version $VERSION" --define "pkg_release $RELEASE" \
    "$HERE/openkh-mods-manager.spec"

ls -l "$TOP"/RPMS/x86_64/*.rpm
