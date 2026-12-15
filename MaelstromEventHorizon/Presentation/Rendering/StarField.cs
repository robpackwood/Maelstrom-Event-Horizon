using System.Windows;
using System.Windows.Media;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Domain.Effects;
using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Domain.Math;

namespace MaelstromEventHorizon.Presentation.Rendering;

internal static class StarField
{
    private static readonly Brush BlueHalo = Halo(Color.FromRgb(55, 158, 255));
    private static readonly Brush WarmHalo = Halo(Color.FromRgb(255, 119, 39));
    private static readonly Brush VioletHalo = Halo(Color.FromRgb(143, 96, 255));

    private static Brush Halo(Color tint)
    {
        RadialGradientBrush brush = new();
        brush.GradientStops.Add(new(Color.FromArgb(165, tint.R, tint.G, tint.B), 0));
        brush.GradientStops.Add(new(Color.FromArgb(41, tint.R, tint.G, tint.B), .26));
        brush.GradientStops.Add(new(Color.FromArgb(0, tint.R, tint.G, tint.B), 1));
        brush.Freeze();
        return brush;
    }

    // The disk in the title painting is tilted 20 degrees. Dust on the far side
    // passes behind the shadow, while the near side travels across the hot band.
    internal static void DrawAccretionDust(GameView view, DrawingContext dc)
    {
        GameEngine game = view.Game;
        if (game.VisualQuality == 0)
        {
            return;
        }

        int count = game.VisualQuality == 1 ? 42 : game.Stars.Count;
        for (int i = 0; i < count; i++)
        {
            Star star = game.Stars[i];
            double radius = 183 + star.Position.X * .29;
            double angle = star.Phase - game.TotalTime * (72 / radius);
            double depth = Math.Sin(angle);
            double x = radius * Math.Cos(angle);
            double y = (star.Position.Y - 360) * .18 + radius * .205 * depth;
            if (depth < 0 && x * x + y * y < 159 * 159)
            {
                continue;
            }

            Point point = new(676 + .94 * x + .342 * y, 290 - .342 * x + .94 * y);
            double pulse = .64 + .36 * Math.Sin(1.7 * game.TotalTime + star.Position.X);
            double size = (.45 + star.Depth * .95) * pulse;
            if (size > .85)
            {
                dc.DrawEllipse(WarmHalo, null, point, size * 7, size * 7);
            }

            dc.DrawEllipse(view.Brush(Color.FromArgb((byte)(224 * pulse), 255, 211, 143)), null, point, size, size);
        }
    }

    internal static void Draw(GameView view, DrawingContext dc, V2 pan, Rect camera)
    {
        GameEngine game = view.Game;
        // Pan and zoom can expose adjacent copies of the toroidal playfield.
        int tiles = camera.IsEmpty ? 0 : 1;
        bool streaks = game.Player.Thrusting && !game.IsBonusStage;
        V2 trail = V2.FromAngle(game.Player.Angle) * -10;
        if (tiles > 0)
        {
            camera.Inflate(16, 16);
        }

        foreach (Star star in game.Stars)
        {
            V2 offset = game.IsBonusStage
                ? TrialDrift(game.BonusStageVariant, star.Phase) * game.BonusTravelTime * (.45 + star.Depth * .72)
                : pan * (.45 + star.Depth * 1.3);
            V2 wrapped = game.Wrap(star.Position + offset);
            double twinkle = .5 + .5 * Math.Sin(game.TotalTime * (.8 + star.Depth * 1.7) + star.Phase);
            double size = .36 + star.Depth * star.Depth * (.46 + twinkle * .65);
            byte alpha = (byte)(72 + twinkle * 145);
            bool warm = star.Phase < 1.1;
            Brush core = view.Brush(warm
                ? Color.FromArgb(alpha, 255, 219, 176)
                : Color.FromArgb(alpha, 201, 228, 255));

            for (int tileY = -tiles; tileY <= tiles; tileY++)
            {
                double y = wrapped.Y + tileY * GameEngine.Height;
                if (tiles != 0 && (y < camera.Top || y > camera.Bottom))
                {
                    continue;
                }

                for (int tileX = -tiles; tileX <= tiles; tileX++)
                {
                    double x = wrapped.X + tileX * GameEngine.Width;
                    if (tiles != 0 && (x < camera.Left || x > camera.Right))
                    {
                        continue;
                    }

                    Point point = new(x, y);
                    if (star.Depth > .7 && game.VisualQuality > 0)
                    {
                        double extent = size * 8;
                        Brush halo = warm ? WarmHalo : star.Phase > 5.2 ? VioletHalo : BlueHalo;
                        dc.DrawEllipse(halo, null, point, extent, extent);
                        if (star.Depth > .92 && game.VisualQuality == 2)
                        {
                            dc.DrawEllipse(halo, null, point, extent * 1.75, .65);
                            dc.DrawEllipse(halo, null, point, .65, extent);
                        }
                    }

                    if (streaks && star.Depth > .6)
                    {
                        double length = (star.Depth - .5) * 1.6;
                        dc.DrawLine(view.Pen(Color.FromArgb((byte)(alpha * .28), 146, 212, 255), .75),
                            new Point(x + trail.X * length, y + trail.Y * length), point);
                    }

                    dc.DrawEllipse(core, null, point, size, size);
                }
            }
        }
    }

    private static V2 TrialDrift(BonusStageKind kind, double phase) => kind switch
    {
        BonusStageKind.Crossfire => new V2(Math.Sin(phase) * 110, Math.Cos(phase) * 95),
        BonusStageKind.SlalomGates => new V2(-138, 0),
        BonusStageKind.SpiralSwarm => new V2(-52, 78),
        _ => new V2(-92, 56)
    };
}
