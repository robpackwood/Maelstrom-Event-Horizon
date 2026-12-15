using System.Diagnostics;
using System.IO;
using System.Runtime;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Application.Services.Composition;
using MaelstromEventHorizon.Application.Services.Contracts;
using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Domain.Math;
using MaelstromEventHorizon.Domain.Scores;
using MaelstromEventHorizon.Infrastructure.Audio;
using MaelstromEventHorizon.Infrastructure.Randomness;
using MaelstromEventHorizon.Presentation;
using MaelstromEventHorizon.Presentation.Rendering;

internal static class Program
{
    private static readonly string? CaptureDirectory = Environment.GetEnvironmentVariable("MAELSTROM_FRAME_OUTPUT");

    [STAThread]
    private static void Main()
    {
        GCSettings.LatencyMode = GCLatencyMode.SustainedLowLatency;
        Environment.SetEnvironmentVariable("MAELSTROM_SPRITE_OUTPUT", null);
        BenchHost host = new();
        if (!File.Exists(host.PathFor("deep-space.png")))
        {
            throw new DirectoryNotFoundException("Run FrameBench from the repository root.");
        }

        CheckSound();
        GameEngineServices services = new(new(), new(), new(), new(), new(), new(), new(), new(), new());
        GameEngine game = new(host, host, host, new(host), new(), new SeededRandomSource(), services);
        GameRenderServices renderers = new(new(), new(), new(), new(), new(), new(), new(), new());
        long start = Stopwatch.GetTimestamp();
        GameView view = new(game, host, renderers);
        Console.WriteLine($"GameView with loose assets {Stopwatch.GetElapsedTime(start).TotalMilliseconds:F1} ms");
        DrawingVisual visual = new();

        void Draw()
        {
            using DrawingContext dc = visual.RenderOpen();
            view.DrawGameCanvas(dc);
        }

        void Scene(string label)
        {
            // Advance the animation clock while keeping each workload's entity counts fixed.
            GameMode mode = game.Mode;
            // A standalone DrawingVisual does not inherit the game's sampling mode.
            RenderOptions.SetBitmapScalingMode(visual, game.IsBonusStage && mode == GameMode.Playing
                ? BitmapScalingMode.Linear : BitmapScalingMode.Fant);
            Measure(label, 360, () =>
            {
                game.Mode = GameMode.Paused;
                game.Update(1d / 60);
                game.Mode = mode;
                foreach (Asteroid rock in game.Asteroids)
                {
                    rock.Angle += rock.Spin / 60;
                }

                foreach (AlienBoss boss in game.Bosses)
                {
                    boss.Age += 1d / 60;
                }

                Draw();
            });

            Snapshot(visual, label);
        }

        Scene("Title");
        game.Wave = 7;
        game.BannerTime = 0;
        game.Player.Invulnerable = 0;
        game.Player.Thrusting = true;
        game.Player.Position = new V2(22, 690);
        game.Mode = GameMode.WaveOutro;
        game.TransitionElapsed = GameEngine.WaveExitDelay;
        Scene("Pan");
        game.TransitionElapsed += 1.55;
        Scene("Zoom");
        game.Mode = GameMode.Playing;
        Random random = new(100);
        V2 Position() => new(random.Next(1280), random.Next(720));

        for (int i = 0; i < 15; i++)
        {
            game.Asteroids.Add(new Asteroid(Position(), V2.Zero, 1 + i % 3, i % 4 == 0, i));
        }

        Scene("Wave");
        game.IsBonusStage = true;
        game.BonusStageVariant = BonusStageKind.Crossfire;
        game.BonusTravelTime = 3;
        Scene("Bonus");
        game.IsBonusStage = false;
        for (int i = 0; i < 400; i++)
        {
            game.SpawnParticle(Position(), new V2(i, i / 2d), 1, 0xff5eddff, 1 + i % 7).Age = i / 400d;
        }

        for (int i = 0; i < 60; i++)
        {
            game.SpawnShot(Position(), new V2(10, i), i % 3 == 0, 1);
        }

        Scene("Burst");
        // Exercise the actual FrameworkElement and its letterboxing at different aspect ratios.
        foreach ((int width, int height) in new[] { (1280, 800), (1366, 720), (900, 600), (1280, 800) })
        {
            view.Measure(new Size(width, height));
            view.Arrange(new Rect(0, 0, width, height));
            view.UpdateLayout();
            Snapshot(view, $"Viewport {width}x{height}", width, height);
        }

        game.Asteroids.Clear();
        game.Particles.Clear();
        game.Shots.Clear();
        game.IsBossStage = true;
        foreach (AlienBossKind kind in Enum.GetValues<AlienBossKind>())
        {
            V2 position = new(220 + 420 * ((int)kind % 3), 200 + (int)kind / 3 * 340);
            game.Bosses.Add(new AlienBoss(position, kind, 1));
        }

        Scene("Bosses");
        for (int i = 0; i < GameView.BossSpriteFrameCount; i++)
        {
            foreach (AlienBoss boss in game.Bosses)
            {
                boss.Age = (i + .5) / GameView.BossSpriteFrameRate;
            }

            Draw();
            Snapshot(visual, $"Boss frame {i}");
        }

        services.GameInputService.StartDemo(game);
        for (int i = 1; i <= 3600; i++)
        {
            game.Update(1d / 120);
            if (i % 360 == 0)
            {
                Draw();
                Snapshot(visual, $"Demo {i}");
            }
        }
    }

    private static void CheckSound()
    {
        long start = Stopwatch.GetTimestamp();
        SynthSoundEffectLibrary library = new();
        double ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        Console.WriteLine($"Synthesized {library.Clips.Count} cues in {ms:F1} ms");
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach ((SoundCue cue, byte[] wave) in library.Clips)
        {
            hash.AppendData(BitConverter.GetBytes((int)cue));
            hash.AppendData(wave);
        }

        Console.WriteLine($"Audio {Convert.ToHexString(hash.GetHashAndReset())}");
    }

    private static void Measure(string label, int count, Action action)
    {
        for (int i = 0; i < 90; i++)
        {
            action();
        }

        long[] ticks = new long[count];
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < count; i++)
        {
            long start = Stopwatch.GetTimestamp();
            action();
            ticks[i] = Stopwatch.GetTimestamp() - start;
        }
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        Array.Sort(ticks);
        double Microseconds(int index) => ticks[index] * 1e6 / Stopwatch.Frequency;
        Console.WriteLine($"{label,-10} median {Microseconds(count / 2),7:F1} us   " +
                          $"p95 {Microseconds(count * 95 / 100),7:F1} us   {bytes / count,8} B/frame");
    }

    private static void Snapshot(Visual visual, string label, int width = 1280, int height = 720)
    {
        // Keep software rasterization and hashing outside the command recording timings.
        RenderTargetBitmap bitmap = new(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        if (!string.IsNullOrWhiteSpace(CaptureDirectory))
        {
            Directory.CreateDirectory(CaptureDirectory);
            PngBitmapEncoder encoder = new();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using FileStream file = File.Create(Path.Combine(CaptureDirectory, label + ".png"));
            encoder.Save(file);
        }

        byte[] pixels = new byte[width * height * 4];
        bitmap.CopyPixels(pixels, width * 4, 0);
        Console.WriteLine($"Pixels {label} {Convert.ToHexString(SHA256.HashData(pixels))}");
    }
}

internal sealed class BenchHost : IAssetProvider, IAudioService, IHighScoreRepository, IControlBindingStore,
    IDisplaySettingsStore
{
    public string PathFor(params string[] segments) =>
        Path.Combine([Environment.CurrentDirectory, "MaelstromEventHorizon", "Assets", .. segments]);
    List<HighScoreEntry> IHighScoreRepository.Load() => [];
    IReadOnlyDictionary<GameAction, Key> IControlBindingStore.Load() => new Dictionary<GameAction, Key>();
    DisplayPreferences IDisplaySettingsStore.Load() => new();
    public void Save(IEnumerable<HighScoreEntry> entries) { }
    public void Save(IReadOnlyDictionary<GameAction, Key> bindings) { }
    public void Save(DisplayPreferences preferences) { }
    public void StartTitleMusic() { }
    public void StartWaveMusic(int wave) { }
    public void StartDisabledBossStageMusic() { }
    public void StartDisabledBonusStageMusic() { }
    public void StartBossMusic() { }
    public void StartSummaryMusic(bool earnedCashBonus) { }
    public void PlayWaveSuccessFanfare() { }
    public void StartGameOverMusic() { }
    public void SetVolumes(double musicLevel, double effectsLevel) { }
    public void StopMusic(bool stopEffects = true) { }
    public void PauseAll() { }
    public void ResumeAll() { }
    public void Play(SoundCue cue, double volume = 1) { }
    public void SetThrustIntensity(double intensity) { }
    public void SetCanisterPulseActive(bool active) { }
}
