using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;

internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            string directory = PrepareGame();
            ProcessStartInfo start = new(Path.Combine(directory, "EventHorizon.exe"))
            {
                WorkingDirectory = directory,
                UseShellExecute = false
            };

            foreach (string argument in args)
            {
                start.ArgumentList.Add(argument);
            }

            using Process game = Process.Start(start) ?? throw new IOException("The game could not start.");
            game.WaitForExit();
            return game.ExitCode;
        }
        catch (Exception error)
        {
            MessageBoxW(0, error.Message, "Maelstrom - Event Horizon", 0x10);
            return 1;
        }
    }

    private static string PrepareGame()
    {
        // This module ID changes with the embedded export. Publish a complete directory
        // atomically so simultaneous launches never see a partially extracted game.
        string cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MaelstromEventHorizonGodot", "Builds");
        string directory = Path.Combine(cache, typeof(Program).Module.ModuleVersionId.ToString("N"));

        if (Directory.Exists(directory))
        {
            return directory;
        }

        using Stream archive = typeof(Program).Assembly.GetManifestResourceStream("Game.zip")
                               ?? throw new InvalidDataException("Missing embedded game.");
        string temporary = Path.Combine(cache, Path.GetRandomFileName());
        Directory.CreateDirectory(temporary);

        try
        {
            ZipFile.ExtractToDirectory(archive, temporary);

            try
            {
                Directory.Move(temporary, directory);
            }
            catch (IOException) when (Directory.Exists(directory))
            {
                // Another launch finished extracting this build first.
            }
        }
        finally
        {
            if (Directory.Exists(temporary))
            {
                Directory.Delete(temporary, recursive: true);
            }
        }

        return directory;
    }

    [DllImport("user32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern int MessageBoxW(nint owner, string message, string title, uint type);
}
