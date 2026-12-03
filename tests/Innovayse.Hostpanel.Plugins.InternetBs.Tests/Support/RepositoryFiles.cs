using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.InternetBs.Tests.Support;

/// <summary>
/// The one helper that finds the repository and reads what ships from it: the manifest as written and any file by its
/// path below the root. Every test that needs a file of the repository goes through here.
/// </summary>
internal static class RepositoryFiles
{
    /// <summary>The folder of the plugin project below the repository root.</summary>
    public const string ProjectFolder = "src/Innovayse.Hostpanel.Plugins.InternetBs";

    /// <summary>Finds the repository root: the nearest folder above the test output that holds a solution
    /// file.</summary>
    /// <returns>The repository root folder.</returns>
    /// <exception cref="InvalidOperationException">No solution file was found above the test output.</exception>
    public static string Root()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && folder.GetFiles("*.sln").Length == 0)
        {
            folder = folder.Parent;
        }

        return folder?.FullName
            ?? throw new InvalidOperationException("The repository root was not found above the test output.");
    }

    /// <summary>Builds the full path of a file of the repository.</summary>
    /// <param name="relativePath">The path below the root, with forward slashes.</param>
    /// <returns>The full path.</returns>
    public static string PathOf(string relativePath)
    {
        return Path.Combine(Root(), relativePath.Replace('/', Path.DirectorySeparatorChar));
    }

    /// <summary>Reads a text file of the repository.</summary>
    /// <param name="relativePath">The path below the root, with forward slashes.</param>
    /// <returns>The text.</returns>
    public static string ReadText(string relativePath)
    {
        return File.ReadAllText(PathOf(relativePath));
    }

    /// <summary>Reads the manifest as it is written in the repository.</summary>
    /// <returns>The parsed manifest; the caller disposes it.</returns>
    public static JsonDocument ReadManifest()
    {
        return JsonDocument.Parse(ReadText(ProjectFolder + "/plugin.json"));
    }
}
