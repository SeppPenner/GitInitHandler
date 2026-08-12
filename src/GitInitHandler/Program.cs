// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Program.cs" company = "Hämmer Electronics" >
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The main program.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace GitInitHandler;

/// <summary>
/// The main program.
/// </summary>
public static class Program
{
    /// <summary>
    /// The main method.
    /// </summary>
    /// <param name="args">The arguments.</param>
    public static void Main(string[] args)
    {
        try
        {
            if (args.Length == 0)
            {
                return;
            }

            var path = GetRepositoryFolder(args[0]);

            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            var process = new Process();

            var startInfo = new ProcessStartInfo
            {
                WorkingDirectory = path,
                WindowStyle = ProcessWindowStyle.Normal,
                FileName = "cmd.exe",
                RedirectStandardInput = true,
                UseShellExecute = false
            };

            process.StartInfo = startInfo;
            process.Start();

            using var writer = process.StandardInput;

            if (!writer.BaseStream.CanWrite)
            {
                return;
            }

            writer.WriteLine("git init");
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    /// <summary>
    /// Gets the folder the repository is initialized in.
    /// </summary>
    /// <param name="droppedPath">The file or folder path that was dropped onto the executable.</param>
    /// <returns>The folder to run the command in, or <c>null</c> if it can not be determined.</returns>
    private static string? GetRepositoryFolder(string droppedPath)
    {
        // A dropped folder is the target itself. Path.GetDirectoryName would return its parent and
        // the repository would end up one level too high.
        if (Directory.Exists(droppedPath))
        {
            return droppedPath;
        }

        return Path.GetDirectoryName(droppedPath);
    }

    /// <summary>
    /// Shows the given exception to the user.
    /// </summary>
    /// <param name="ex">The exception to show.</param>
    private static void ShowError(Exception ex)
    {
        // The application is a WinExe, a run from the Explorer has no console attached. Writing to
        // the console would go nowhere and Console.ReadKey would throw on top of the exception.
        var text = $"{ex.Message}{Environment.NewLine}{Environment.NewLine}{ex.StackTrace}";
        MessageBox.Show(text, "GitInitHandler", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
