using Godot;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Domain.Enums;

namespace EventHorizon;

internal sealed partial class GameScreens
{
    private readonly List<(string Label, int Waves)> active = new(11);

    private void DrawHud(GameEngine game)
    {
        Shade(new(0, 0, 1280, 84), new Color(Dark, .77f), new Color(Dark, 0), true);
        canvas.DrawRect(new(28, 21, 12, 2), Ice);
        canvas.DrawRect(new(202, 21, 12, 2), Gold);
        Text("SCORE", 47, 26, 12, Ice, true);
        Text("LEVEL BONUS", 221, 26, 12, Gold, true);
        Text($"${game.Score:N0}", 27, 53, 22, White, true);
        Text($"${game.LevelBonusCash:N0}", 201, 53, 22, game.LevelBonusCash > 1000 ? Gold : Dim, true);

        Text("SHIPS", 1118, 26, 12, Ice, true);
        Line(1167, 22, 1252, Rule);
        for (int i = 0; i < GameEngine.MaxLives; i++)
        {
            float x = 1128 + 29 * i;
            Vector2[] points = [new(x, 33), new(x - 10, 52), new(x, 48), new(x + 10, 52)];
            if (i < game.Lives)
            {
                canvas.DrawPolygon(points, [White, Ice, Ice, Ice]);
                canvas.DrawColoredPolygon([new(x, 39), new(x - 3, 48), new(x, 46), new(x + 3, 48)], Dark);
                canvas.DrawRect(new(x - 2, 51, 4, 1.5f), Ice);
            }
            else canvas.DrawPolyline([.. points, points[0]], new Color(Ice, .55f), 1.25f, true);
        }

        DrawStage(game);
        bool offline = game.IsBonusStage;
        Color charge = offline ? Dim : game.Player.Shield < 20 ? Warning : Ice;
        canvas.DrawPolyline([new(36, 679), new(44, 682), new(43, 691), new(36, 697),
            new(29, 691), new(28, 682), new(36, 679)], charge, 1.5f, true);
        canvas.DrawColoredPolygon([new(36, 682), new(36, 693), new(31, 690), new(31, 684)], charge);
        Text(offline ? "SHIELD OFFLINE" : "SHIELD", 53, 692, 12, offline ? Warning : Ice, true);
        Meter(offline ? 166 : 112, 684, offline ? 110 : 164, game.Player.Shield / 100d, charge);
        if (game.Multiplier > 1) Right($"{game.Multiplier}×", 1245, 696, 24, new("e9b3ff"), 140);
        DrawUpgrades(game);

        if (game.IsDemoMode)
        {
            float y = active.Count switch { 0 => 693, > 5 => 639, _ => 660 };
            Center("DEMO     /     PRESS ANY KEY TO RETURN TO TITLE", y, 13, Ice);
        }
        if (game.Mode == GameMode.WaveOutro)
        {
            string result = game.BonusStageFailed ? "DODGE TRIAL FAILED" :
                game.IsBossStage ? "ALIEN BOSS DEFEATED" : $"WAVE {game.Wave:00} CLEARED";
            Center(result, 112, 24, game.BonusStageFailed ? Warning : Gold);
        }
        else if (game is { BannerTime: > 0, Mode: GameMode.Playing } && game.Banner != $"WAVE {game.Wave}")
        {
            Center(game.Banner, game.IsBossStage || game.IsBonusStage ? 98 : 86, 21,
                new Color(White, (float)Math.Min(1, game.BannerTime * 2)));
        }
    }

    private void DrawStage(GameEngine game)
    {
        if (game.Bosses.Find(static boss => boss.Alive) is { } boss)
        {
            Color tint = boss.Kind switch
            {
                AlienBossKind.SludgeMaw => new("8fe84f"),
                AlienBossKind.EyeTyrant => new("d976ff"),
                AlienBossKind.BoneBroodmother => new("ff8c4d"),
                AlienBossKind.DreadHarvester => new("d5d94a"),
                AlienBossKind.SolarWarden => new("ffcf54"),
                _ => new("56f1d2")
            };
            string name = (boss.IsRepeatEncounter ? "MEGA " : "") + game.BossName(boss.Kind);
            string title = game.BossOnlyMode
                ? $"BOSS ONLY {(game.Wave - 1) / 5:00}    /    {name}    /    TOP 10 DISABLED"
                : $"BOSS WAVE {game.Wave:00}    /    {name}";
            Center(title, 30, 15, tint);
            Meter(450, 41, 380, (double)boss.HitPoints / boss.MaxHitPoints, tint);
        }
        else if (game.IsBonusStage)
        {
            string stage = game.BonusOnlyMode ? $"BONUS ONLY {game.Wave / 5:00}" : $"BONUS {game.Wave:00}";
            string dodged = $"DODGED {game.BonusAsteroidsDodged:00}/{game.BonusAsteroidTotal:00}";
            string practice = game.BonusOnlyMode ? "    /    TOP 10 DISABLED" : "";
            Center($"{stage}    /    {game.BonusStageName}    /    {dodged}", 29, 15, Gold);
            Center($"{game.BonusStageObjective}    /    WEAPONS + SHIELDS OFFLINE{practice}", 51, 12, White);
        }
        else
        {
            Center($"WAVE  {game.Wave:00}", 42, 19, White);
            Line(510, 35, 570, Rule);
            Line(710, 35, 770, Rule);
            canvas.DrawPolyline([new(580, 30), new(586, 35), new(580, 41)], Ice, 1.5f, true);
            canvas.DrawPolyline([new(700, 30), new(694, 35), new(700, 41)], Ice, 1.5f, true);
        }

        if (game.BossCountdownActive)
        {
            int seconds = Math.Max(1, (int)Math.Ceiling(game.BossCountdown));
            Shade(new(350, 286, 290, 110), new Color(Dark, 0), new Color(Dark, .73f));
            Shade(new(640, 286, 290, 110), new Color(Dark, .73f), new Color(Dark, 0));
            Center($"BOSS ENGAGES IN {seconds}", 333, 30, seconds == 1 ? Warning : Gold);
            Center("SHIP SYSTEMS LOCKED", 369, 14, White);
        }
    }

    private void Meter(float x, float y, float width, double fraction, Color tint)
    {
        Rect2 frame = new(x - 2, y - 2, width + 4, 12);
        canvas.DrawRect(frame, new Color(Dark, .85f));
        canvas.DrawRect(frame, new Color(Ice, .60f), false);
        float fill = width * Math.Clamp((float)fraction, 0, 1);
        if (fill > 0)
        {
            Shade(new(x, y, fill, 8), tint.Darkened(.35f), tint.Lightened(.18f));
            canvas.DrawRect(new(x, y, fill, 1.5f), new Color(White, .40f));
        }
        for (int i = 1; i < 10; i++) canvas.DrawRect(new(x + width * i / 10 - 1, y, 2, 8), Dark);
    }

    private void DrawUpgrades(GameEngine game)
    {
        active.Clear();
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
        if (game.FreezeTime > 0) active.Add(($"TIME FREEZE   {game.FreezeTime:0.0}", 0));
        if (active.Count == 0) return;

        int columns = active.Count > 5 ? (active.Count + 1) / 2 : active.Count;
        int size = active.Count > 4 ? 10 : 12;
        Span<float> widths = stackalloc float[6];
        for (int start = 0; start < active.Count; start += columns)
        {
            int count = Math.Min(columns, active.Count - start);
            float width = 0;
            for (int i = 0; i < count; i++)
            {
                widths[i] = bold.GetStringSize(active[start + i].Label, fontSize: size).X + 20;
                width += widths[i];
            }
            float x = 640 - width / 2;
            float y = start == 0 ? 691 : 665;
            for (int i = 0; i < count; i++)
            {
                var (label, waves) = active[start + i];
                Color tint = waves switch { 0 => Ice, 1 => Warning, 2 => Gold, _ => Mint };
                canvas.DrawRect(new(x + 2, y - 15, widths[i] - 4, 22), new Color(Dark, .83f));
                Text(label, x + 10, y, size, tint, true);
                Line(x + 2, y + 7, x + widths[i] - 2, tint);
                x += widths[i];
            }
        }

        void Add(bool enabled, PowerupKind kind, string label)
        {
            if (!enabled) return;
            int waves = Math.Clamp(game.UpgradeWavesRemaining.GetValueOrDefault(kind, 1), 1, 4);
            active.Add(($"{label}  {waves}W", waves));
        }
    }
}
