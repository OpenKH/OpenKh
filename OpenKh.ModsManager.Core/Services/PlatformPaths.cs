using System;
using System.IO;

namespace OpenKh.Tools.ModsManager.Services
{
    /// <summary>
    /// The two path conversions a Linux front end needs: Panacea runs inside the game under Proton, where
    /// Wine maps the Linux root to drive Z:, and an install made by the Windows app stores Z: paths.
    /// On Windows both conversions return the path unchanged.
    /// </summary>
    public static class PlatformPaths
    {
        /// <summary>The path as Panacea sees it inside the game (Z:\... on Linux).</summary>
        public static string ToPanaceaPath(string nativePath)
        {
            if (OperatingSystem.IsWindows())
                return nativePath;
            return "Z:" + Path.GetFullPath(nativePath).Replace('/', '\\');
        }

        /// <summary>
        /// Converts a Z:\... or Z:/... path to a native one. Native and empty paths are returned unchanged.
        /// Returns false for another drive letter, which has no fixed place on Linux.
        /// </summary>
        public static bool TryFromWindowsPath(string path, out string nativePath)
        {
            nativePath = path;
            if (string.IsNullOrEmpty(path) || OperatingSystem.IsWindows())
                return true;
            if (path.Length >= 2 && char.IsLetter(path[0]) && path[1] == ':')
            {
                if (char.ToUpperInvariant(path[0]) != 'Z')
                {
                    nativePath = null;
                    return false;
                }
                var rest = path.Substring(2).Replace('\\', '/');
                nativePath = rest.StartsWith('/') ? rest : "/" + rest;
            }
            return true;
        }
    }
}
