using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Domain.Math;
using MaelstromEventHorizon.Presentation.Drawing;

namespace MaelstromEventHorizon.Presentation.Rendering;

internal sealed partial class CombatActorRenderer
{
    // Symmetric pairs of glowing seams in the carapace and gems in the crown.
    // Positions are fractions of the square texture, relative to its center.
    private static readonly Point[] HarvesterVents =
        [new(.137, -.403), new(.34, -.205), new(.411, -.065), new(.416, .088), new(.348, .245),
         new(.22, .363), new(0, .074)];
    private static readonly Point[] WardenJewels =
        [new(0, -.265), new(.265, -.138), new(.247, .2), new(0, .307)];
    private readonly SpriteLighting lights = new();

    internal void DrawFighters(GameView view, DrawingContext dc)
    {
        foreach (Fighter fighter in view.Game.Fighters)
        {
            bool little = fighter.Kind is FighterKind.Interceptor or FighterKind.Wisp;

            Color glow = fighter.Kind switch
            {
                FighterKind.Interceptor => Color.FromRgb(63, 228, 255),
                FighterKind.Wisp => Color.FromRgb(157, 112, 255),
                FighterKind.Bulwark => Color.FromRgb(255, 165, 64),
                FighterKind.Lancer => Color.FromRgb(255, 63, 175),
                _ => Color.FromRgb(255, 57, 112)
            };

            SpriteLighting.Light light = lights[fighter.Elite ? Color.FromRgb(255, 181, 48) : glow];
            light.DrawHalo(view, dc, view.Pt(fighter.Position), fighter.Radius * (fighter.Elite ? 1.95 : 1.58));
            (double sin, double cos) = Math.SinCos(fighter.Angle);
            dc.PushTransform(new MatrixTransform(new Matrix(
                cos, sin, -sin, cos, fighter.Position.X, fighter.Position.Y)));

            BitmapImage? sprite = fighter.Kind switch
            {
                FighterKind.Interceptor => view.InterceptorSprite,
                FighterKind.Wisp => view.WispSprite,
                FighterKind.Bulwark => view.BulwarkSprite,
                FighterKind.Lancer => view.LancerSprite,
                _ => view.RaiderSprite
            };

            if (sprite is not null)
            {
                DrawFighterSprite(view, dc, fighter, sprite, light);
            }
            else
            {
                Geometry wings = little
                    ? view.Polygon((22, 0), (1, -12), (-18, -15), (-10, 0), (-18, 15), (1, 12))
                    : view.Polygon((27, 0), (6, -13), (-25, -21), (-16, -2), (-27, 0), (-16, 2), (-25, 21), (6, 13));

                view.DrawGlowGeometry(dc, wings, glow, 8);

                LinearGradientBrush body = new(view.Lighten(glow, .75), view.Darken(glow, .72), new Point(1, 0),
                    new Point(0, 1));

                dc.DrawGeometry(body, new Pen(new SolidColorBrush(view.Lighten(glow, .4)), 1.5), wings);

                dc.DrawEllipse(
                    new SolidColorBrush(Color.FromRgb(5, 12, 24)), new Pen(new SolidColorBrush(glow), 1),
                    new Point(7, 0), 7, 5);

                dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(255, 246, 170)), null, new Point(13, 0), 2, 2);
            }

            dc.Pop();
        }
    }

    private static void DrawFighterSprite(
        GameView view, DrawingContext dc, Fighter fighter, BitmapImage sprite, SpriteLighting.Light light)
    {
        // Nozzle centers are fractions of the source art, measured from the sprite center.
        (double width, double engineX, double spread, double offsetY, bool triple) = fighter.Kind switch
        {
            FighterKind.Interceptor => (52, -.355, .095, -.008, false),
            FighterKind.Wisp => (54, -.27, .213, -.012, true),
            FighterKind.Bulwark => (92, -.408, .19, -.015, true),
            FighterKind.Lancer => (66, -.344, .103, -.01, true),
            _ => (72, -.444, .1, .024, false)
        };

        width *= fighter.Elite ? 1.12 : 1;
        double height = width * sprite.PixelHeight / sprite.PixelWidth;
        double throttle = .55 + Math.Min(.65, fighter.Velocity.Length / 180);
        double length = width * throttle * (.29 + Math.Sin(fighter.Age * 31) * .04);
        double x = engineX * width;

        for (int side = -1; side <= 1; side++)
        {
            if (side == 0 && !triple)
            {
                continue;
            }

            double y = height * (offsetY + side * spread);
            dc.DrawEllipse(light.Flare, null, new Point(x - 2, y), length, height * .088);

            if (view.Game.VisualQuality > 0 && view.TransparentEffects.ReserveDisk(9) > 0)
            {
                dc.DrawEllipse(light.Flare, null, new Point(x - length * .28, y), length * 1.5, 1.5);
            }
        }

        dc.DrawImage(sprite, new Rect(-width / 2, -height / 2, width, height));
    }

    internal void DrawBosses(GameView view, DrawingContext dc)
    {
        for (int bossIndex = 0; bossIndex < view.Game.Bosses.Count; bossIndex++)
        {
            AlienBoss boss = view.Game.Bosses[bossIndex];

            if (!boss.Alive)
            {
                continue;
            }

            Color tint = BossColor(boss.Kind);
            SpriteLighting.Light light = lights[boss.Kind switch
            {
                AlienBossKind.DreadHarvester => Color.FromRgb(191, 242, 42),
                AlienBossKind.SolarWarden => Color.FromRgb(255, 148, 29),
                _ => tint
            }];

            double hover = Math.Sin(boss.Age * (boss.Kind == AlienBossKind.BoneBroodmother ? 1.1 : 1.65)) *
                           (boss.Kind == AlienBossKind.EyeTyrant ? 5 : 2.5);

            double breathe = Math.Sin(boss.Age * 2.25);
            double scaleX = boss.VisualScale * (1 + breathe * (boss.Kind == AlienBossKind.VoidLeech ? .025 : .012));
            double scaleY = boss.VisualScale * (1 - breathe * (boss.Kind == AlienBossKind.SludgeMaw ? .025 : .012));
            V2 position = new(boss.Position.X, boss.Position.Y + hover);

            if (view.Game.BossCountdownActive || view.Game.BossInvulnerability > 0)
            {
                double phase = view.Game.TotalTime * 180;
                double ring = boss.Radius * (1.1 + Math.Sin(view.Game.TotalTime * 7) * .06);

                Color ward = view.Game.BossCountdownActive
                    ? Color.FromRgb(255, 210, 91)
                    : Color.FromRgb(105, 222, 255);

                lights[ward].DrawHalo(view, dc, view.Pt(position), ring * 1.65);

                dc.DrawArc(
                    view.Pen(Color.FromArgb(185, ward.R, ward.G, ward.B), 1.5), view.Pt(position), ring, phase, 128);

                dc.DrawArc(
                    view.Pen(Color.FromArgb(120, ward.R, ward.G, ward.B), 1), view.Pt(position), ring * 1.17,
                    -phase * .72, 86);
            }

            light.DrawHalo(view, dc, view.Pt(position), boss.Radius * (1.83 + .09 * breathe));
            dc.PushTransform(new MatrixTransform(new Matrix(scaleX, 0, 0, scaleY, position.X, position.Y)));
            DrawBossAura(view, dc, boss, light);
            BitmapSource[] frames = view.BossSpriteFrames[(int)boss.Kind];
            int cycleLength = (frames.Length - 1) * 2;
            int cycleFrame = (int)(boss.Age * GameView.BossSpriteFrameRate) % cycleLength;
            int frame = cycleFrame < frames.Length ? cycleFrame : cycleLength - cycleFrame;
            Rect spriteRect = BossSpriteRect(boss.Kind);
            dc.DrawImage(frames[frame], spriteRect);

            // Only the single-texture variants have mapped armour lights.
            if (ReferenceEquals(frames[0], frames[^1]))
            {
                DrawArmourLights(view, dc, boss, spriteRect, light);
            }

            DrawAttackTell(view, dc, boss, light);

            if (boss.HurtFlash > 0)
            {
                dc.PushOpacity(Math.Clamp(boss.HurtFlash / .14, 0, 1) * .82);
                dc.PushOpacityMask(new ImageBrush(frames[frame]) { Stretch = Stretch.Fill });
                dc.DrawRectangle(Brushes.White, null, spriteRect);
                dc.Pop();
                dc.Pop();
            }

            dc.Pop();
        }
    }

    internal void DrawBossBody(GameView view, DrawingContext dc, AlienBoss boss)
    {
        switch (boss.Kind)
        {
            case AlienBossKind.SludgeMaw:
                DrawSludgeMaw(view, dc, boss);
                break;

            case AlienBossKind.EyeTyrant:
                DrawEyeTyrant(view, dc, boss);
                break;

            case AlienBossKind.BoneBroodmother:
                DrawBoneBroodmother(view, dc, boss);
                break;

            case AlienBossKind.VoidLeech:
                DrawVoidLeech(view, dc, boss);
                break;

            case AlienBossKind.DreadHarvester:
                DrawHarvester(view, dc);
                break;

            case AlienBossKind.SolarWarden:
                DrawEyeTyrant(view, dc, boss);
                break;

            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    // Preserve the rounded mechanical design if the detailed sprite is unavailable.
    private static void DrawHarvester(GameView view, DrawingContext dc)
    {
        Pen rim = view.Pen(Color.FromRgb(124, 195, 250), 2);
        Pen brass = view.Pen(Color.FromRgb(248, 193, 88), 4);
        RadialGradientBrush shell = new(Color.FromRgb(79, 124, 202), Color.FromRgb(17, 32, 67));
        RadialGradientBrush glass = new(Colors.LightYellow, Color.FromRgb(145, 217, 4));
        dc.DrawEllipse(shell, rim, new Point(), 93, 93);
        dc.DrawEllipse(null, rim, new Point(), 80, 80);
        dc.DrawEllipse(glass, brass, new Point(0, 18), 31, 31);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            int x = 24 * sign;
            dc.DrawEllipse(glass, brass, new Point(x, -35), 16, 16);
            dc.DrawEllipse(Brushes.MidnightBlue, null, new Point(x - 3 * sign, -34), 8, 9);
            dc.DrawEllipse(Brushes.White, null, new Point(x - 3 * sign - 3, -37), 3, 3);
        }
    }

    internal Color BossColor(AlienBossKind kind)
    {
        return kind switch
        {
            AlienBossKind.SludgeMaw => Color.FromRgb(143, 232, 79),
            AlienBossKind.EyeTyrant => Color.FromRgb(217, 118, 255),
            AlienBossKind.BoneBroodmother => Color.FromRgb(255, 140, 77),
            AlienBossKind.DreadHarvester => Color.FromRgb(213, 217, 74),
            AlienBossKind.SolarWarden => Color.FromRgb(255, 207, 84),
            _ => Color.FromRgb(86, 241, 210)
        };
    }

    private static Rect BossSpriteRect(AlienBossKind kind)
    {
        return kind switch
        {
            AlienBossKind.SludgeMaw => new Rect(-110, -103, 220, 206),
            AlienBossKind.EyeTyrant => new Rect(-105, -105, 210, 210),
            AlienBossKind.BoneBroodmother => new Rect(-116, -105, 232, 210),
            AlienBossKind.DreadHarvester => new Rect(-84, -84, 168, 168),
            AlienBossKind.SolarWarden => new Rect(-91, -91, 182, 182),
            _ => new Rect(-108, -108, 216, 216)
        };
    }

    private static void DrawArmourLights(
        GameView view, DrawingContext dc, AlienBoss boss, Rect bounds, SpriteLighting.Light light)
    {
        Point[] emitters = boss.Kind switch
        {
            AlienBossKind.DreadHarvester => HarvesterVents,
            AlienBossKind.SolarWarden => WardenJewels,
            _ => []
        };

        if (emitters.Length == 0 || view.Game.VisualQuality == 0 || view.TransparentEffects.ReserveDisk(36) == 0)
        {
            return;
        }

        for (int i = 0; i < emitters.Length; i++)
        {
            double amplitude = .5 + .5 * Math.Cos(boss.Age * 5 - i * 1.26);
            double size = (3 + 14 * amplitude * amplitude) * (boss.Kind == AlienBossKind.SolarWarden ? 1.3 : .7);
            double x = emitters[i].X * bounds.Width;
            double y = emitters[i].Y * bounds.Height;
            dc.DrawEllipse(light.Flare, null, new Point(x, y), size, size);

            if (x > 0)
            {
                dc.DrawEllipse(light.Flare, null, new Point(-x, y), size, size);
            }
            else
            {
                dc.DrawEllipse(light.Flare, null, new Point(0, y), size * 2, 1.4);
            }
        }
    }

    private static void DrawBossAura(GameView view, DrawingContext dc, AlienBoss boss, SpriteLighting.Light light)
    {
        if (view.Game.VisualQuality == 0 || view.TransparentEffects.ReserveDisk(24) == 0)
        {
            return;
        }

        int count = view.Game.VisualQuality == 2 ? 18 : 8;
        double radius = boss.Radius / boss.VisualScale;

        for (int i = 0; i < count; i++)
        {
            double progress = (boss.Age * .51 + i * .414) % 1;
            double angle = i * 2.4 + progress * .65 + (int)boss.Kind;
            double distance = radius * (.72 + progress * .83);
            double spark = Math.Sin(Math.PI * progress) * (1.7 + i % 5);
            Point mote = new(distance * Math.Cos(angle), distance * Math.Sin(angle));
            dc.DrawEllipse(light.Flare, null, mote, spark, spark);
        }
    }

    private static void DrawAttackTell(GameView view, DrawingContext dc, AlienBoss boss, SpriteLighting.Light light)
    {
        double timer = boss.Kind is AlienBossKind.SludgeMaw or AlienBossKind.BoneBroodmother
            ? Math.Min(boss.AttackTimer, boss.SpecialTimer)
            : boss.AttackTimer;

        if (timer is <= 0 or >= .7)
        {
            return;
        }

        double charge = 1 - timer / .7;

        Point focus = boss.Kind switch
        {
            AlienBossKind.SludgeMaw => new Point(9, 23),
            AlienBossKind.EyeTyrant => new Point(12, -3),
            AlienBossKind.BoneBroodmother => new Point(0, 33),
            AlienBossKind.SolarWarden => new Point(0, -3),
            AlienBossKind.DreadHarvester => new Point(0, 12),
            _ => new Point(0, 0)
        };

        double radius = 6 + charge * 32;
        dc.DrawEllipse(light.Flare, null, focus, radius, radius);
        dc.DrawEllipse(light.Flare, null, focus, radius * 2.35, 1 + charge);

        if (view.Game.VisualQuality > 0 && view.TransparentEffects.ReserveDisk(18) > 0)
        {
            // A narrowing spiral leads the eye to the emission point.
            for (int i = 0; i < 8; i++)
            {
                double angle = i * Math.PI * .25 + charge * 2.8;
                double distance = (1 - charge) * (47 + 8 * (i % 3));
                Point point = new(focus.X + distance * Math.Cos(angle), focus.Y + distance * Math.Sin(angle));
                dc.DrawEllipse(light.Flare, null, point, 4, 4);
            }
        }
    }
}
