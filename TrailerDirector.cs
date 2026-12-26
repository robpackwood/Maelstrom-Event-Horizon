#if TOOLS
using Godot;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Domain.Math;

namespace EventHorizon;

// An editor-only, fixed-clock cut of the actual simulation. Each shot starts
// with a fresh encounter so no recorded inputs or save data are needed.
internal sealed class TrailerDirector
{
    private const int Fps = 30;
    private const int TicksPerFrame = 120 / Fps;
    private const double Dt = 1d / 120;
    private readonly GameEngine g;
    private readonly bool preview;
    private TrailerPilot pilot = new();
    private int frame;
    private int cut = -1;
    private int localTick;
    private float seconds;
    private bool ending;

    private record Shot(int Start, int Wave, string Caption);
    private static readonly Shot[] Edit =
    [
        new(0, 0, ""),
        new(5, 1, "BREAK THE FIELD"),
        new(11, 3, "COLLECT CANISTERS"),
        new(16, 4, "TRIPLE FIRE"),
        new(21, 7, "RIFT VOLLEY"),
        new(26, 8, "LASER SHOTS"),
        new(31, 9, "RICOCHET ARENA"),
        new(36, 13, "GIANT SHIP"),
        new(41, 12, "CHASE THE COMETS"),
        new(46, 14, "RESCUE A SHIP"),
        new(51, 17, "SMART BOMB"),
        new(56, 5, "DODGE TRIALS"),
        new(61, 10, ""),
        new(66, 15, ""),
        new(71, 20, ""),
        new(76, 6, "SIX ALIEN BOSSES"),
        new(82, 11, ""),
        new(87, 16, ""),
        new(92, 21, ""),
        new(97, 26, ""),
        new(102, 31, ""),
        new(111, -1, ""),
        new(115, 0, "")
    ];

    internal TrailerDirector(GameEngine game, bool previewCuts)
    {
        g = game;
        preview = previewCuts;
        g.Audio.SetVolumes(0, .36);
    }

    // Preview simulates the same ticks but draws just two frames per second.
    internal bool Advance()
    {
        if (frame >= 120 * Fps)
        {
            GD.Print($"TRAILER COMPLETE  {frame} frames");
            return false;
        }
        int count = preview ? Fps / 2 : 1;
        for (int i = 0; i < count; i++, frame++)
        {
            if (cut + 1 < Edit.Length && frame == Edit[cut + 1].Start * Fps)
            {
                cut++;
                Begin(Edit[cut]);
            }
            seconds = frame / (float)Fps - Edit[cut].Start;
            if (Edit[cut].Wave == 0) continue;
            for (int j = 0; j < TicksPerFrame; ++j) Step();
        }
        return true;
    }

    private void Begin(Shot shot)
    {
        GD.Print($"TRAILER  {shot.Start}s  wave {shot.Wave}  {shot.Caption}  previous {g.Mode}");
        localTick = 0;
        ending = shot.Wave == -1;
        if (ending)
        {
            g.ClearWorld();
            g.Wave = 31;
            g.Mode = GameMode.Playing;
            g.CenterPlayerWithShield();
            g.Player.Position = new V2(300, 480);
            g.Player.Angle = -.22;
            g.Player.SpawnShieldTime = g.Player.Invulnerable = 0;
            g.BeginWaveOutro();
            g.TransitionElapsed = GameEngine.WaveExitDelay - .8;
            return;
        }
        if (shot.Wave == 0)
        {
            g.Audio.StopMusic();
            return;
        }

        g.ClearWorld();
        g.Wave = shot.Wave - 1;
        g.Player = new Ship(new V2(640, 360));
        g.Lives = 3;
        g.FireCooldown = g.TurnVelocity = g.ThrustRamp = 0;
        g.BeginNextWave();
        g.EventTimer = double.MaxValue;
        g.BlackHoleTimer = g.CometTimer = g.CanisterTimer = g.MultiplierTimer =
            g.RarePowerupTimer = g.RescueTimer = -1;
        g.CometStormWave = false;
        g.Player.SpawnShieldTime = g.BannerTime = 0;
        pilot = new TrailerPilot();

        if (g.IsBossStage)
        {
            g.BossCountdown = 0;
            g.Player.Position = new V2(295, 348);
            var boss = g.Bosses.Single();
            boss.AttackTimer = .35;
            boss.SpecialTimer = 2.4;
            pilot.FireInterval = shot.Wave == 31 ? .17 : .24;
            if (shot.Wave == 31) g.TripleFireActive = true;
        }
        else if (g.IsBonusStage)
        {
            // Cut into the action after the first asteroids have entered.
            for (int i = 0; i < 360; i++) Step();
        }
        else
        {
            g.Player.Position = new V2(385, 365);
            switch (shot.Wave)
            {
                case 1:
                    g.Asteroids[0].Position = new V2(810, 340);
                    g.Asteroids[1].Position = new V2(580, 145);
                    g.Asteroids[2].Position = new V2(1040, 535);
                    break;
                case 3:
                    Pickup(PickupKind.Canister);
                    break;
                case 4:
                    g.TripleFireActive = true;
                    Enemy(FighterKind.Raider, 920, 175);
                    Enemy(FighterKind.Interceptor, 1040, 525);
                    break;
                case 7:
                    g.RiftVolleyActive = true;
                    Enemy(FighterKind.Wisp, 990, 410);
                    g.SpawnMine();
                    break;
                case 8:
                    g.LaserShotsActive = true;
                    Enemy(FighterKind.Lancer, 995, 160);
                    Enemy(FighterKind.Bulwark, 910, 540);
                    break;
                case 9:
                    Pickup(PickupKind.RicochetArena);
                    g.TripleFireActive = true;
                    break;
                case 13:
                    g.Player.SetGiant(true);
                    g.DoubleShotSizeActive = true;
                    g.Asteroids.Add(new Asteroid(new(865, 365), new(-35, 4), 3, true, 75, mega:true, colossal:true));
                    break;
                case 12:
                    g.SpawnMultiplier();
                    pilot.Focus = new Comet(new(990, 340), new(-126, 22), 5000, 0xffff6e9e);
                    g.Comets.Add((Comet)pilot.Focus);
                    g.Comets.Add(new Comet(new(80, 150), new(245, 14), 3000, 0xff62dcff));
                    g.Comets.Add(new Comet(new(1130, 565), new(-225, -16), 2000, 0xffffc65b));
                    break;
                case 14:
                    Pickup(PickupKind.RescueShip);
                    g.SpawnVortex();
                    g.SpawnNova();
                    break;
                case 17:
                    Pickup(PickupKind.SmartBomb);
                    Enemy(FighterKind.Bulwark, 820, 170);
                    Enemy(FighterKind.Lancer, 1040, 550);
                    break;
            }
        }
    }

    private void Pickup(PickupKind kind)
    {
        var pickup = new Pickup(new V2(835, 338), new V2(-55, 8), kind);
        g.Pickups.Add(pickup);
        pilot.Focus = pickup;
    }

    private void Enemy(FighterKind kind, int x, int y) =>
        g.Fighters.Add(new Fighter(new V2(x, y), new V2(-40, 0), kind, true));

    private void Step()
    {
        if (!ending)
            pilot.Step(g, localTick * Dt, Dt);
        g.Update(Dt);
        if (g.BonusStageFailed && g.Mode == GameMode.WaveOutro && g.TransitionElapsed == 0)
            GD.Print($"TRAILER  trial {g.Wave} impact at {localTick * Dt:0.00}");
        localTick++;
    }

    internal void Draw(GameScreens screens, PlayfieldRenderer playfield)
    {
        if (cut < 0) return;
        Shot shot = Edit[cut];
        if (shot.Wave == 0)
        {
            screens.DrawTrailerTitle(seconds, cut != 0);
            return;
        }
        Vector2 pan = screens.DrawBackground(g);
        playfield.Draw(g, pan);
        if (!ending) screens.DrawInterface(g, false);
        screens.DrawTrailerCaption(shot.Caption, seconds, shot.Start, ending);
    }
}
#endif
