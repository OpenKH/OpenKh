using LibGit2Sharp;
using System.Linq;

namespace OpenKh.Tools.ModsManager.Services
{
    public record ModLinks(string Author, string Name, string SourceUrl, string ReportBugUrl, string AuthorUrl);

    /// <summary>Who made a mod and where its repository is, from its Git remote ("author/name" mods) or its metadata.</summary>
    public static class ModSource
    {
        public static ModLinks Links(string source, string modPath, string metadataAuthor)
        {
            var nameIndex = source.IndexOf('/');
            if (nameIndex > 0 && Repository.IsValid(modPath))
            {
                using var repository = new Repository(modPath);
                var remote = repository.Network.Remotes.ElementAt(0).Url.TrimEnd('/');
                return new ModLinks(source[..nameIndex], source[(nameIndex + 1)..], remote, remote + "/issues",
                    remote.Substring(0, remote.LastIndexOf('/') + 1));
            }
            return new ModLinks(metadataAuthor, source, null, null, null);
        }
    }
}
