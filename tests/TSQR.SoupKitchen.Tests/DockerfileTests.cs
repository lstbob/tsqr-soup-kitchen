namespace TSQR.SoupKitchen.Tests;

public sealed class DockerfileTests
{
    private static readonly string[] AppUserValues = ["$APP_UID", "1654"];
    private static readonly string[] RootUserValues = ["root", "0"];

    [Fact]
    public void TheRuntimeStageSetsTheBuiltInAppUserBeforeTheEntrypoint()
    {
        var runtime = Stage("runtime");
        var user = FindSingle(runtime, "USER");
        var entrypoint = FindSingle(runtime, "ENTRYPOINT");

        Assert.True(AppUserValues.Contains(user.Arguments),
            $"The runtime stage sets USER \"{user.Arguments}\" at line {user.Line}, expected \"$APP_UID\" or \"1654\".");
        Assert.True(user.Line < entrypoint.Line,
            $"USER at line {user.Line} must come before ENTRYPOINT at line {entrypoint.Line}.");
    }

    [Fact]
    public void TheRuntimeStageDoesNotUseRoot()
    {
        var user = FindSingle(Stage("runtime"), "USER");
        var uid = user.Arguments.Split(':')[0];

        Assert.False(string.IsNullOrWhiteSpace(uid), $"The USER instruction at line {user.Line} names no user.");
        Assert.False(RootUserValues.Contains(uid, StringComparer.OrdinalIgnoreCase),
            $"The runtime stage runs as \"{uid}\" at line {user.Line}, expected a non-root user.");
    }

    [Fact]
    public void TheUserInstructionComesAfterTheLastRunAndCopyAndBeforeTheEntrypoint()
    {
        var runtime = Stage("runtime");
        var user = FindSingle(runtime, "USER");
        var entrypoint = FindSingle(runtime, "ENTRYPOINT");
        var lastChangeLine = runtime
            .Where(instruction => instruction.Keyword is "RUN" or "COPY")
            .Select(instruction => instruction.Line)
            .DefaultIfEmpty(0)
            .Max();

        Assert.True(lastChangeLine < user.Line,
            $"USER at line {user.Line} must come after the last RUN or COPY at line {lastChangeLine}.");
        Assert.True(user.Line < entrypoint.Line,
            $"USER at line {user.Line} must come before ENTRYPOINT at line {entrypoint.Line}.");
    }

    [Fact]
    public void TheBuildStageStaysUnchanged()
    {
        var users = Stage("build").Where(instruction => instruction.Keyword == "USER").ToList();

        Assert.Empty(users);
    }

    private sealed record Instruction(int Line, string Keyword, string Arguments);

    private static List<Instruction> Stage(string name)
    {
        var instructions = ParseInstructions(ReadDockerfileLines());
        var start = instructions.FindIndex(instruction =>
            instruction.Keyword == "FROM" && string.Equals(StageName(instruction.Arguments), name, StringComparison.OrdinalIgnoreCase));
        Assert.True(start >= 0, $"The Dockerfile has no \"{name}\" stage.");

        var end = instructions.FindIndex(start + 1, instruction => instruction.Keyword == "FROM");
        if (end < 0)
        {
            end = instructions.Count;
        }

        return instructions.GetRange(start, end - start);
    }

    private static string? StageName(string fromArguments)
    {
        var parts = fromArguments.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 3 && parts[1].Equals("AS", StringComparison.OrdinalIgnoreCase) ? parts[2] : null;
    }

    private static Instruction FindSingle(IEnumerable<Instruction> stage, string keyword)
    {
        var matches = stage.Where(instruction => instruction.Keyword == keyword).ToList();
        Assert.True(matches.Count == 1, $"The stage has {matches.Count} {keyword} instructions, expected 1.");
        return matches[0];
    }

    private static List<Instruction> ParseInstructions(string[] lines)
    {
        var instructions = new List<Instruction>();
        for (var index = 0; index < lines.Length; index++)
        {
            var text = lines[index].Trim();
            if (text.Length == 0 || text.StartsWith('#'))
            {
                continue;
            }

            var startLine = index + 1;
            while (text.EndsWith('\\') && index + 1 < lines.Length)
            {
                text = text[..^1].TrimEnd() + " " + lines[++index].Trim();
            }

            var space = text.IndexOf(' ');
            var keyword = space < 0 ? text : text[..space];
            var arguments = space < 0 ? string.Empty : text[(space + 1)..].Trim();
            instructions.Add(new Instruction(startLine, keyword.ToUpperInvariant(), arguments));
        }

        return instructions;
    }

    private static string[] ReadDockerfileLines()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Dockerfile")))
        {
            directory = directory.Parent;
        }

        Assert.True(directory is not null, "The Dockerfile was not found in any folder above the test output folder.");
        return File.ReadAllLines(Path.Combine(directory!.FullName, "Dockerfile"));
    }
}
