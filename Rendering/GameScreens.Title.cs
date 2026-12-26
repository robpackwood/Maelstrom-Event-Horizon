using Godot;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Application.Input;
using MaelstromEventHorizon.Domain.Enums;

namespace EventHorizon;

internal sealed partial class GameScreens
{
    private static readonly string[] MenuItems =
    [
        "PLAY", "CONTROLS", "MUSIC", "SOUND FX", "WAVE TRACK", "GRAPHICS", "FULL SCREEN",
        "BONUS STAGES", "BOSS FIGHTS", "CLEAR HIGH SCORES", "QUIT"
    ];

    private static Rect2 MenuRow(int row)
    {
        float y = row switch
        {
            0 => 167,
            1 => 207,
            <= 8 => 247 + (row - 2) * 34,
            _ => 494 + (row - 9) * 35
        };
        float height = row == 0 ? 40 : 32;
        return new Rect2(43, y - height / 2, 345, height);
    }

    internal int MenuRowAt(Vector2 position)
    {
        for (int i = 0; i < MenuItems.Length; i++)
        {
            if (MenuRow(i).HasPoint(position)) return i;
        }
        return -1;
    }

    private void Selection(Rect2 rect)
    {
        Shade(rect, new("10688ee6"), new("082e51c0"));
        canvas.DrawRect(rect, new Color(Ice, .57f), false);
        canvas.DrawRect(new(rect.Position, new(3, rect.Size.Y)), Ice);
        float y = rect.GetCenter().Y, x = rect.Position.X + 14;
        canvas.DrawColoredPolygon([new(x, y - 7), new(x + 11, y), new(x, y + 7), new(x + 3, y)], Ice);
    }

    private void DrawTitle(GameEngine game, bool muted)
    {
        canvas.DrawTextureRect(logo, new(42, 43, 452, 43), false);
        Line(43, 109, 130, Rule);
        Line(408, 109, 492, Rule);
        const string subtitle = "EVENT HORIZON";
        for (int i = 0; i < subtitle.Length; i++)
            Text(subtitle[i].ToString(), 139 + 20 * i, 115, 16, Ice, true, HorizontalAlignment.Center, 20);

        int hover = MenuRowAt(canvas.GetLocalMousePosition());
        for (int i = 0; i < MenuItems.Length; i++)
        {
            Rect2 row = MenuRow(i);
            float y = row.GetCenter().Y;
            bool selected = game.TitleMenuSelection == i;
            if (selected) Selection(row);
            else if (i == hover) canvas.DrawRect(row, new Color(Ice, .10f));

            bool play = i == 0;
            Text(MenuItems[i], 80, y + (play ? 8 : 6), play ? 22 : 16, selected ? White : new("c2d6e6"), true);
            Color tint = selected ? Gold : Ice;
            switch (i)
            {
                case 2 or 3:
                    double volume = i == 2 ? game.MusicVolume : game.EffectsVolume;
                    for (int tick = 0; tick < 20; tick++)
                    {
                        Rect2 mark = new(225 + 5.4f * tick, y - 4, 3.8f, 9);
                        canvas.DrawRect(mark, tick < Math.Round(volume * 20) ? tint : new("2b4054"));
                    }
                    Right($"{volume * 100:0}%", 376, y + 5, 13, tint, 44);
                    break;
                case 4 or 5:
                    string option = i == 4 ? $"WAVE {game.WaveMusicPreviewWave:00}" :
                        game.VisualQuality switch { 0 => "LOW", 1 => "MEDIUM", _ => "HIGH" };
                    Text(option, 240, y + 5, 14, tint, true, HorizontalAlignment.Center, 128);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = 304 + side * 69;
                        canvas.DrawPolyline([new(x - 5 * side, y - 5), new(x, y), new(x - 5 * side, y + 5)],
                            tint, 1.5f, true);
                    }
                    break;
                case 6 or 7 or 8:
                    bool enabled = i switch
                    {
                        6 => game.FullScreenEnabled,
                        7 => game.BonusStagesEnabled,
                        _ => game.BossFightsEnabled
                    };
                    if (!selected && !enabled) tint = Dim;
                    Text(enabled ? "ON" : "OFF", 229, y + 5, 13, tint, true);
                    canvas.DrawRect(new(339, y - 6, 34, 13), new Color(Dark, .88f));
                    canvas.DrawRect(new(339, y - 6, 34, 13), tint, false);
                    canvas.DrawRect(new(enabled ? 357 : 341, y - 4, 14, 9), tint);
                    break;
                default:
                    if (selected) Right("ENTER   ↵", 373, y + 5, 13, Ice, 100);
                    break;
            }
        }
        Line(46, 227, 385, Rule);
        Line(46, 472, 385, Rule);

        // Trophy and pilot records occupy the darker far edge of the painting.
        canvas.DrawArc(new(965, 61), 10, 0, Mathf.Pi, 20, Gold, 2, true);
        canvas.DrawColoredPolygon([new(959, 56), new(971, 56), new(970, 65), new(965, 70), new(960, 65)], Gold);
        canvas.DrawRect(new(964, 69, 2, 5), Gold);
        canvas.DrawRect(new(959, 73, 12, 2), Gold);
        Text("TOP 10 PILOTS", 990, 72, 20, White, true);
        Line(1151, 65, 1236, Rule);
        DrawScores(game, 950, 112, 286, 41, false);

        canvas.DrawRect(new(0, 578, 1280, 142), Dark);
        Line(0, 578, 1280, Rule);
        Line(0, 665, 1280, Rule);
        canvas.DrawLine(new(640, 598), new(640, 645), Rule);
        double time = game.TotalTime + .6;
        DrawGuide(Hazards, time / 5, 43, "HAZARD");
        DrawGuide(Items, time / 3.75, 670, "ITEM GUIDE");
        Text("MISSION", 43, 697, 12, Gold, true);
        Text(Missions[(int)(time / 5) % Missions.Length], 131, 697, 13, White);
        Text("↑ ↓", 735, 697, 16, Ice, true);
        Text("SELECT", 773, 697, 12, Dim, true);
        Text("← →", 851, 697, 15, Ice, true);
        Text("ADJUST", 896, 697, 12, Dim, true);
        Text("ENTER", 978, 697, 12, Ice, true);
        Text("CONFIRM", 1028, 697, 12, Dim, true);
        Text("F1", 1148, 697, 12, Ice, true);
        Text("CREDITS", 1174, 697, 12, Dim, true);
        if (muted) Right("MUTED", 1235, 562, 12, Gold, 100);
    }

    private void DrawScores(GameEngine game, float x, float y, float width, float step, bool showWave)
    {
        float right = x + width - 6;
        Text("#", x + 10, y, 12, Dim, true);
        Text("PILOT", x + 49, y, 12, Dim, true);
        if (showWave) Text("WAVE", x + 245, y, 12, Dim, true);
        Right("SCORE", right, y, 12, Dim, 125);
        Line(x, y + 12, x + width, Rule);
        int highlighted = game.HighlightedHighScoreIndex;
        for (int i = 0; i < 10; i++)
        {
            float baseline = y + step * (i + 1);
            if (i == highlighted)
                canvas.DrawRect(new(x, baseline - step + 13, width, step - 2), new Color(Gold, .16f));

            Color rank = i switch { 0 => Gold, 1 => White, 2 => new("ef9960"), _ => Dim };
            Text($"{i + 1:00}", x + 6, baseline, 15, rank, true);
            if (i < game.HighScores.Count)
            {
                var entry = game.HighScores[i];
                Color ink = i == highlighted || i == 0 ? Gold : White;
                string score = $"${entry.Score:N0}";
                float maxWidth = showWave ? 185 : width - 69 - bold.GetStringSize(score, fontSize: 15).X;
                float nameWidth = bold.GetStringSize(entry.Name, fontSize: 15).X;
                int size = Math.Clamp((int)(15 * maxWidth / Math.Max(1, nameWidth)), 9, 15);
                Text(entry.Name, x + 49, baseline, size, ink, true, width: maxWidth);
                if (showWave) Text($"{entry.Wave:00}", x + 245, baseline, 15, Dim);
                Right(score, right, baseline, 15, ink, 160);
            }
            else
            {
                Text("—", x + 49, baseline, 15, Dim);
            }
            Line(x, baseline + 12, x + width, Rule);
        }
    }

    private void DrawControls(GameEngine game)
    {
        Panel(660, 33, 654);
        Center("CONTROLS", 95, 36, White);
        Center("KEYBOARD", 128, 14, Ice);
        Line(344, 151, 936, Rule);
        for (int i = 0; i < ControlBindings.Actions.Length; i++)
        {
            var action = ControlBindings.Actions[i];
            bool selected = game.ControlSelection == i;
            float y = 203 + 49 * i;
            if (selected) Selection(new(344, y - 25, 592, 38));
            Text(ControlBindings.ActionName(action), 390, y, 17, selected ? White : Dim, true);
            bool waiting = selected && game.WaitingForBinding;
            string name = waiting ? "PRESS A KEY" : ControlBindings.KeyName(game.Bindings[action]);
            Color ink = selected ? Gold : Dim;
            if (waiting) ink = new Color(Gold, .75f + .25f * MathF.Cos(7 * (float)game.TotalTime));
            Right(name, 905, y, 17, ink, 280);
        }
        string help = !game.WaitingForBinding ? "ENTER    Change key              R    Defaults              ESC    Back" :
            ControlBindings.Actions[game.ControlSelection] == GameAction.Quit ? "Press a key to assign it to Quit." :
            "Press a key to assign it, or ESC to cancel.";
        Center(help, 643, 15, Ice);
    }
}
