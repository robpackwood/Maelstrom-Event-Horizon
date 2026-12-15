using System.Windows;
using System.Windows.Media;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Domain.Scores;

namespace MaelstromEventHorizon.Presentation.Rendering;

internal sealed partial class OverlayRenderer
{
    private readonly record struct MenuState(
        int Selection, double MusicVolume, double EffectsVolume, int PreviewWave, int VisualQuality, bool FullScreen,
        bool BonusStages, bool BossFights, int HighlightedScore);

    private DrawingGroup? titleMenu;
    private MenuState menuState;
    private HighScoreEntry[] menuScores = [];

    private void DrawTitleMenu(GameView view, DrawingContext dc)
    {
        GameEngine game = view.Game;
        MenuState state = new(
            game.TitleMenuSelection, game.MusicVolume, game.EffectsVolume, game.WaveMusicPreviewWave,
            game.VisualQuality, game.FullScreenEnabled, game.BonusStagesEnabled, game.BossFightsEnabled,
            game.HighlightedHighScoreIndex);

        // The score list is edited in place. Snapshot the immutable entries alongside the menu settings.
        if (titleMenu is null || state != menuState || !game.HighScores.SequenceEqual(menuScores))
        {
            DrawingGroup menu = new();
            using (DrawingContext content = menu.Open())
            {
                DrawTitleMenuContent(view, content);
            }

            menu.Freeze();
            menuState = state;
            menuScores = game.HighScores.ToArray();
            titleMenu = menu;
        }

        dc.DrawDrawing(titleMenu);
    }

    private static void DrawTitleMenuContent(GameView view, DrawingContext dc)
    {
        // Keep the center of the painting unoccluded and give each column a quiet edge.
        LinearGradientBrush shade = new();
        shade.EndPoint = new Point(1, 0);
        foreach ((double x, byte alpha) in new (double, byte)[]
        {
            (0, 245), (.2, 227), (.29, 201), (.43, 0), (.65, 0), (.744, 216), (1, 238)
        })
        {
            shade.GradientStops.Add(new GradientStop(Color.FromArgb(alpha, 2, 9, 21), x));
        }

        dc.DrawRectangle(shade, null, new Rect(0, 0, GameEngine.Width, GameEngine.Height));
        TitleInsignia.Draw(view, dc);
        string[] menuItems =
        [
            "PLAY", "CONTROLS", "MUSIC", "SOUND FX", "WAVE TRACK", "GRAPHICS", "FULL SCREEN",
            "BONUS STAGES", "BOSS FIGHTS", "CLEAR HIGH SCORES", "QUIT"
        ];

        for (int i = 0; i < menuItems.Length; i++)
        {
            double y = i switch { 0 => 167, 1 => 207, <= 8 => 247 + (i - 2) * 34, _ => 494 + (i - 9) * 35 };
            bool selected = view.Game.TitleMenuSelection == i;
            if (selected)
            {
                DrawSelection(view, dc, y);
            }

            Brush label = selected ? Brushes.White : view.Brush(Color.FromRgb(196, 215, 231));
            view.DrawText(dc, menuItems[i], 80, y + 6, i == 0 ? 22 : 16.5, label,
                selected || i == 0 ? FontWeights.Bold : FontWeights.SemiBold);

            switch (i)
            {
                case 2 or 3:
                    DrawVolume(view, dc, y, i == 2 ? view.Game.MusicVolume : view.Game.EffectsVolume, selected);
                    break;
                case 4:
                    DrawOption(view, dc, y, $"WAVE {view.Game.WaveMusicPreviewWave:00}", selected);
                    break;
                case 5:
                    DrawOption(view, dc, y, view.Game.VisualQuality switch
                    {
                        0 => "LOW",
                        1 => "MEDIUM",
                        _ => "HIGH"
                    }, selected);
                    break;
                case 6 or 7 or 8:
                    bool enabled = i switch
                    {
                        6 => view.Game.FullScreenEnabled,
                        7 => view.Game.BonusStagesEnabled,
                        _ => view.Game.BossFightsEnabled
                    };
                    DrawSwitch(view, dc, y, enabled, selected);
                    break;
                default:
                    if (selected)
                    {
                        Brush key = view.Brush(Color.FromRgb(149, 234, 255));
                        view.DrawText(dc, "ENTER", 300, y + 4, 11, key, FontWeights.Bold);
                        dc.PushTransform(new TranslateTransform(351, y - 5));
                        dc.DrawGeometry(null, new Pen(key, 1.5), Geometry.Parse("M11,0 V5 H0 M4,1 L0,5 L4,9"));
                        dc.Pop();
                    }
                    break;
            }
        }

        Pen divider = view.Pen(Color.FromArgb(85, 103, 181, 209), 1);
        dc.DrawLine(divider, new Point(48, 227), new Point(384, 227));
        dc.DrawLine(divider, new Point(48, 472), new Point(384, 472));
        DrawTitleHighScores(view, dc);
    }

    private static void DrawSelection(GameView view, DrawingContext dc, double y)
    {
        Brush accent = view.Brush(Color.FromRgb(101, 233, 255));
        double h = view.Game.TitleMenuSelection == 0 ? 20 : 16;
        LinearGradientBrush bar = new(Color.FromArgb(210, 13, 104, 146), Color.FromArgb(105, 9, 53, 84), 0);
        dc.DrawGeometry(bar, view.Pen(Color.FromArgb(159, 82, 206, 248), 1),
            view.Polygon((44, y - h), (387, y - h), (387, y + h - 9), (378, y + h), (44, y + h)));
        dc.DrawRectangle(accent, null, new Rect(43, y - h, 3, h * 2));
        dc.DrawGeometry(accent, null, view.Polygon((57, y - 7), (68, y), (57, y + 7), (60, y)));
    }

    private static void DrawVolume(GameView view, DrawingContext dc, double y, double volume, bool selected)
    {
        Brush on = view.Brush(selected ? Color.FromRgb(255, 211, 115) : Color.FromRgb(109, 217, 252));
        Brush off = view.Brush(Color.FromRgb(38, 61, 81));
        for (int i = 0; i < 20; i++)
        {
            Rect tick = new(230 + i * 5, y - 4, 3.5, 9);
            dc.DrawRectangle(off, null, tick);
            double fraction = Math.Clamp(volume * 20 - i, 0, 1);
            if (fraction > 0)
            {
                dc.DrawRectangle(on, null, new Rect(tick.X, tick.Y, tick.Width * fraction, tick.Height));
            }
        }

        view.DrawCenteredText(dc, $"{volume * 100:0}%", 356, y + 5, 13, on, FontWeights.SemiBold);
    }

    private static void DrawOption(GameView view, DrawingContext dc, double y, string value, bool selected)
    {
        Brush color = view.Brush(selected ? Color.FromRgb(255, 211, 115) : Color.FromRgb(147, 213, 237));
        Pen line = new(color, 1.5);
        view.DrawCenteredText(dc, value, 302, y + 5, 14, color, FontWeights.Bold);
        foreach (int sign in new[] { -1, 1 })
        {
            double x = 302 + 69 * sign;
            dc.DrawLine(line, new Point(x - 5 * sign, y - 5), new Point(x, y));
            dc.DrawLine(line, new Point(x, y), new Point(x - 5 * sign, y + 5));
        }
    }

    private static void DrawSwitch(GameView view, DrawingContext dc, double y, bool enabled, bool selected)
    {
        Brush color = view.Brush(selected ? Color.FromRgb(255, 211, 115) :
            enabled ? Color.FromRgb(108, 225, 255) : Color.FromRgb(136, 158, 179));
        view.DrawCenteredText(dc, enabled ? "ON" : "OFF", 248, y + 5, 13, color, FontWeights.Bold);
        dc.DrawRectangle(view.Brush(Color.FromRgb(10, 24, 39)), new Pen(color, 1), new Rect(337, y - 6, 33, 13));
        dc.DrawRectangle(color, null, new Rect(enabled ? 354 : 339, y - 4, 14, 9));
    }

    private static void DrawTitleHighScores(GameView view, DrawingContext dc)
    {
        Brush gold = view.Brush(Color.FromRgb(255, 211, 128));
        Brush dim = view.Brush(Color.FromRgb(134, 173, 200));
        Pen rule = view.Pen(Color.FromArgb(70, 110, 174, 213), 1);
        TitleInsignia.DrawTrophy(view, dc, 966, 64);
        view.DrawText(dc, "TOP 10 PILOTS", 990, 71, 20, Brushes.White, FontWeights.Bold);
        dc.DrawLine(rule, new Point(1147, 64), new Point(1236, 64));
        view.DrawText(dc, "#", 962, 112, 12, dim, FontWeights.Bold);
        view.DrawText(dc, "PILOT", 1001, 112, 12, dim, FontWeights.Bold);
        view.DrawText(dc, "SCORE", 1194, 112, 12, dim, FontWeights.Bold);
        dc.DrawLine(rule, new Point(949, 127), new Point(1236, 127));

        for (int i = 0; i < 10; i++)
        {
            double baseline = 155 + i * 41;
            bool highlighted = i == view.Game.HighlightedHighScoreIndex;
            if (highlighted)
            {
                dc.DrawRectangle(view.Brush(Color.FromArgb(61, 255, 191, 68)), null, new Rect(946, baseline - 21, 296, 31));
            }

            Brush rank = i switch
            {
                0 => gold,
                1 => view.Brush(Color.FromRgb(196, 223, 240)),
                2 => view.Brush(Color.FromRgb(239, 153, 96)),
                _ => dim
            };
            view.DrawText(dc, $"{i + 1:00}", 956, baseline, 15, rank, FontWeights.Bold);
            if (i < view.Game.HighScores.Count)
            {
                HighScoreEntry entry = view.Game.HighScores[i];
                Brush ink = highlighted || i == 0 ? gold : Brushes.AliceBlue;
                FormattedText score = view.Format(view.Money(entry.Score), 15, ink, FontWeights.Bold);
                double right = 1231 - score.Width;
                view.DrawText(dc, view.Money(entry.Score), right, baseline, 15, ink, FontWeights.Bold);
                double width = view.Format(entry.Name, 15, ink, FontWeights.SemiBold).Width;
                double size = Math.Min(15, 15 * (right - 1013) / Math.Max(1, width));
                view.DrawText(dc, entry.Name, 1001, baseline, size, ink, FontWeights.SemiBold);
            }
            else
            {
                view.DrawText(dc, "—", 1001, baseline, 15, dim, FontWeights.Normal);
            }

            dc.DrawLine(rule, new Point(950, baseline + 13), new Point(1236, baseline + 13));
        }
    }
}
