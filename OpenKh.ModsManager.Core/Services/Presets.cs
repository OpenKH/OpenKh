using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OpenKh.Tools.ModsManager.Services
{
    /// <summary>Named lists of enabled mods, one text file each in the presets folder.</summary>
    public static class Presets
    {
        private static string FileOf(string name) => Path.Combine(ConfigurationService.PresetPath, name + ".txt");

        public static IEnumerable<string> List() =>
            Directory.Exists(ConfigurationService.PresetPath)
                ? Directory.GetFiles(ConfigurationService.PresetPath).Select(Path.GetFileNameWithoutExtension)
                : Enumerable.Empty<string>();

        /// <summary>Saves the mods under the name (invalid file name characters become '+'); returns the name used.</summary>
        public static string Save(string name, IEnumerable<string> mods)
        {
            var fileName = string.Join("+", name.Split(Path.GetInvalidFileNameChars()));
            Directory.CreateDirectory(ConfigurationService.PresetPath);
            File.WriteAllLines(FileOf(fileName), mods);
            return fileName;
        }

        /// <summary>The preset's mods, or null when it does not exist.</summary>
        public static string[] Load(string name) => File.Exists(FileOf(name)) ? File.ReadAllLines(FileOf(name)) : null;

        public static void Remove(string name) => File.Delete(FileOf(name));
    }
}
