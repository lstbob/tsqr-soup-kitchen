using System.Text.RegularExpressions;

namespace TSQR.SoupKitchen.IntegrationTests.Support;

internal static partial class InfraScripts
{
    private const string OverrideVariable = "TSQR_DEPLOY_INFRA_DIR";
    private const string SolutionFile = "TSQR.SoupKitchen.sln";

    public static IReadOnlyList<string> Resolve()
    {
        var folder = ResolveFolder();
        var scripts = Directory.GetFiles(folder)
            .Where(path => ScriptName().IsMatch(Path.GetFileName(path)))
            .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal)
            .ToList();

        if (scripts.Count == 0)
            throw new InvalidOperationException($"No soup-kitchen SQL script found in '{folder}'.");

        return scripts;
    }

    private static string ResolveFolder()
    {
        var overridden = Environment.GetEnvironmentVariable(OverrideVariable);
        if (!string.IsNullOrWhiteSpace(overridden) && Directory.Exists(overridden))
            return overridden;

        var root = FindRepositoryRoot();
        if (root is not null)
        {
            var sibling = Path.GetFullPath(Path.Combine(root, "..", "tsqr-deploy", "infra"));
            if (Directory.Exists(sibling))
                return sibling;
        }

        throw new InvalidOperationException(
            $"The infra scripts were not found. Set {OverrideVariable} to the tsqr-deploy/infra folder, " +
            "or check out tsqr-deploy as a sibling of this repository.");
    }

    private static string? FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, SolutionFile)))
                return directory.FullName;
            directory = directory.Parent;
        }

        return null;
    }

    [GeneratedRegex(@"^\d\d-soup-kitchen(-.*)?\.sql$")]
    private static partial Regex ScriptName();
}
