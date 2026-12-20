using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Versioning;

namespace CrafterBox
{
    [SupportedOSPlatform("windows")]
    public sealed class ExecutablePathResolver
    {
        private readonly HashSet<string> _executableNames;

        private FrozenDictionary<string, FileInfo> _resolvedExecutables => field ??= ResolveExecutables();

        public ExecutablePathResolver(IEnumerable<string> executablesToFind)
        {
            _executableNames = executablesToFind.ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        public FileInfo GetPath(string executable) => _resolvedExecutables[executable];

        public bool TryGetPath(string executable, [NotNullWhen(true)] out FileInfo? fileInfo) =>
            _resolvedExecutables.TryGetValue(executable, out fileInfo);

        private FrozenDictionary<string, FileInfo> ResolveExecutables()
        {
            var paths = Environment.GetEnvironmentVariable("PATH")
                ?.Split(';').Where(x => !string.IsNullOrWhiteSpace(x) && !x.StartsWith(@"C:\WINDOWS", StringComparison.OrdinalIgnoreCase) && Directory.Exists(x))
                ?? [];

            var foundExecutables = paths
                .SelectMany(path => _executableNames.Select(exe => (Name: exe, FullPath: Path.Combine(path, exe))))
                .Where(file => File.Exists(file.FullPath))
                .GroupBy(file => file.Name, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .ToDictionary(file => file.Name, file => new FileInfo(file.FullPath), StringComparer.OrdinalIgnoreCase);

            return foundExecutables.ToFrozenDictionary();
        }
    }
}