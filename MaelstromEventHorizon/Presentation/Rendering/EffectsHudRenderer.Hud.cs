using System.Windows;
using System.Windows.Media;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Domain.Enums;

namespace MaelstromEventHorizon.Presentation.Rendering;

internal sealed partial class EffectsHudRenderer
{
    private const double CenterX = GameEngine.Width / 2;
    private static readonly Brush Ice = FrozenBrush(Color.FromRgb(134, 227, 255));
    private static readonly Brush Amber = FrozenBrush(Color.FromRgb(255, 208, 123));
    private static readonly Brush Warning = FrozenBrush(Color.FromRgb(255, 135, 105));
    private static readonly Brush MeterBase = FrozenBrush(Color.FromArgb(205, 5, 16, 31));
    private static readonly Brush MeterGlass = FrozenBrush(Color.FromArgb(85, 244, 255, 255));
    private static readonly Brush MeterMark = FrozenBrush(Color.FromArgb(220, 5, 21, 32));
    private static readonly Brush ShieldCharge =
        FrozenGradient(Color.FromRgb(35, 148, 243), Color.FromRgb(102, 253, 255));
    private static readonly Brush ShieldLow =
        FrozenGradient(Color.FromRgb(255, 77, 57), Color.FromRgb(255, 194, 99));
    private static readonly Brush ShieldOffline =
        FrozenGradient(Color.FromRgb(54, 74, 92), Color.FromRgb(86, 105, 122));
    private static readonly Brush BannerShade = CreateBannerShade();
    private static readonly Pen MeterRim = FrozenPen(new SolidColorBrush(Color.FromArgb(170, 109, 186, 224)), 1);
    private readonly Dictionary<AlienBossKind, Brush> bossHealthBrushes = [];
    private readonly DrawingGroup?[] shipIndicators = new DrawingGroup[GameEngine.MaxLives + 1];
    private readonly List<(string Label, int Waves)> activePowerups = new(11);
    private (string Label, int Waves)[] displayedPowerups = [];
    private DrawingGroup? powerupText;

    private static Brush CreateBannerShade()
    {
        RadialGradientBrush shade = new()
        {
            GradientStops =
            {
                new GradientStop(Color.FromArgb(174, 1, 8, 20), .39),
                new GradientStop(Color.FromArgb(0, 1, 8, 20), 1)
            }
        };

        shade.Freeze();
        return shade;
    }

    internal void DrawHudFrame(GameView view, DrawingContext dc)
    {
        // Only the edges are shaded. The playfield wraps through this instrumentation.
        dc.DrawEllipse(BannerShade, null, new Point(148, 34), 243, 53);
        dc.DrawEllipse(BannerShade, null, new Point(1184, 34), 145, 53);
        dc.DrawEllipse(BannerShade, null, new Point(150, 688), 195, 49);
        dc.DrawRectangle(Ice, null, new Rect(28, 21, 12, 2));
        dc.DrawRectangle(Amber, null, new Rect(202, 21, 12, 2));
        view.DrawText(dc, "SCORE", 47, 26, 12, Ice, FontWeights.Bold);
        view.DrawText(dc, "LEVEL BONUS", 221, 26, 12, Amber, FontWeights.Bold);
        view.DrawText(dc, "SHIPS", 1118, 26, 12, Ice, FontWeights.Bold);
        dc.DrawRectangle(
            FrozenGradient(Color.FromArgb(155, 103, 209, 249), Color.FromArgb(0, 103, 209, 249)),
            null, new Rect(1162, 22, 94, 1));

        bool offline = view.Game.IsBonusStage;
        Brush indicator = offline ? Warning : Ice;
        dc.DrawGeometry(
            null, FrozenPen(indicator, 1.5), view.Polygon((36, 679), (44, 682), (43, 691),
                (36, 697), (29, 691), (28, 682)));
        dc.DrawGeometry(indicator, null, view.Polygon((36, 682), (36, 693), (31.5, 690), (31, 684)));
        view.DrawText(dc, offline ? "SHIELD OFFLINE" : "SHIELD", 53, 692, 12, indicator, FontWeights.Bold);
    }

    internal void DrawHudValues(GameView view, DrawingContext dc)
    {
        GameEngine game = view.Game;
        Brush bonus = game.LevelBonusCash > 1_000 ? Amber : view.Brush(Color.FromRgb(184, 197, 212));
        view.DrawText(dc, view.Money(game.Score), 27, 51, 23, Brushes.White, FontWeights.Bold);
        view.DrawText(dc, view.Money(game.LevelBonusCash), 201, 51, 23, bonus, FontWeights.Bold);

        int lives = Math.Clamp(game.Lives, 0, GameEngine.MaxLives);
        dc.DrawDrawing(shipIndicators[lives] ??= BuildShips(view, lives));
        DrawStage(view, dc);

        double charge = game.Player.Shield / 100;
        Brush shield = game.IsBonusStage ? ShieldOffline : charge < .2 ? ShieldLow : ShieldCharge;
        DrawMeter(dc, game.IsBonusStage ? new Rect(162, 684, 110, 8) : new Rect(108, 684, 164, 8), charge, shield);

        if (game.Multiplier > 1)
        {
            view.DrawCenteredText(dc, $"{game.Multiplier}×", 1207, 695, 24,
                view.Brush(Color.FromRgb(238, 181, 255)), FontWeights.Bold);
        }

        DrawActivePowerups(view, dc);

        if (game.IsDemoMode)
        {
            double y = activePowerups.Count switch { 0 => 693, > 5 => 638, _ => 660 };
            dc.DrawEllipse(BannerShade, null, new Point(CenterX, y - 4), 240, 27);
            view.DrawCenteredText(dc, "PRESS ANY KEY TO RETURN TO TITLE", CenterX, y, 12, Ice, FontWeights.Bold);
        }

        if (game is { BannerTime: > 0, Mode: GameMode.Playing })
        {
            double width = view.Format(game.Banner, 21, Brushes.White, FontWeights.Bold).Width;
            double y = game.IsBossStage || game.IsBonusStage ? 98 : 86;
            dc.PushOpacity(Math.Min(1, game.BannerTime * 2));
            dc.DrawEllipse(BannerShade, null, new Point(CenterX, y - 7), width * .7 + 50, 30);
            view.DrawCenteredText(dc, game.Banner, CenterX, y, 21, Brushes.White, FontWeights.Bold);
            dc.Pop();
        }
    }

    private static DrawingGroup BuildShips(GameView view, int lives)
    {
        // Use the delta silhouette at instrument scale so the fins and cockpit stay distinct.
        DrawingGroup ships = new();
        Brush hull = FrozenGradient(Color.FromRgb(255, 255, 255), Color.FromRgb(52, 202, 255), 90);
        Pen dim = view.Pen(Color.FromArgb(182, 109, 162, 195), 1.25);

        using (DrawingContext dc = ships.Open())
        {
            for (int i = 0; i < GameEngine.MaxLives; i++)
            {
                int x = 1128 + i * 29;
                Geometry shape = view.Polygon((x, 33), (x + 10, 52), (x, 48), (x - 10, 52));

                if (i >= lives)
                {
                    dc.DrawGeometry(MeterBase, dim, shape);
                    continue;
                }

                dc.DrawGeometry(hull, null, shape);
                dc.DrawGeometry(MeterBase, null, view.Polygon((x, 39), (x + 3, 48), (x, 46), (x - 3, 48)));
                dc.DrawRectangle(Ice, null, new Rect(x - 2, 51, 4, 1.5));
            }
        }

        ships.Freeze();
        return ships;
    }

    private void DrawStage(GameView view, DrawingContext dc)
    {
        GameEngine game = view.Game;
        AlienBoss? boss = game.Bosses.Find(static b => b.Alive);
        double width = boss is not null || game.IsBonusStage ? 410 : 146;
        dc.DrawEllipse(BannerShade, null, new Point(CenterX, 35), width, 52);

        if (boss is not null)
        {
            Color tint = view.BossColor(boss.Kind);
            string name = game.BossName(boss.Kind);
            if (boss.IsRepeatEncounter)
            {
                name = $"MEGA {name}";
            }

            string title = game.BossOnlyMode
                ? $"BOSS ONLY {(game.Wave - 1) / 5:00}   /   {name}   /   TOP 10 DISABLED"
                : $"BOSS WAVE {game.Wave:00}   /   {name}";
            view.DrawCenteredText(dc, title, CenterX, 30, 15, view.Brush(tint), FontWeights.Bold);

            if (!bossHealthBrushes.TryGetValue(boss.Kind, out Brush? fill))
            {
                fill = FrozenGradient(view.Darken(tint, .35), view.Lighten(tint, .32));
                bossHealthBrushes.Add(boss.Kind, fill);
            }

            DrawMeter(dc, new Rect(CenterX - 190, 41, 380, 8), boss.HitPoints / (double)boss.MaxHitPoints, fill);
        }
        else if (game.IsBonusStage)
        {
            string stage = game.BonusOnlyMode ? $"BONUS ONLY {game.Wave / 5:00}" : $"BONUS {game.Wave:00}";
            string dodged = $"DODGED {game.BonusAsteroidsDodged:00}/{game.BonusAsteroidTotal:00}";
            string warning = game.BonusOnlyMode ? "   /   TOP 10 DISABLED" : "";

            view.DrawCenteredText(dc, $"{stage}   /   {game.BonusStageName}   /   {dodged}", CenterX, 30, 15,
                Amber, FontWeights.Bold);
            view.DrawCenteredText(dc, $"{game.BonusStageObjective}   /   WEAPONS + SHIELDS OFFLINE{warning}",
                CenterX, 50, 11, Brushes.White, FontWeights.SemiBold);
        }
        else
        {
            view.DrawCenteredText(dc, $"WAVE {game.Wave:00}", CenterX, 42, 19, Brushes.White, FontWeights.Bold);

            for (int side = -1; side <= 1; side += 2)
            {
                Pen line = view.Pen(Color.FromArgb(120, 106, 211, 252), 1);
                dc.DrawLine(line, new Point(CenterX + side * 70, 35.5), new Point(CenterX + side * 128, 35.5));
                Pen wing = view.Pen(Color.FromRgb(94, 209, 249), 1.5);
                dc.DrawLine(wing, new Point(CenterX + side * 60, 30), new Point(CenterX + side * 54, 35.5));
                dc.DrawLine(wing, new Point(CenterX + side * 54, 35.5), new Point(CenterX + side * 60, 41));
            }
        }

        if (game.BossCountdownActive)
        {
            int seconds = Math.Max(1, (int)Math.Ceiling(game.BossCountdown));
            dc.DrawEllipse(BannerShade, null, new Point(CenterX, 335), 350, 78);
            view.DrawCenteredText(dc, $"BOSS ENGAGES IN {seconds}", CenterX, 330, 30,
                seconds == 1 ? Warning : Amber, FontWeights.Bold);
            view.DrawCenteredText(dc, "SHIP SYSTEMS LOCKED", CenterX, 368, 14, Brushes.White, FontWeights.Bold);
        }
    }

    private static void DrawMeter(DrawingContext dc, Rect bar, double fraction, Brush fill)
    {
        dc.DrawRectangle(MeterBase, MeterRim, Rect.Inflate(bar, 2.5, 2.5));
        double amount = bar.Width * Math.Clamp(fraction, 0, 1);
        dc.DrawRectangle(fill, null, new Rect(bar.X, bar.Y, amount, bar.Height));
        dc.DrawRectangle(MeterGlass, null, new Rect(bar.X, bar.Y, amount, 1.5));

        for (int tick = 1; tick < 10; tick++)
        {
            double x = Math.Round(bar.X + bar.Width * tick / 10);
            dc.DrawRectangle(MeterMark, null, new Rect(x - 1, bar.Y, 2, bar.Height));
        }
    }

    private void DrawActivePowerups(GameView view, DrawingContext dc)
    {
        GameEngine game = view.Game;
        activePowerups.Clear();
        Add(game.ReflectionShieldActive, PowerupKind.ReflectionShield, "REFLECTION SHIELD");
        Add(game.AirBrakesActive, PowerupKind.AirBrakes, "AIR BRAKES");
        Add(game.LuckActive, PowerupKind.Luck, "LUCK");
        Add(game.TripleFireActive, PowerupKind.TripleFire, "TRIPLE FIRE");
        Add(game.RiftVolleyActive, PowerupKind.RiftVolley, "RIFT VOLLEY");
        Add(game.LongRangeActive, PowerupKind.LongRange, "LONG RANGE");
        Add(game.LaserShotsActive, PowerupKind.LaserShots, "LASER SHOTS");
        Add(game.DoubleShotSizeActive, PowerupKind.DoubleShotSize, "DOUBLE SHOT SIZE");
        Add(game.RicochetArenaActive, PowerupKind.RicochetArena, "RICOCHET ARENA");
        Add(game.Player.Giant, PowerupKind.GiantShip, "GIANT SHIP");

        if (game.FreezeTime > 0)
        {
            activePowerups.Add(("TIME FREEZE", 0));
        }

        if (activePowerups.Count == 0)
        {
            return;
        }

        if (powerupText is null || !activePowerups.SequenceEqual(displayedPowerups))
        {
            displayedPowerups = activePowerups.ToArray();
            powerupText = BuildPowerupText(view);
        }

        dc.DrawDrawing(powerupText);

        void Add(bool active, PowerupKind kind, string name)
        {
            if (active)
            {
                activePowerups.Add((name, Math.Clamp(game.UpgradeWavesRemaining.GetValueOrDefault(kind, 1), 1, 4)));
            }
        }
    }

    private DrawingGroup BuildPowerupText(GameView view)
    {
        DrawingGroup drawing = new();
        double size = displayedPowerups.Length >= 6 ? 10 : 12;
        FormattedText[] labels = displayedPowerups.Select(upgrade =>
        {
            Brush tint = upgrade.Waves switch
            {
                0 => Ice,
                1 => view.Brush(Color.FromRgb(255, 112, 107)),
                2 => view.Brush(Color.FromRgb(255, 222, 94)),
                _ => view.Brush(Color.FromRgb(106, 239, 151))
            };
            string text = upgrade.Waves == 0 ? upgrade.Label : $"{upgrade.Label}  {upgrade.Waves}W";
            return view.Format(text, size, tint, FontWeights.Bold);
        }).ToArray();

        // Wrap a full loadout onto two rows at a minimum size of 10 px.
        int columns = labels.Length > 5 ? (labels.Length + 1) / 2 : labels.Length;
        using (DrawingContext dc = drawing.Open())
        {
            for (int start = 0; start < labels.Length; start += columns)
            {
                FormattedText[] row = labels.Skip(start).Take(columns).ToArray();
                double x = CenterX - row.Sum(label => label.Width + 20) / 2;
                double y = start == 0 ? 691 : 666;
                foreach (FormattedText label in row)
                {
                    dc.DrawRectangle(MeterBase, null, new Rect(x + 2, y - 15, label.Width + 16, 22));
                    dc.DrawText(label, new Point(x + 10, y - label.Baseline));
                    dc.DrawRectangle(Ice, null, new Rect(x + 2, y + 6, label.Width + 16, 1));
                    x += label.Width + 20;
                }
            }
        }

        drawing.Freeze();
        return drawing;
    }
}
