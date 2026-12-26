#if TOOLS
using Godot;

namespace EventHorizon;

internal sealed partial class GameScreens
{
    internal void DrawTrailerTitle(float time, bool closing)
    {
        canvas.DrawRect(Screen, Dark);
        float width = 1420 + time * (closing ? -16 : 22);
        canvas.DrawTextureRect(assets.Texture("Space/event-horizon.png"),
            new Rect2(640 - width * .505f, 237 - width * .181f, width, width * .5625f), false);
        Shade(new(0, 230, 1280, 328), new Color(Dark, 0), new Color(Dark, .98f), true);
        canvas.DrawRect(new(0, 558, 1280, 162), new Color(Dark, .98f));

        float a = Mathf.SmoothStep(0, .72f, time);
        float w = 760 + 36 * a + time * 5;
        float y = (closing ? 368 : 395) + (1 - a) * 25;
        canvas.DrawTextureRect(logo, new(640 - w / 2, y, w, w * .095f), false, new Color(Colors.White, a));
        float subtitle = Mathf.SmoothStep(.4f, 1.25f, time);
        const string name = "EVENT HORIZON";
        float spacing = 31 + 8 * subtitle;
        for (int i = 0; i < name.Length; i++)
            Text(name[i].ToString(), 620 + (i - 6) * spacing, y + 124, 25, new Color(Ice, subtitle),
                true, HorizontalAlignment.Center, 40);
        Line(640 - w / 2, y + 114, 355, new Color(Ice, subtitle * .56f));
        Line(925, y + 114, 640 + w / 2, new Color(Ice, subtitle * .56f));
        if (closing)
        {
            Center("WINDOWS     /     macOS", 579, 23, new Color(Gold, subtitle));
            Center("github.com/robpackwood/Maelstrom-Event-Horizon", 626, 18, new Color(White, subtitle));
        }
        else
            Center("AN ARCADE SPACE SHOOTER", 607, 18, new Color(Gold, Mathf.SmoothStep(1.3f, 2, time)));

        float fade = Math.Max(1 - Mathf.SmoothStep(0, .58f, time), Mathf.SmoothStep(4.42f, 5, time));
        canvas.DrawRect(Screen, new Color(Colors.Black, fade));
    }

    internal void DrawTrailerCaption(string label, float time, int start, bool ending)
    {
        if (label.Length > 0)
        {
            float enter = Mathf.SmoothStep(.04f, .38f, time);
            float opacity = enter * (1 - Mathf.SmoothStep(2.3f, 2.85f, time));
            float x = 30 - (1 - enter) * 24;
            float w = bold.GetStringSize(label, fontSize: 27).X + 52;
            Shade(new(x, 573, w + 90, 77), new Color(Dark, .97f * opacity), new Color(Dark, 0));
            canvas.DrawRect(new(x, 577, 4, 63), new Color(Ice, opacity));
            string category = start switch
            {
                < 11 => "ASTEROID WAVES",
                < 41 => "SHIP UPGRADES",
                < 56 => "FIELD PICKUPS",
                < 76 => "WEAPONS OFFLINE",
                _ => "BOSS ENCOUNTERS"
            };
            Text(category, x + 19, 595, 13, new Color(Gold, opacity), true);
            Text(label, x + 18, 631, 27, new Color(White, opacity), true);
        }
        if (start == 5 && time < .45f)
            canvas.DrawRect(Screen, new Color(Colors.Black, 1 - Mathf.SmoothStep(0, .45f, time)));
        if (ending)
            canvas.DrawRect(Screen, new Color(Colors.Black, Mathf.SmoothStep(3.45f, 4, time)));
    }
}
#endif
