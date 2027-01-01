using System.Diagnostics;

namespace Forebears.Generator.Tests;

/// <summary>Runs the browser's own code in Node, which must be installed to run the tests that use this.</summary>
internal static class BrowserScript
{
    /// <param name="fileNames">The compiled scripts to load first, such as "search-matching.js".</param>
    /// <param name="code">Ends with the expression whose value is returned.</param>
    public static string Run(IEnumerable<string> fileNames, string code)
    {
        var scripts = fileNames.Select(name => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Site", "assets", "scripts", name)));
        var start = new ProcessStartInfo("node", ["-p", string.Join("\n", scripts.Append(code))]) { RedirectStandardOutput = true, RedirectStandardError = true };
        using var node = Process.Start(start)!;
        var output = node.StandardOutput.ReadToEnd().TrimEnd('\n');
        var errors = node.StandardError.ReadToEnd();
        node.WaitForExit();
        Assert.True(node.ExitCode == 0, errors);
        return output;
    }
}
