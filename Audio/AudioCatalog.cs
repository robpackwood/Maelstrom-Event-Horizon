using MaelstromEventHorizon.Domain.Enums;

namespace EventHorizon;

internal sealed partial class GameAudio
{
    private sealed record Track(string Path, string Credit);

    // Playback order follows SynthAudio, including the opening swap and both Anti Entity mixes.
    private static readonly Track[] Waves =
    [
        new("Music/wave-02-persevere.mp3", "Persevere — Vitalezzz"),
        new("Music/wave-12-gsf-discovery.mp3", "GSF Discovery — Vitalezzz"),
        new("Music/wave-03-trance-battle.mp3", "Trance Battle — MintoDog"),
        new("Music/wave-04-star-on-the-horizon.mp3", "Star On The Horizon — Vitalezzz"),
        new("Music/wave-05-trance-boss-battle.mp3", "Trance Boss Battle — MintoDog"),
        new("Music/wave-06-emergency.mp3", "Emergency! — Leonardo Paz"),
        new("Music/wave-07-magic-space.mp3", "Magic Space — CodeManu"),
        new("Music/wave-08-the-calm-unknown.mp3", "The Calm Unknown — Dizzy Crow / Daniel Michel"),
        new("Music/wave-09-anti-entity.mp3", "Anti Entity (loop) — TAD"),
        new("Music/wave-10-space-boss-battle.mp3", "Space Boss Battle — MintoDog"),
        new("Music/wave-11-outworld.mp3", "Outworld — Vitalezzz"),
        new("Music/wave-13-joining-forces.mp3", "Joining Forces — Vitalezzz"),
        new("Music/wave-18-robotic-soundtrack.mp3", "Robotic — Fato Shadow"),
        new("Music/wave-19-anti-entity-original.mp3", "Anti Entity — TAD"),
        new("Music/wave-20-stillness-of-space.mp3", "Stillness of Space — Leonardo Paz"),
        new("Music/wave-07-virtual-rush.mp3", "Virtual Rush — Vitalezzz"),
        new("Music/wave-10-subspace.mp3", "Subspace — Vitalezzz"),
        new("Music/wave-13-the-rift.mp3", "The Rift — Vitalezzz")
    ];

    private static readonly Track Normal = new("through-the-universe.mp3", "Through The Universe — Vitalezzz");
    private static readonly Track Bonus = new("Music/singularity-action.mp3", "Singularity (Action) — Vitalezzz");
    private static readonly Track Boss = new("Music/boss-heavy-ominous.mp3", "Heavy Boss Battle 1 — MintoDog");
    private static readonly Track NoBoss = new("Music/disabled-boss-space-battle.mp3", "Space Battle — MintoDog");
    private static readonly Track NoBonus = new("Music/disabled-bonus-party-sector.mp3", "Party Sector — Joth");
    private static readonly Track Summary = new("Music/summary-calm-space-music.mp3", "Space Music — Nia Mi");
    private static readonly Track Celebration = new("Music/summary-celebration-our-expanse.mp3", "Our Expanse — Bobjt");
    private static readonly Track GameOver = new("Music/game-over-alone.mp3", "Alone");
    private static readonly Track Victory = new("Music/level-complete-victory-party.mp3", "Victory Party — Of Far Different Nature");

    internal static readonly string[] AttributionLines =
    [
        "Music under CC BY 4.0   •   https://creativecommons.org/licenses/by/4.0/",
        "Emergency!  /  Stillness of Space — Leonardo Paz",
        "https://opengameart.org/content/outer-space-music-pack",
        "The Calm Unknown — Dizzy Crow / Daniel Michel",
        "https://opengameart.org/content/full-orchestral-soundtrack-8-tracks-1436",
        "These three tracks were converted from OGG to MP3 and may have been trimmed for looping.",
        "Anti Entity (original and loop) — TAD",
        "https://opengameart.org/content/anti-entity",
        "Robotic — Fato Shadow",
        "https://opengameart.org/content/robotic-soundtrack",
        "Victory Party — Of Far Different Nature",
        "https://opengameart.org/content/victory-party",
        "The remaining credited MP3 files were renamed for the game."
    ];

    // Only cues that override the synthesized library are listed here.
    // The optional human-*.wav pack is absent, so announcers retain their synthesized cues.
    private static readonly Dictionary<SoundCue, string> Recordings = new()
    {
        [SoundCue.EnemyFire] = "SoundEffects/sfx_01b.wav",
        [SoundCue.EnemyWarning] = "SoundEffects/enemy-arrival-danger-alarm.wav",
        [SoundCue.BossAlarm] = "SoundEffects/sfx_02d.wav",
        [SoundCue.Pickup] = "SoundEffects/powerup-celebration.wav",
        [SoundCue.BonusVoice] = "SoundEffects/bonus-male-voice.wav",
        [SoundCue.Shield] = "SoundEffects/shield-activation.wav",
        [SoundCue.ShieldImpact] = "SoundEffects/shield-impact.wav",
        [SoundCue.ShieldSave] = "SoundEffects/shield-save-nice.mp3",
        [SoundCue.ReflectionBreak] = "SoundEffects/sfx_05b.wav",
        [SoundCue.Nova] = "SoundEffects/sfx_09a.wav",
        [SoundCue.Life] = "SoundEffects/extra-ship-fanfare.wav",
        [SoundCue.RescueCelebration] = "SoundEffects/rescue-thank-you.wav",
        [SoundCue.Vortex] = "SoundEffects/sfx_13c.wav",
        [SoundCue.Coin] = "SoundEffects/bonus-coin-jingle.wav",
        [SoundCue.ChaChing] = "SoundEffects/sfx_15b.wav",
        [SoundCue.CometCelebration] = "SoundEffects/sfx_05c.wav",
        [SoundCue.ShipCrash] = "SoundEffects/ship-explosion-retro.wav",
        [SoundCue.ShipBlast] = "SoundEffects/sfx_17a.wav",
        [SoundCue.SupernovaDetonation] = "SoundEffects/supernova-detonation.mp3",
        [SoundCue.BonusFailed] = "SoundEffects/sfx_18a.wav",
        [SoundCue.VortexHit] = "SoundEffects/sfx_13b.wav",
        [SoundCue.NovaHit] = "SoundEffects/sfx_09b.wav",
        [SoundCue.RicochetBounce] = "SoundEffects/ricochet-boing.mp3",
        [SoundCue.EnemyHit] = "SoundEffects/sfx_06b.wav",
        [SoundCue.EnemyDestroyed] = "SoundEffects/enemy-mechanical-explosion.wav",
        [SoundCue.MineHit] = "SoundEffects/sfx_12b.wav",
        [SoundCue.SludgeMawHit] = "SoundEffects/sludge-maw-gastric-hit.wav",
        [SoundCue.EyeTyrantHit] = "SoundEffects/sfx_20a.wav",
        [SoundCue.BoneBroodmotherHit] = "SoundEffects/sfx_21a.wav",
        [SoundCue.VoidLeechHit] = "SoundEffects/sfx_22a.wav",
        [SoundCue.DreadHarvesterHit] = "SoundEffects/sfx_20b.wav",
        [SoundCue.SolarWardenHit] = "SoundEffects/sfx_21b.wav",
        [SoundCue.CometSpawn] = "SoundEffects/comet-arrival-fire-crackle.wav",
        [SoundCue.SludgeMawFire] = "SoundEffects/sfx_12c.wav",
        [SoundCue.EyeTyrantFire] = "SoundEffects/sfx_01c.wav",
        [SoundCue.BoneBroodmotherFire] = "SoundEffects/sfx_02b.wav",
        [SoundCue.VoidLeechFire] = "SoundEffects/sfx_02c.wav",
        [SoundCue.DreadHarvesterFire] = "SoundEffects/sfx_20c.wav",
        [SoundCue.SolarWardenFire] = "SoundEffects/sfx_21b.wav"
    };

    internal static IEnumerable<string> AssetPaths => Waves
        .Concat([Normal, Bonus, Boss, NoBoss, NoBonus, Summary, Celebration, GameOver, Victory])
        .Select(track => track.Path)
        .Concat(Recordings.Values.Distinct());
}
