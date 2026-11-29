# Binary package of the OpenKH Mods Manager for Linux (Avalonia app + openkh-mods), built by
# packaging/linux/build-rpm.sh from a published folder. .NET assemblies and Panacea's Windows DLLs are
# shipped as they are: no debuginfo, no stripping.
%global debug_package %{nil}
%global __os_install_post %{nil}
%global __requires_exclude_from ^%{_libdir}/%{name}/.*$
%global __provides_exclude_from ^%{_libdir}/%{name}/.*$

Name:           openkh-mods-manager
Version:        %{pkg_version}
Release:        %{pkg_release}%{?dist}
Summary:        OpenKH Mods Manager for the Kingdom Hearts PC games
License:        Apache-2.0
URL:            https://github.com/OpenKH/OpenKh
Source0:        %{name}.tar
Source1:        %{name}.desktop
Source2:        %{name}.png
BuildArch:      x86_64

Requires:       (dotnet-runtime-10.0 or dotnet-runtime-9.0 or dotnet-runtime-8.0)
Requires:       xdg-utils
Requires:       fontconfig
Requires:       libX11
Requires:       libICE
Requires:       libSM

%description
Native Linux Mods Manager for the Kingdom Hearts PC (Steam) games: install, update, enable and order mods,
build them for Panacea and start the game through Steam. Includes openkh-mods, the same Mods Manager on the
command line, and OpenKH Panacea for the game folder.

%prep
%setup -q -n %{name}

%install
mkdir -p %{buildroot}%{_libdir}/%{name} %{buildroot}%{_bindir}
cp -a . %{buildroot}%{_libdir}/%{name}/
ln -s %{_libdir}/%{name}/openkh-mods-manager %{buildroot}%{_bindir}/openkh-mods-manager
ln -s %{_libdir}/%{name}/openkh-mods %{buildroot}%{_bindir}/openkh-mods
install -Dm644 %{SOURCE1} %{buildroot}%{_datadir}/applications/%{name}.desktop
install -Dm644 %{SOURCE2} %{buildroot}%{_datadir}/icons/hicolor/256x256/apps/%{name}.png

%files
%license LICENSE NOTICE THIRD-PARTY.md licenses/COPYING_BASS_VGMSTREAM licenses/COPYING_VGMSTREAM
%{_libdir}/%{name}/
%{_bindir}/openkh-mods-manager
%{_bindir}/openkh-mods
%{_datadir}/applications/%{name}.desktop
%{_datadir}/icons/hicolor/256x256/apps/%{name}.png
