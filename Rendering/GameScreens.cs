using Godot;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Domain.Enums;

namespace EventHorizon;

internal sealed partial class GameScreens(Node2D canvas, GameAssets assets)
{
    private static readonly Color Ice = new("78e5ff");
    private static readonly Color White = new("f1f9ff");
    private static readonly Color Dim = new("a5bdd1");
    private static readonly Color Gold = new("ffd07a");
    private static readonly Color Warning = new("ff8a78");
    private static readonly Color Mint = new("7df2aa");
    private static readonly Color Rule = new("5894b577");
    private static readonly Color Dark = new("030b17");
    private static readonly Rect2 Screen = new(0, 0, 1280, 720);
    private readonly Font normal = ThemeDB.FallbackFont;
    private readonly Font bold = new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = .65f };
    private readonly Texture2D logo = GD.Load<Texture2D>("res://Rendering/Wordmark.svg");

    private void Text(string text, float x, float y, int size, Color color, bool heavy = false,
        HorizontalAlignment align = HorizontalAlignment.Left, float width = -1)
    {
        Font font = heavy ? bold : normal;
        canvas.DrawStringOutline(font, new(x, y), text, align, width, size, 3, new Color(Dark, color.A * .75f));
        canvas.DrawString(font, new(x, y), text, align, width, size, color);
    }

    private void Center(string text, float y, int size, Color color) =>
        Text(text, 0, y, size, color, true, HorizontalAlignment.Center, 1280);

    private void Right(string text, float x, float y, int size, Color color, float width) =>
        Text(text, x - width, y, size, color, true, HorizontalAlignment.Right, width);

    private void Line(float x, float y, float endX, Color color) =>
        canvas.DrawLine(new(x, y), new(endX, y), color, 1);

    private void Shade(Rect2 rect, Color start, Color end, bool vertical = false)
    {
        Vector2 p = rect.Position, q = rect.End;
        canvas.DrawPolygon([p, new(q.X, p.Y), q, new(p.X, q.Y)],
            [start, vertical ? start : end, end, vertical ? end : start]);
    }

    // Entries 0..7 are quadrants of the two 2x2 atlases, 8..11 are full-size paintings.
    private static readonly int[] WaveSequence = [8, 9, 10, 3, 4, 5, 11, 1, 2, 6, 0, 7];
    private static readonly string[] Backgrounds =
    [
        "space-atlas-a.png", "space-atlas-b.png", "Space/terminus.png", "Space/ember.png",
        "Space/verdant.png", "Space/veil.png"
    ];
    private static readonly Color[] WaveGrades =
    [
        new("081a32"), new("2d070d"), new("04261b"), new("18082b"), new("301a03"), new("051f2a"),
        new("250722"), new("231308"), new("07132c"), new("240514"), new("021a22"), new("160729")
    ];

    internal Vector2 DrawBackground(GameEngine game)
    {
        float time = (float)game.TotalTime;
        if (game.Mode is GameMode.Title or GameMode.Controls or GameMode.ClearHighScoresConfirm)
        {
            float drift = 8 * MathF.Sin(time * .16f);
            canvas.DrawTextureRect(assets.Texture("Space/event-horizon.png"), new(drift - 20, -30, 1320, 750), false);
            if (game.Mode == GameMode.Title)
            {
                canvas.DrawRect(new(0, 0, 250, 720), new Color(Dark, .94f));
                Shade(new(250, 0, 280, 720), new Color(Dark, .94f), new Color(Dark, 0));
                Shade(new(792, 0, 178, 720), new Color(Dark, 0), new Color(Dark, .91f));
                canvas.DrawRect(new(970, 0, 310, 720), new Color(Dark, .91f));
                Shade(new(0, 496, 1280, 82), new Color(Dark, 0), new Color(Dark, .66f), true);
            }
            return Vector2.Zero;
        }

        int wave = Math.Max(0, game.Wave - 1);
        int index = WaveSequence[wave % WaveSequence.Length];
        Texture2D sky = assets.Texture(Backgrounds[index < 8 ? index / 4 : index - 6]);
        Vector2 size = sky.GetSize();
        Rect2 region = new(Vector2.Zero, size);
        if (index < 8)
        {
            Vector2 half = (size / 2).Floor();
            Vector2 origin = new((index % 2) * half.X, (index / 2 % 2) * half.Y);
            region = new(origin, new(origin.X == 0 ? half.X : size.X - half.X,
                origin.Y == 0 ? half.Y : size.Y - half.Y));
        }

        int cycle = wave / WaveSequence.Length;
        Vector2 mirror = new(cycle % 2 == 1 ? -1 : 1, cycle % 4 >= 2 ? -1 : 1);
        // Uniform overscan keeps the edges covered even during a vertical pan.
        Vector2 pan = Vector2.FromAngle(wave % 8 * Mathf.Pi / 4) * (36 * MathF.Sin(time * .098f + wave * 2.4f));
        Vector2 overscan = Screen.Size * 1.105f;
        canvas.DrawSetTransform(new(640, 360), 0, mirror);
        canvas.DrawTextureRectRegion(sky, new Rect2(pan - overscan / 2, overscan), region);
        canvas.DrawSetTransform(Vector2.Zero);
        canvas.DrawRect(Screen, new Color(WaveGrades[index], .14f));
        canvas.DrawRect(Screen, new Color("00020845"));
        if (game.Mode == GameMode.WaveOutro)
        {
            float exit = Math.Clamp((float)(game.TransitionElapsed - GameEngine.WaveExitDelay) / 2.1f, 0, 1);
            canvas.DrawRect(Screen, new Color(Dark, .58f * exit * exit));
        }

        return pan;
    }

    internal void DrawInterface(GameEngine game, bool muted)
    {
        switch (game.Mode)
        {
            case GameMode.Title:
                DrawTitle(game, muted);
                return;
            case GameMode.Controls:
                DrawControls(game);
                return;
            case GameMode.ClearHighScoresConfirm:
                Prompt("CLEAR HIGH SCORES?", "This permanently clears your pilot records.",
                    "ENTER    CLEAR", "ESC    CANCEL", Warning);
                return;
            case GameMode.Paused:
                DrawHud(game);
                DrawPause(game);
                break;
            case GameMode.QuitConfirm:
                Prompt("RETURN TO TITLE?", "Leaving ends your current run.", "ENTER    CONTINUE", "ESC    EXIT", Mint);
                break;
            case GameMode.WaveSummary:
            case GameMode.WaveSummaryExit:
                DrawSummary(game);
                break;
            case GameMode.NameEntry:
            case GameMode.GameOver:
                DrawGameOver(game);
                break;
            default:
                DrawHud(game);
                break;
        }

        if (muted) Text("MUTED", 1188, 655, 12, Dim, true);
        if (game.TransitionAlpha > 0 && game.Mode != GameMode.QuitConfirm)
            canvas.DrawRect(Screen, new Color(Dark, (float)game.TransitionAlpha));
    }
}
