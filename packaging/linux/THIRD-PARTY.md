# Third-party files in this package

OpenKH Panacea and the libraries it loads are Windows DLLs that run inside the game (under Proton on Linux). They
are taken unchanged from OpenKH's own release (`packaging/linux/panacea-release.txt`, checked against
`panacea-release.sha256`), the same files the Windows Mods Manager installs:

- `OpenKH.Panacea.dll`: OpenKH (this project), Apache-2.0 (`LICENSE`, `NOTICE`).
- `bass.dll`: BASS audio library by Un4seen Developments; redistributed as in OpenKH's release, under BASS's own terms
  (https://www.un4seen.com).
- `bass_vgmstream.dll`: licence text in `licenses/COPYING_BASS_VGMSTREAM`.
- `avcodec-vgmstream-59.dll`, `avformat-vgmstream-59.dll`, `avutil-vgmstream-57.dll`, `swresample-vgmstream-4.dll`
  (FFmpeg builds for vgmstream), `libatrac9.dll`, `libcelt-0061.dll`, `libcelt-0110.dll`, `libg719_decode.dll`,
  `libmpg123-0.dll`, `libspeex-1.dll`, `libvorbis.dll`: the libraries vgmstream uses (vgmstream's licence text in
  `licenses/COPYING_VGMSTREAM`); each is under its own project's licence (FFmpeg, LibAtrac9, CELT, G.719, mpg123,
  Speex, Vorbis).

The .NET libraries (Avalonia, SkiaSharp, LibGit2Sharp, YamlDotNet, Octokit and others) come from NuGet under their
own licences, listed in each package.
