using Godot;

namespace EventHorizon;

internal sealed class Credits(Node2D canvas)
{
    private static readonly Color Ice = new("78e5ff");
    private static readonly Color Pale = new("b7d3e3");
    private readonly Font font = ThemeDB.FallbackFont;
    private readonly string[] license = Engine.GetLicenseText().Replace("\r", "").Split('\n');
    private int page;

    internal void Page(Key key)
    {
        if (key is Key.Left or Key.Right or Key.Space or Key.Tab) page = 1 - page;
    }

    internal void Draw(string track)
    {
        canvas.DrawRect(new(0, 0, 1280, 720), new("020a17f2"));
        Text(page == 0 ? "MUSIC CREDITS" : "GODOT ENGINE", 76, 32, Ice);
        canvas.DrawLine(new(84, 105), new(1196, 105), new Color(Ice, .4f));
        if (page == 0)
        {
            Text("NOW PLAYING     " + track, 153, 19, new("ffd07a"));
            int y = 204;
            foreach (string line in GameAudio.AttributionLines)
            {
                bool link = line.StartsWith("https://", StringComparison.Ordinal);
                Text(line, y, link ? 15 : 17, link ? Ice : Pale);
                y += 32;
            }
        }
        else
        {
            int y = 143;
            foreach (string line in license)
            {
                Text(line, y, 16, Pale);
                y += 21;
            }
        }
        canvas.DrawLine(new(84, 650), new(1196, 650), new Color(Ice, .4f));
        Text($"←   →     PAGE  {page + 1} / 2                 ESC     RETURN TO TITLE", 689, 15, Ice);
    }

    private void Text(string text, int y, int size, Color color) =>
        canvas.DrawString(font, new(84, y), text, HorizontalAlignment.Center, 1112, size, color);
}
