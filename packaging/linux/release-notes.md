Native Linux OpenKH Mods Manager (Avalonia) and `openkh-mods` (the same Mods Manager on the command line), for the
Kingdom Hearts PC games on Steam. No Wine needed for the Mods Manager; the games still run in Proton.

**Install**
- Fedora: `sudo dnf install ./openkh-mods-manager-*.rpm`
- Debian / Ubuntu: `sudo apt install ./openkh-mods-manager_*_amd64.deb`

Needs the .NET runtime 8, 9 or 10 (installed with the package from your distribution's repositories). Open
"OpenKH Mods Manager" from the application menu.

**First run**
- New users: the set-up wizard finds the games in Steam, installs Panacea and Lua Backend and extracts the game data.
- Coming from the Windows Mods Manager under Wine: `openkh-mods import --from <your OpenKH folder>` once, before
  opening the app; it reuses your mods and settings without copying them.
- Steam launch option: under Proton the game loads Panacea only with
  `WINEDLLOVERRIDES="version=n,b" %command%` in the game's Properties → General → Launch Options. The wizard and
  "Run" tell you when it is missing.

Data folder: `~/.local/share/openkh`. Panacea in the package: from OpenKH release `release2-1810`.
