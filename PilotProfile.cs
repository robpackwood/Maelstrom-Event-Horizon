using Godot;
using MaelstromEventHorizon.Application.Services.Contracts;
using MaelstromEventHorizon.Infrastructure.Persistence;

namespace EventHorizon;

// Reuse the desktop JSON formats with a separate Godot user directory on each OS.
// Tests exercise the same serializers in an isolated temporary profile.
internal sealed class PilotProfile : IAppDataPathProvider, IDisposable
{
    private readonly bool temporary;

    internal PilotProfile(bool temporary)
    {
        this.temporary = temporary;
        DirectoryPath = temporary
            ? Directory.CreateTempSubdirectory("EventHorizon-check-").FullName
            : ProjectSettings.GlobalizePath("user://");
        Controls = new(this);
        Scores = new(this);
        Settings = new(this);
    }

    internal JsonControlBindingStore Controls { get; }
    internal JsonHighScoreRepository Scores { get; }
    internal JsonDisplaySettingsStore Settings { get; }
    public string DirectoryPath { get; }
    public string ReadPath(string filename) => Path.Combine(DirectoryPath, filename);
    public string WritePath(string filename) => Path.Combine(DirectoryPath, filename);

    public void Dispose()
    {
        if (!temporary) return;
        foreach (string file in new[] { "controls.json", "display.json", "highscores.json" })
            File.Delete(WritePath(file));
        Directory.Delete(DirectoryPath);
    }
}
