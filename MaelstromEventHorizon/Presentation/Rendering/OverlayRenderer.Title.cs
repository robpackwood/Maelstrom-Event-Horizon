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
        view.DrawText(
            dc, "MAELSTROM", 82, 72, 58, new SolidColorBrush(Color.FromRgb(225, 247, 255)), FontWeights.Black);

        view.DrawText(
            dc, "EVENT HORIZON", 88, 111, 19, new SolidColorBrush(Color.FromRgb(82, 221, 255)),
            FontWeights.SemiBold);

        dc.DrawLine(
            new Pen(new SolidColorBrush(Color.FromArgb(150, 84, 219, 255)), 1), new Point(88, 132),
            new Point(551, 132));

        string[] menuItems =
        [
            "PLAY", "CONTROLS", "MUSIC", "SOUND FX", "WAVE TRACK", "GRAPHICS", "FULL SCREEN",
            "BONUS STAGES", "BOSS FIGHTS", "CLEAR HIGH SCORES", "QUIT"
        ];

        for (int i = 0; i < menuItems.Length; i++)
        {
            double baseline = 158 + i * 38;
            bool selected = view.Game.TitleMenuSelection == i;

            Brush brush =
                new SolidColorBrush(selected ? Color.FromRgb(117, 230, 255) : Color.FromRgb(174, 194, 207));

            if (selected)
            {
                view.DrawText(dc, ">", 101, baseline, 21, brush, FontWeights.Bold);
            }

            view.DrawText(
                dc, menuItems[i], 140, baseline, 21, brush, selected ? FontWeights.Bold : FontWeights.SemiBold);

            switch (i)
            {
                case 2 or 3:
                {
                    double volume = i == 2 ? view.Game.MusicVolume : view.Game.EffectsVolume;
                    DrawVolumeSlider(view, dc, 323, baseline - 12, 176, volume, selected);
                    break;
                }
                case 4:
                    DrawOptionValue(view, dc, $"WAVE {view.Game.WaveMusicPreviewWave:00}", 323, baseline, selected);
                    break;
                case 5:
                    DrawOptionValue(view, dc, view.Game.VisualQuality switch
                    {
                        0 => "LOW",
                        1 => "MEDIUM",
                        _ => "HIGH"
                    }, 323, baseline, selected);
                    break;
                case 6 or 7 or 8:
                {
                    Rect box = new(363, baseline - 18, 22, 22);
                    dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(175, 3, 15, 27)), new Pen(brush, 1.5), box);

                    bool enabled = i switch
                    {
                        6 => view.Game.FullScreenEnabled,
                        7 => view.Game.BonusStagesEnabled,
                        _ => view.Game.BossFightsEnabled
                    };

                    if (enabled)
                    {
                        Pen check = new(new SolidColorBrush(Color.FromRgb(255, 222, 110)), 2.6)
                        {
                            StartLineCap = PenLineCap.Round,
                            EndLineCap = PenLineCap.Round
                        };

                        dc.DrawLine(check, new Point(368, baseline - 6), new Point(373, baseline - 1));
                        dc.DrawLine(check, new Point(373, baseline - 1), new Point(381, baseline - 12));
                    }

                    break;
                }
            }
        }

        dc.DrawLine(
            new Pen(new SolidColorBrush(Color.FromArgb(100, 84, 155, 184)), 1), new Point(642, 38),
            new Point(642, 542));

        DrawTitleHighScores(view, dc);
    }
}
