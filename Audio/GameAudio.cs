using Godot;
using MaelstromEventHorizon.Application.Services.Contracts;
using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Infrastructure.Audio;

namespace EventHorizon;

internal sealed partial class GameAudio : IAudioService
{
    private readonly Func<string, byte[]> readAsset;
    private readonly IReadOnlyDictionary<SoundCue, byte[]> synthesized = new SynthSoundEffectLibrary().Clips;
    private readonly Dictionary<byte[], AudioStreamWav> decoded = new();
    private readonly Dictionary<string, AudioStream?> recordings = new();
    private readonly AudioStreamPlayer music = new();
    private readonly AudioStreamPlayer thrust = new();
    private readonly Godot.Timer canisterPulse = new() { WaitTime = .76 };
    private readonly Voice[] voices = new Voice[24];
    private long nextVoiceOrder;
    private Track? currentTrack;
    private float trackLevel;
    private float musicVolume = 1;
    private float thrustIntensity;
    private float effectsVolume = 1;
    private bool paused;

    internal string CurrentTrackCredit => music.HasStreamPlayback() ? currentTrack?.Credit ?? "" : "";

    internal GameAudio(Node parent, Func<string, byte[]> readAsset)
    {
        this.readAsset = readAsset;
        var engine = SynthesizedClip(SoundCue.Thrust);
        engine.LoopEnd = (int)Math.Round(engine.GetLength() * engine.MixRate);
        engine.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        thrust.Stream = engine;
        canisterPulse.Timeout += PlayCanisterPulse;
        parent.AddChild(music);
        parent.AddChild(thrust);
        parent.AddChild(canisterPulse);

        for (int i = 0; i < voices.Length; ++i)
        {
            var voice = voices[i] = new Voice();
            voice.Player.Finished += () => Release(voice);
            voice.Cutoff.Timeout += () => Release(voice);
            voice.Player.AddChild(voice.Cutoff);
            parent.AddChild(voice.Player);
        }
    }

    internal static int ValidateAssets(Func<string, byte[]> readAsset)
    {
        int count = 0;
        foreach (string path in AssetPaths)
        {
            using var stream = Decode(path, readAsset(path));
            if (stream is null || stream.GetLength() <= 0)
                throw new InvalidDataException($"Cannot decode {path}");
            ++count;
        }

        return count;
    }

    private static AudioStream? Decode(string path, byte[] bytes) =>
        path.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)
            ? AudioStreamMP3.LoadFromBuffer(bytes)
            : AudioStreamWav.LoadFromBuffer(bytes);

    private AudioStream? Load(string path)
    {
        try
        {
            return Decode(path, readAsset(path));
        }
        catch (Exception error) when (error is IOException or InvalidDataException)
        {
            GD.PushWarning($"Cannot load {path}. {error.Message}");
            return null;
        }
    }

    public void StartTitleMusic() => StartTrack(Waves[12], .30f);

    public void StartWaveMusic(int wave)
    {
        StopEffects();
        StartTrack(Waves[(Math.Max(1, wave) - 1) % Waves.Length], .30f);
    }

    public void StartDisabledBossStageMusic()
    {
        StopEffects();
        StartTrack(NoBoss, .42f);
    }

    public void StartDisabledBonusStageMusic()
    {
        StopEffects();
        StartTrack(NoBonus, .40f);
    }

    public void StartBossMusic() => StartTrack(Boss, .38f, Bonus);

    public void StartSummaryMusic(bool earnedCashBonus)
    {
        StopEffects();
        if (earnedCashBonus) StartTrack(Celebration, .34f, Bonus);
        else StartTrack(Summary, .22f);
    }

    public void StartGameOverMusic() => StartTrack(GameOver, .26f, Summary);

    public void PlayWaveSuccessFanfare() => StartTrack(Victory, .40f, loop: false);

    private void StartTrack(Track track, float level, Track? fallback = null, bool loop = true)
    {
        if (paused) ResumeAll();
        music.Stop();

        // Keep just one compressed song. Cycling music previews must not cache the entire soundtrack.
        if (track != currentTrack)
        {
            UnloadTrack();
            if (!TryLoadTrack(track, loop) &&
                (fallback is null || !TryLoadTrack(fallback, loop)) &&
                (!loop || !TryLoadTrack(Normal, true)))
            {
                if (!loop) Play(SoundCue.Wave);
                return;
            }
        }

        trackLevel = level;
        music.VolumeLinear = trackLevel * musicVolume;
        music.Play();
    }

    private bool TryLoadTrack(Track track, bool loop)
    {
        if (Load(track.Path) is not AudioStreamMP3 stream) return false;
        stream.Loop = loop;
        music.Stream = stream;
        currentTrack = track;
        return true;
    }

    private void UnloadTrack()
    {
        var previous = music.Stream;
        music.Stream = null;
        previous?.Dispose();
        currentTrack = null;
    }

    public void SetVolumes(double musicLevel, double effectsLevel)
    {
        musicVolume = Math.Clamp((float)musicLevel, 0, 1);
        music.VolumeLinear = trackLevel * musicVolume;
        effectsVolume = Math.Clamp((float)effectsLevel, 0, 1);
        thrust.VolumeLinear = thrustIntensity * effectsVolume;
        Rebalance();
    }

    public void StopMusic(bool stopEffects = true)
    {
        music.Stop();
        UnloadTrack();
        if (stopEffects) StopEffects();
        if (paused) ResumeAll();
    }

    private void StopEffects()
    {
        foreach (var voice in voices) voice.Stop();
        SetThrustIntensity(0);
        canisterPulse.Stop();
    }

    public void PauseAll() => SetPaused(true);
    public void ResumeAll() => SetPaused(false);

    private void SetPaused(bool value)
    {
        paused = value;
        music.StreamPaused = value;
        thrust.StreamPaused = value;
        canisterPulse.Paused = value;
        foreach (var voice in voices)
        {
            voice.Player.StreamPaused = value;
            voice.Cutoff.Paused = value;
        }
    }

    private AudioStreamWav SynthesizedClip(SoundCue cue)
    {
        // Announcers reuse several buffers. Decode each unique buffer only once.
        byte[] bytes = synthesized[cue];
        if (!decoded.TryGetValue(bytes, out var clip))
        {
            clip = AudioStreamWav.LoadFromBuffer(bytes);
            decoded.Add(bytes, clip);
        }

        return clip;
    }

    private AudioStream Clip(SoundCue cue)
    {
        if (Recordings.TryGetValue(cue, out string? path))
        {
            if (!recordings.TryGetValue(path, out var recording))
            {
                recording = Load(path);
                recordings.Add(path, recording);
            }

            if (recording is not null) return recording;
        }

        return SynthesizedClip(cue == SoundCue.SupernovaDetonation ? SoundCue.Nova : cue);
    }

    public void Play(SoundCue cue, double volume = 1)
    {
        if (paused || volume <= 0 || effectsVolume == 0) return;

        // When all voices are busy, replace the oldest so new impacts remain audible.
        Voice voice = voices[0];
        foreach (var candidate in voices)
        {
            if (candidate.Order < voice.Order) voice = candidate;
            if (voice.Order == 0) break;
        }

        voice.Stop();
        voice.Player.Stream = Clip(cue);
        voice.Order = ++nextVoiceOrder;
        voice.Level = (float)volume * (cue is SoundCue.ShipCrash or SoundCue.EnemyDestroyed ? .75f : 1);
        Rebalance();
        voice.Player.Play();

        double cutoff = cue switch
        {
            SoundCue.Pickup => .75,
            SoundCue.BonusVoice => 1.1,
            SoundCue.ShieldImpact => .55,
            SoundCue.ShieldSave => 1.0,
            SoundCue.RescueCelebration => .9,
            SoundCue.SludgeMawHit => .19,
            SoundCue.EyeTyrantHit or SoundCue.BoneBroodmotherHit or SoundCue.VoidLeechHit
                or SoundCue.DreadHarvesterHit or SoundCue.SolarWardenHit => .15,
            _ => 0
        };
        if (cutoff > 0) voice.Cutoff.Start(cutoff);
    }

    private void Release(Voice voice)
    {
        voice.Stop();
        Rebalance();
    }

    private void Rebalance()
    {
        int count = 0;
        foreach (var voice in voices)
            if (voice.Order != 0) ++count;

        float headroom = count <= 1 ? 1 : Math.Max(.4f, 1 / MathF.Sqrt(1 + (count - 1) * .38f));
        foreach (var voice in voices)
            if (voice.Order != 0)
                voice.Player.VolumeLinear = Math.Clamp(voice.Level * effectsVolume, 0, 1) * headroom;
    }

    public void SetThrustIntensity(double intensity)
    {
        float next = Math.Clamp((float)intensity, 0, .73f);
        if (next == 0 && thrustIntensity == 0) return;

        thrustIntensity = next;
        if (thrustIntensity == 0)
        {
            thrust.Stop();
            return;
        }

        thrust.VolumeLinear = thrustIntensity * effectsVolume;
        if (!paused && !thrust.Playing) thrust.Play();
    }

    public void SetCanisterPulseActive(bool active)
    {
        bool pulsing = !canisterPulse.IsStopped();
        if (active == pulsing) return;

        if (!active)
        {
            canisterPulse.Stop();
            return;
        }

        PlayCanisterPulse();
        canisterPulse.Start();
    }

    private void PlayCanisterPulse() => Play(SoundCue.CanisterPulse, .22);

    private sealed class Voice
    {
        internal readonly AudioStreamPlayer Player = new();
        internal readonly Godot.Timer Cutoff = new() { OneShot = true };
        internal long Order;
        internal float Level;

        internal void Stop()
        {
            if (Order == 0) return;
            Player.Stop();
            Cutoff.Stop();
            Order = 0;
        }
    }
}
