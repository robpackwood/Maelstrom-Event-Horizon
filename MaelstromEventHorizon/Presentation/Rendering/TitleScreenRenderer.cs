using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Application.Input;
using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Domain.Math;
using MaelstromEventHorizon.Presentation.Drawing;

namespace MaelstromEventHorizon.Presentation.Rendering;

internal sealed class TitleScreenRenderer
{
    private static readonly string[] Objectives = GameView.TitleObjectives.Split("  /  ");
    private readonly DrawingGroup?[] hazards = new DrawingGroup?[GameView.TitleHazardGuide.Length];
    private readonly DrawingGroup?[] items = new DrawingGroup?[GameView.TitleItemGuide.Length];
    private DrawingGroup? footer;

    internal void DrawTitleTickers(GameView view, DrawingContext dc)
    {
        footer ??= BuildFooter(view);
        dc.DrawDrawing(footer);
        double time = view.Game.TotalTime + .6;
        DrawGuide(view, dc, hazards, GameView.TitleHazardGuide, time / 5, 43, "HAZARD");
        DrawGuide(view, dc, items, GameView.TitleItemGuide, time / 3.75, 670, "ITEM GUIDE");

        double phase = time / 5;
        string tip = Objectives[(int)phase % Objectives.Length];
        dc.PushOpacity(EntryOpacity(phase));
        view.DrawText(dc, tip, 145, 697, 12, view.Brush(Color.FromRgb(194, 216, 232)), FontWeights.SemiBold);
        dc.Pop();
    }

    private static double EntryOpacity(double phase)
    {
        double fraction = phase - Math.Floor(phase);
        return Math.Clamp(Math.Min(fraction + .04, 1.04 - fraction) * 18, 0, 1);
    }

    private static DrawingGroup BuildFooter(GameView view)
    {
        DrawingGroup group = new();
        using (DrawingContext dc = group.Open())
        {
            Pen rule = view.Pen(Color.FromArgb(98, 83, 158, 202), 1);
            Brush dim = view.Brush(Color.FromRgb(135, 171, 198));
            Brush blue = view.Brush(Color.FromRgb(116, 220, 253));
            dc.DrawRectangle(view.Brush(Color.FromArgb(237, 3, 12, 25)), null, new Rect(0, 578, 1280, 87));
            dc.DrawRectangle(view.Brush(Color.FromRgb(2, 8, 18)), null, new Rect(0, 665, 1280, 55));
            dc.DrawLine(rule, new Point(0, 578), new Point(1280, 578));
            dc.DrawLine(rule, new Point(0, 665), new Point(1280, 665));
            dc.DrawLine(rule, new Point(640, 598), new Point(640, 645));
            view.DrawText(dc, "MISSION", 43, 697, 12, view.Brush(Color.FromRgb(255, 205, 120)), FontWeights.Bold);
            dc.DrawLine(rule, new Point(123, 687), new Point(123, 699));

            view.DrawText(dc, "↑ ↓", 830, 697, 16, blue, FontWeights.Bold);
            view.DrawText(dc, "SELECT", 868, 697, 11, dim, FontWeights.Bold);
            view.DrawText(dc, "← →", 942, 697, 15, blue, FontWeights.Bold);
            view.DrawText(dc, "ADJUST", 988, 697, 11, dim, FontWeights.Bold);
            view.DrawText(dc, "ENTER", 1063, 697, 11, blue, FontWeights.Bold);
            view.DrawText(dc, "CONFIRM", 1106, 697, 11, dim, FontWeights.Bold);
            view.DrawText(dc, "v1.13.0", 1200, 697, 11, dim, FontWeights.SemiBold);
        }
        group.Freeze();
        return group;
    }

    // Keep the whole description on screen. Only the short fade between entries changes per frame.
    private static void DrawGuide(GameView view, DrawingContext dc, DrawingGroup?[] cache,
        (GameView.TickerIcon Icon, string Name, string Description, uint Tint)[] entries,
        double phase, double x, string heading)
    {
        int index = (int)phase % entries.Length;
        if (cache[index] is not { } entry)
        {
            entry = new DrawingGroup();
            (GameView.TickerIcon icon, string title, string details, uint color) = entries[index];
            Color tint = view.FromArgb(color);
            Brush accent = view.Brush(tint);
            using (DrawingContext content = entry.Open())
            {
                Point center = new(x + 25, 621);
                content.PushTransform(new ScaleTransform(1.65, 1.65, center.X, center.Y));
                DrawTickerIcon(view, content, icon, center, tint);
                content.Pop();
                Brush dim = view.Brush(Color.FromRgb(147, 172, 197));
                view.DrawText(content, heading, x + 70, 616, 12, dim, FontWeights.Bold);
                double end = x + 70 + view.Format(heading, 12, dim, FontWeights.Bold).Width;
                view.DrawText(content, "/", end + 10, 616, 13, dim, FontWeights.SemiBold);
                view.DrawText(content, title, end + 25, 616, 15, accent, FontWeights.Bold);
                view.DrawText(content, details, x + 70, 638, 14, Brushes.AliceBlue, FontWeights.Normal);
            }
            entry.Freeze();
            cache[index] = entry;
        }

        dc.PushOpacity(EntryOpacity(phase));
        dc.DrawDrawing(entry);
        dc.Pop();
    }

    internal void DrawControlsMenu(GameView view, DrawingContext dc)
    {
        view.DrawCenteredText(dc, "CONTROLS", GameEngine.Width / 2, 91, 40, Brushes.White, FontWeights.Black);

        view.DrawCenteredText(
            dc, "KEYBOARD", GameEngine.Width / 2, 127, 14, new SolidColorBrush(Color.FromRgb(95, 209, 238)),
            FontWeights.SemiBold);

        dc.DrawLine(
            new Pen(new SolidColorBrush(Color.FromArgb(110, 80, 166, 197)), 1), new Point(344, 151),
            new Point(936, 151));

        for (int i = 0; i < ControlBindings.Actions.Length; i++)
        {
            GameAction action = ControlBindings.Actions[i];
            bool selected = view.Game.ControlSelection == i;
            double baseline = 203 + i * 49;

            Brush labelBrush =
                new SolidColorBrush(selected ? Color.FromRgb(122, 229, 255) : Color.FromRgb(177, 199, 211));

            if (selected)
            {
                dc.DrawRectangle(view.Brush(Color.FromArgb(119, 18, 95, 139)),
                    view.Pen(Color.FromArgb(141, 95, 211, 248), 1), new Rect(344, baseline - 25, 592, 38));
                dc.DrawRectangle(labelBrush, null, new Rect(344, baseline - 25, 3, 38));
                dc.DrawGeometry(labelBrush, null, view.Polygon((361, baseline - 12), (370, baseline - 6),
                    (361, baseline), (363, baseline - 6)));
            }

            view.DrawText(
                dc, ControlBindings.ActionName(action), 390, baseline, 17, labelBrush,
                selected ? FontWeights.Bold : FontWeights.SemiBold);

            string keyName = selected && view.Game.WaitingForBinding
                ? ((int)(view.Game.TotalTime * 3) & 1) == 0
                    ? "PRESS A KEY"
                    : ""
                : ControlBindings.KeyName(view.Game.Bindings[action]);

            Brush keyBrush =
                view.Brush(selected ? Color.FromRgb(255, 214, 119) : Color.FromRgb(156, 193, 216));

            view.DrawText(dc, keyName, 730, baseline, 17, keyBrush, FontWeights.Bold);
        }

        view.DrawCenteredText(
            dc, "ENTER  CHANGE       R  DEFAULTS       ESC  BACK", GameEngine.Width / 2, 642, 12,
            new SolidColorBrush(Color.FromRgb(103, 175, 199)), FontWeights.SemiBold);
    }

    private static void DrawTickerIcon(
        GameView view, DrawingContext dc, GameView.TickerIcon icon, Point center, Color tint)
    {
        BitmapSource? sprite = icon switch
        {
            GameView.TickerIcon.Canister => view.CanisterSprite,
            GameView.TickerIcon.Cash => view.DollarSprite,
            GameView.TickerIcon.Multiplier => view.MultiplierSprite,
            GameView.TickerIcon.Asteroid => view.Renderers.PlayerAsteroidRenderer.GuideAsteroid(false),
            GameView.TickerIcon.SteelAsteroid or GameView.TickerIcon.MetalStorm =>
                view.Renderers.PlayerAsteroidRenderer.GuideAsteroid(true),
            GameView.TickerIcon.Mine => view.MineBodySprite,
            GameView.TickerIcon.BlackHole => view.VortexCoreSprite,
            GameView.TickerIcon.Supernova => view.NovaCoreSprite,
            GameView.TickerIcon.AlienBoss => view.BossSpriteFrames[0][0],
            GameView.TickerIcon.RescueShip => view.RescueShipSprite,
            GameView.TickerIcon.GiantShip => view.GiantPlayerShipSprite,
            GameView.TickerIcon.Freeze => view.TimeFreezeSprite,
            GameView.TickerIcon.SmartBomb => view.SmartBombSprite,
            GameView.TickerIcon.RicochetArena => view.RicochetArenaSprite,
            GameView.TickerIcon.Raider => view.RaiderSprite,
            GameView.TickerIcon.Interceptor => view.InterceptorSprite,
            GameView.TickerIcon.Wisp => view.WispSprite,
            GameView.TickerIcon.Bulwark => view.BulwarkSprite,
            GameView.TickerIcon.Lancer => view.LancerSprite,
            _ => null
        };

        if (sprite is not null)
        {
            double width = icon is GameView.TickerIcon.Raider or GameView.TickerIcon.Interceptor
                or GameView.TickerIcon.Wisp or GameView.TickerIcon.Bulwark or GameView.TickerIcon.Lancer ? 30 : 27;

            double height = icon is GameView.TickerIcon.Raider or GameView.TickerIcon.Interceptor
                or GameView.TickerIcon.Wisp or GameView.TickerIcon.Bulwark or GameView.TickerIcon.Lancer ? 24 : 27;

            dc.DrawImage(sprite, new Rect(center.X - width / 2, center.Y - height / 2, width, height));
            return;
        }

        SolidColorBrush brush = new(tint);
        SolidColorBrush pale = new(view.Lighten(tint, .48));

        Pen pen = new(pale, 1.5)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };

        dc.PushTransform(new TranslateTransform(center.X, center.Y));

        switch (icon)
        {
            case GameView.TickerIcon.AirBrakes:
                dc.DrawLine(pen, new Point(-12, -9), new Point(-4, 0));
                dc.DrawLine(pen, new Point(-4, 0), new Point(-12, 9));
                dc.DrawLine(pen, new Point(12, -9), new Point(4, 0));
                dc.DrawLine(pen, new Point(4, 0), new Point(12, 9));
                dc.DrawRectangle(brush, null, new Rect(-2, -10, 4, 20));
                break;

            case GameView.TickerIcon.Luck:
                dc.DrawEllipse(brush, pen, new Point(-5, -5), 5.5, 5.5);
                dc.DrawEllipse(brush, pen, new Point(5, -5), 5.5, 5.5);
                dc.DrawEllipse(brush, pen, new Point(-5, 5), 5.5, 5.5);
                dc.DrawEllipse(brush, pen, new Point(5, 5), 5.5, 5.5);
                dc.DrawLine(pen, new Point(1, 7), new Point(8, 13));
                break;

            case GameView.TickerIcon.TripleFire:
                foreach (double angle in new[] { -.48, 0.0, .48 })
                {
                    Point end = new(12 * Math.Cos(angle), 12 * Math.Sin(angle));
                    dc.DrawLine(pen, new Point(-10, 0), end);
                    dc.DrawEllipse(brush, null, end, 3, 3);
                }

                break;

            case GameView.TickerIcon.RiftVolley:
                dc.DrawEllipse(new SolidColorBrush(
                    Color.FromArgb(55, tint.R, tint.G, tint.B)), pen, new Point(-8, 0), 6, 9);

                dc.DrawEllipse(new SolidColorBrush(
                    Color.FromArgb(55, tint.R, tint.G, tint.B)), pen, new Point(8, 0), 6, 9);

                dc.DrawLine(pen, new Point(-4, -5), new Point(4, 5));
                dc.DrawLine(pen, new Point(-4, 5), new Point(4, -5));
                break;

            case GameView.TickerIcon.LongRange:
                dc.DrawLine(pen, new Point(-13, 0), new Point(10, 0));
                dc.DrawLine(pen, new Point(5, -5), new Point(11, 0));
                dc.DrawLine(pen, new Point(5, 5), new Point(11, 0));
                dc.DrawEllipse(brush, null, new Point(-10, 0), 3, 3);
                break;

            case GameView.TickerIcon.Shield:
                dc.DrawEllipse(
                    new SolidColorBrush(Color.FromArgb(55, tint.R, tint.G, tint.B)), pen, new Point(0, 0), 12, 12);

                dc.DrawArc(new Pen(pale, 2.4), new Point(0, 0), 9, -60, 150);
                dc.DrawArc(new Pen(pale, 2.4), new Point(0, 0), 9, 130, 95);
                break;

            case GameView.TickerIcon.ReflectionShield:
                dc.DrawEllipse(
                    new SolidColorBrush(Color.FromArgb(48, tint.R, tint.G, tint.B)), pen, new Point(0, 0), 12, 12);

                dc.DrawArc(new Pen(pale, 2.5), new Point(0, 0), 10, -48, 116);
                dc.DrawArc(new Pen(pale, 2.5), new Point(0, 0), 10, 132, 116);
                dc.DrawLine(pen, new Point(-4, 0), new Point(5, 0));
                dc.DrawLine(pen, new Point(1, -4), new Point(5, 0));
                dc.DrawLine(pen, new Point(1, 4), new Point(5, 0));
                break;

            case GameView.TickerIcon.Freeze:
                for (int i = 0; i < 3; i++)
                {
                    double angle = i * Math.PI / 3;
                    V2 axis = V2.FromAngle(angle) * 12;
                    dc.DrawLine(pen, new Point(-axis.X, -axis.Y), new Point(axis.X, axis.Y));
                }

                dc.DrawEllipse(pale, null, new Point(0, 0), 3, 3);
                break;

            case GameView.TickerIcon.SmartBomb:
                RadialGradientBrush bomb = new(view.Lighten(tint, .6), view.Darken(tint, .52));
                dc.DrawEllipse(bomb, pen, new Point(0, 2), 10, 10);
                dc.DrawLine(pen, new Point(5, -7), new Point(10, -13));
                dc.DrawLine(new Pen(Brushes.White, 1.8), new Point(9, -13), new Point(13, -10));
                break;

            case GameView.TickerIcon.RicochetArena:
                dc.DrawRectangle(
                    new SolidColorBrush(Color.FromArgb(70, tint.R, tint.G, tint.B)), new Pen(pale, 2),
                    new Rect(-13, -11, 26, 22));

                dc.DrawLine(pen, new Point(-9, 7), new Point(8, -6));

                dc.DrawEllipse(
                    new SolidColorBrush(Color.FromRgb(255, 238, 211)), new Pen(new SolidColorBrush(tint), 1),
                    new Point(8, -6), 5, 5);

                dc.DrawArc(new Pen(new SolidColorBrush(Color.FromRgb(255, 93, 101)), 2), new Point(8, -6), 4, -35, 75);
                dc.DrawArc(new Pen(new SolidColorBrush(Color.FromRgb(255, 220, 71)), 2), new Point(8, -6), 4, 85, 75);
                dc.DrawArc(new Pen(new SolidColorBrush(Color.FromRgb(70, 183, 255)), 2), new Point(8, -6), 4, 205, 75);
                break;

            case GameView.TickerIcon.Comet:
                dc.DrawLine(
                    new Pen(new SolidColorBrush(Color.FromArgb(65, tint.R, tint.G, tint.B)), 5), new Point(-14, 5),
                    new Point(5, -2));

                dc.DrawLine(pen, new Point(-14, 9), new Point(6, 0));
                dc.DrawEllipse(new RadialGradientBrush(Colors.White, tint), pen, new Point(7, -1), 7, 7);
                break;

            case GameView.TickerIcon.Canister:
            case GameView.TickerIcon.Cash:
            case GameView.TickerIcon.Multiplier:
            case GameView.TickerIcon.Asteroid:
            case GameView.TickerIcon.SteelAsteroid:
            case GameView.TickerIcon.Raider:
            case GameView.TickerIcon.Interceptor:
            case GameView.TickerIcon.Wisp:
            case GameView.TickerIcon.Bulwark:
            case GameView.TickerIcon.Lancer:
            case GameView.TickerIcon.MetalStorm:
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(icon), icon, null);
        }

        dc.Pop();
    }
}
