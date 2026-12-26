using Godot;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Application.Input;
using MaelstromEventHorizon.Application.Services.Input;
using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Domain.Math;
using MaelstromEventHorizon.Domain.Scores;

namespace EventHorizon;

// Drive the actual Godot input routes and C# simulation without waiting on wall time.
internal static class WaveCheck
{
    internal static async Task Run(FlightDeck scene, GameEngine g, PilotProfile profile, GameAudio audio, bool full)
    {
        var tree = scene.GetTree();
        scene.SetPhysicsProcess(false);
        bool recordExit = OS.HasFeature("editor") && DisplayServer.GetName() != "headless" &&
            OS.GetCmdlineUserArgs().Contains("--capture-exit");
        int frameNumber = 0;
        try
        {
            await scene.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            Require(g.Mode == GameMode.Title && Engine.PhysicsTicksPerSecond == 120, "start screen");
            await Capture("Title");
            if (full)
            {
                Require(GameAudio.ValidateAssets(GameAssets.Read) == 65, "decode soundtrack and effects");
                Tap(Key.F1);
                await Capture("Credits");
                Tap(Key.Right);
                await Capture("License");
                Tap(Key.Escape);
                Tap(Key.Down);
                Tap(Key.Enter);
                Require(g.Mode == GameMode.Controls, "controls menu");
                Tap(Key.Enter);
                Tap(Key.A);
                Require(new ControlBindings(profile.Controls)[ControlBindings.Actions[0]] == Key.A, "saved key");
                await Capture("Bindings");
                Tap(Key.R);
                Tap(Key.Escape);
                Require(new ControlBindings(profile.Controls)[GameAction.TurnLeft] == Key.Left, "reset keys");
                GameInputService.SelectRow(g, 4);
                Tap(Key.Right);
                Require(g.WaveMusicPreviewWave == 2 && audio.CurrentTrackCredit.Length > 0, "music preview");
                GameInputService.SelectRow(g, 7);
                Tap(Key.Enter);
                Tap(Key.Down);
                Tap(Key.Enter);
                var saved = profile.Settings.Load();
                Require(!saved.BonusStagesEnabled && !saved.BossFightsEnabled, "saved stage switches");
                Tap(Key.Enter);
                Tap(Key.Up);
                Tap(Key.Enter);
                GameInputService.SelectRow(g, 0);
            }
            Tap(Key.Enter);
            Tick(100);
            Require(g.Mode == GameMode.Playing && g.Wave == 1 && g.Asteroids.Count == 3, "wave start");
            Require(scene.GetChildren().OfType<AudioStreamPlayer>().Any(p => p.Playing && p.Stream is AudioStreamMP3),
                "wave music");
            Hold(Key.Right, true);
            Hold(Key.Space, true);
            Tick(42);
            Require(g.Player.Thrusting && g.Player.Angle > .5 && g.Player.Velocity.Length > 0, "flight");
            Tap(Key.Up);
            Tick(17);
            Require(g.Shots.Count == 1, "fire");
            await Capture("Flight");
            Hold(Key.Space, false);
            Hold(Key.Right, false);
            Hold(Key.Down, true);
            Tick(40);
            Hold(Key.Down, false);
            Require(g.Player.Shielding && g.Player.Shield < 67, "shield");
            Tap(Key.P);
            double paused = g.TotalTime;
            Tick(60);
            Require(g.Mode == GameMode.Paused && g.TotalTime == paused, "pause");
            Tap(Key.P);
            Tap(Key.Escape);
            Require(g.Mode == GameMode.QuitConfirm, "leave confirmation");
            Tap(Key.Enter);
            Require(g.Mode == GameMode.Playing, "cancel leave");

            // Shoot one of the original rocks and verify that it splits into moving fragments.
            g.Shots.Clear();
            g.CenterPlayerWithShield();
            g.Asteroids[0].Position = g.Player.Position + new V2(170, 0);
            g.Asteroids[0].Velocity = V2.Zero;
            Tap(Key.Up);
            Tick(32);
            Require(g.Asteroids.Any(rock => rock.Size == 2 && rock.Velocity.Length > 0), "fragmentation");
            await Capture("Impact");
            g.Player.Invulnerable = 0;
            var origin = g.Player.Position;
            Tap(Key.H);
            Require(g.Player.Position != origin, "hyperspace");

            // Start a fresh run so earlier points cannot mask an accounting error.
            Tap(Key.Escape);
            Tap(Key.Escape);
            Tap(Key.Enter);
            Tick(105);
            // A final small rock directly ahead makes the end-to-end scoring check deterministic.
            g.ClearWorld();
            g.CenterPlayerWithShield();
            g.CometStormWave = false;
            g.Asteroids.Add(new Asteroid(g.Player.Position + new V2(150, 0), V2.Zero, 1, false, 42));
            Tap(Key.Up);
            Tick(32);
            Require(g.WaveBaseCash == 100 && g.Score == 100 && g.Asteroids.Count == 0, "collision and score");
            Tick(220);
            Require(g.Mode == GameMode.WaveOutro && !g.Player.Thrusting, "camera settles before departure");
            var departure = g.Player.Position;
            await Capture("ExitStart");
            Tick(540);
            await Fly(60);
            Require(g.Mode == GameMode.WaveOutro && g.Player.Thrusting && g.Player.Position.X > departure.X,
                "departure thrust");
            await Capture("ExitLaunch");
            await Fly(90);
            await Capture("ExitFlight");
            await Fly(110);
            Require(g.Mode == GameMode.WaveOutro && g.Player.Position.X > GameEngine.Width - 60,
                "camera follows ship to edge");
            await Capture("ExitEdge");
            await Fly(40);
            Tick(690);
            Require(g.Mode == GameMode.WaveSummary && g.SummaryComplete && g.Score == 100 + g.SummaryTotalCash, "bank");
            await Capture("Summary");
            int bank = g.Score;
            Tap(Key.Enter);
            Tick(175);
            Require(g.Mode == GameMode.Playing && g.Wave == 2 && g.Score == bank && g.Lives == 3, "carry score to wave two");
            g.Player.Invulnerable = 0;
            g.DamagePlayer(true);
            Require(g.PlayerRespawning && g.Lives == 2, "lost ship");
            await Capture("Explosion");
            Tick(280);
            Require(!g.PlayerRespawning, "respawn");
            g.Lives = 0;
            g.Player.Invulnerable = 0;
            g.DamagePlayer(true);
            Tick(460);
            Require(g.Mode == GameMode.NameEntry, "qualifying run");
            Type("COMETX");
            Tap(Key.Backspace);
            await Capture("EnterName");
            Tap(Key.Enter);
            Require(g.Mode == GameMode.GameOver, "game over");
            var record = profile.Scores.Load().Single();
            Require(record.Name == "COMET" && record.Score == bank && record.Wave == 2, "reload saved pilot");
            await Capture("GameOver");
            Tap(Key.Enter);
            Require(g.Mode == GameMode.Title, "return to title");
            await Capture("Pilots");
            if (full)
            {
                profile.Scores.Save(Enumerable.Range(1, 12).Select(i =>
                    new HighScoreEntry($"PILOT {i}", i * 100, i, DateTime.UnixEpoch.AddSeconds(i))));
                g.HighScores.Clear();
                g.HighScores.AddRange(profile.Scores.Load());
                Require(g.HighScores.Count == 10 && g.HighScores[0].Score == 1200 &&
                    g.HighScores[^1].Score == 300, "top ten");
                GameInputService.SelectRow(g, 9);
                Tap(Key.Enter);
                Tap(Key.Escape);
                Require(profile.Scores.Load().Count == 10, "cancel clear");
                Tap(Key.Enter);
                Tap(Key.Enter);
                Require(profile.Scores.Load().Count == 0 && g.HighScores.Count == 0, "clear scores");
                GameInputService.SelectRow(g, 0);
                await CheckCampaign();
                Tap(Key.Escape);
                Tap(Key.Escape);
                Type("BONUS");
                Tick(100);
                Require(g.BonusOnlyMode && g.Wave == 5, "bonus practice");
                Tap(Key.Escape);
                Tap(Key.Escape);
                Type("BOSS");
                Tick(100);
                Require(g.BossOnlyMode && g.Wave == 6, "boss practice");
                Tap(Key.Escape);
                Tap(Key.Escape);
                Tick(7400);
                Require(g.IsDemoMode, "idle demo");
                await Capture("Demo");
                Tap(Key.Space);
                Require(!g.IsDemoMode && g.Mode == GameMode.Title && g.HighScores.Count == 0, "demo exit");
            }
            // The headless run advances hundreds of ticks within one frame. Give the audio
            // mixer a chance to retire stopped voices before tearing down the tree.
            await scene.ToSignal(tree.CreateTimer(.25), SceneTreeTimer.SignalName.Timeout);
            GD.Print(full ? "Game check passed." : "Wave check passed.");
            tree.Quit();
        }
        catch (Exception ex)
        {
            GD.PushError(ex.ToString());
            tree.Quit(1);
        }

        async Task CheckCampaign()
        {
            Tap(Key.Enter);
            Tick(100);
            int firstHealth = 0;
            for (int wave = 1; wave <= 36; wave++)
            {
                Require(g.Mode == GameMode.Playing && g.Wave == wave, $"wave {wave}");
                if (wave % 5 == 0)
                {
                    int lives = g.Lives;
                    Require(g.IsBonusStage && (int)g.BonusStageVariant == (wave / 5 - 1) % 4,
                        g.BonusStageVariant.ToString());
                    Tap(Key.Up);
                    Hold(Key.Down, true);
                    Tick(5);
                    Hold(Key.Down, false);
                    Require(!g.Player.Shielding && g.Shots.Count == 0, "dodge only");
                    if (wave == 25)
                        g.Asteroids.Add(new Asteroid(g.Player.Position, V2.Zero, 2, true, 1, true));
                    // Let the real stream run. Move the pilot to a clear spot to exercise perfect trials.
                    for (int t = 0; t < 12000 && g.Mode == GameMode.Playing; t++)
                    {
                        if (wave != 25 && g.Asteroids.Any(a => (a.Position - g.Player.Position).Length < 115))
                        {
                            g.Player.Position = (from x in Enumerable.Range(1, 11)
                                                 from y in Enumerable.Range(1, 6)
                                                 let p = new V2(105 * x, 100 * y)
                                                 orderby g.Asteroids.Min(a => (a.Position - p).Length) descending
                                                 select p).First();
                        }
                        Tick(1);
                        if (t == 600 && wave <= 20) await Capture(g.BonusStageVariant.ToString());
                    }
                    Require(g.Mode == GameMode.WaveOutro && g.Lives == lives && (wave == 25
                        ? g.BonusStageFailed && g.WaveBaseCash == 0
                        : g.BonusAsteroidsDodged == g.BonusAsteroidTotal && !g.BonusStageFailed),
                        $"trial result {g.BonusAsteroidsDodged}/{g.BonusAsteroidTotal}");
                }
                else if (wave > 1 && wave % 5 == 1)
                {
                    var boss = g.Bosses.Single();
                    Tap(Key.Up);
                    Require(g.BossCountdownActive && g.Shots.Count == 0 &&
                        (int)boss.Kind == (wave / 5 - 1) % 6, boss.Kind.ToString());
                    if (wave == 6) firstHealth = boss.HitPoints;
                    if (wave == 36) Require(boss.HitPoints > firstHealth, "stronger rematch");
                    g.Player.Invulnerable = 30;
                    Tick(800);
                    // Capture between invulnerability flashes.
                    while (((int)(g.TotalTime * 12) & 1) == 0) Tick(1);
                    if (wave < 36) await Capture(boss.Kind.ToString());
                    int hp = boss.HitPoints;
                    g.SpawnShot(boss.Position, V2.Zero, false, .6);
                    Tick(1);
                    Require(boss.HitPoints < hp, "boss hit");
                    g.DamageBoss(boss, boss.HitPoints, boss.Position);
                    Require(!boss.Alive && g.WaveBaseCash > 0, "boss defeat");
                }
                else
                {
                    Require(!g.IsBossStage && !g.IsBonusStage && g.Asteroids.Count > 0, "asteroids");
                    if (wave == 13)
                    {
                        foreach (var kind in Enum.GetValues<FighterKind>())
                            g.Fighters.Add(new Fighter(new V2(180 + 225 * (int)kind, 180), V2.Zero, kind, true));
                        g.SpawnMine();
                        g.SpawnNova();
                        g.SpawnVortex();
                        g.SpawnCanisterEntity();
                        g.SpawnCometEntity();
                        g.SpawnMultiplier();
                        g.SpawnBonusPickup();
                        Tick(100);
                        await Capture("Hazards");
                    }
                    // Skip the repeated shooting but allow the engine to detect the clear and bank it.
                    g.Asteroids.Clear();
                    g.Fighters.Clear();
                    g.Vortices.Clear();
                    g.BlackHoleTimer = -1;
                    g.CometStormWave = false;
                    g.CometStormRemaining = 0;
                    g.EventTimer = double.MaxValue;
                }
                for (int i = 0; i < 1700 && !g.SummaryInputReady; i++) Tick(1);
                Require(g.SummaryInputReady, $"wave {wave} summary ({g.Mode})");
                Tap(Key.Enter);
                Tick(175);
                await scene.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            Require(g.Wave == 37 && g.Score > 0, "continued progression");
        }

        void Tick(int count)
        {
            for (int i = 0; i < count; i++) scene._PhysicsProcess(1.0 / 120);
        }

        // Optional editor capture at 60 fps, independent of the speed of the test machine.
        async Task Fly(int ticks)
        {
            if (!recordExit)
            {
                Tick(ticks);
                return;
            }
            for (int i = 0; i < ticks; i += 2)
            {
                Tick(2);
                await Capture($"Departure/{frameNumber++:000}");
            }
        }

        async Task Capture(string name)
        {
            if (DisplayServer.GetName() == "headless") return;
            scene.QueueRedraw();
            await scene.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            if (!OS.HasFeature("editor")) return;
            using var frame = scene.GetViewport().GetTexture().GetImage();
            bool sequence = name.StartsWith("Departure/", StringComparison.Ordinal);
            string path = ProjectSettings.GlobalizePath($"res://artifacts/Godot/{name}");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            if (sequence)
            {
                frame.Convert(Image.Format.Rgb8);
                if (frame.SaveWebp(path + ".webp", true, .92f) != Error.Ok)
                    throw new IOException("Could not capture " + name);
            }
            else Require(frame.SavePng(path + ".png") == Error.Ok, "save " + name);
        }
    }

    private static void Require(bool condition, string step)
    {
        if (!condition) throw new InvalidOperationException("Wave check failed at " + step);
        GD.Print("PASS  " + step);
    }

    private static void Tap(Key key)
    {
        Hold(key, true);
        Hold(key, false);
    }

    private static void Type(string text)
    {
        foreach (char c in text)
        {
            Hold((Key)c, true, c);
            Hold((Key)c, false);
        }
    }

    private static void Hold(Key key, bool pressed, uint unicode = 0)
    {
        Godot.Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed, Unicode = unicode });
        Godot.Input.FlushBufferedEvents();
    }
}
