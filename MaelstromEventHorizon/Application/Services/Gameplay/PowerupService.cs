using MaelstromEventHorizon.Domain.Effects;
using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Domain.Math;

namespace MaelstromEventHorizon.Application.Services.Gameplay;

internal sealed class PowerupService
{
    internal const int UpgradeDurationWaves = 4;

    internal void UpdateDeathEffects(GameEngine game, double dt)
    {
        double drag = game.Particles.Count == 0 ? 1 : Math.Pow(.96, dt * 60);

        foreach (Particle particle in game.Particles)
        {
            particle.Age += dt;
            particle.Position += particle.Velocity * dt;
            particle.Velocity *= drag;

            if (particle.Age >= particle.Lifetime)
            {
                particle.Alive = false;
            }
        }

        foreach (Shockwave ring in game.Shockwaves)
        {
            ring.Age += dt;

            if (ring.Age >= ring.Lifetime)
            {
                ring.Alive = false;
            }
        }

        foreach (FloatingText text in game.FloatingTexts)
        {
            text.Age += dt;
        }

        game.UpdateShipDebris(dt);
        game.RecycleEffects();
    }

    internal void RespawnPlayer(GameEngine game)
    {
        game.CenterPlayerWithShield();
        game.Player.Shield = 67;
        game.ThreatRetreatTime = GameEngine.ThreatRetreatDuration;
        game.ShowBanner("SHIP RESTORED", 1.4);
    }

    internal void AwardCanister(GameEngine game)
    {
        if (HasEveryEquipablePowerup(game))
        {
            game.LastPowerupTime = 4;
            game.AwardImmediateScore(5_000, game.Player.Position);
            game.ShowBanner("ALL UPGRADES — $5,000 BONUS", 2.2);
            game.Audio.Play(SoundCue.Pickup, .9);
            return;
        }

        List<PowerupKind> available =
        [
            .. Enum.GetValues<PowerupKind>().Where(candidate => CanAwardPowerup(game, candidate))
        ];

        if (available.Count == 0)
        {
            game.LastPowerupTime = 4;
            game.AwardImmediateScore(5_000, game.Player.Position);
            game.ShowBanner("$5,000 BONUS", 2.2);
            game.Audio.Play(SoundCue.Pickup, .9);
            return;
        }

        PowerupKind power = available[game.Random.Next(available.Count)];
        game.LastPowerupTime = 4;

        switch (power)
        {
            case PowerupKind.AirBrakes:
                game.AirBrakesActive = true;
                break;

            case PowerupKind.Luck:
                game.LuckActive = true;
                game.EnsureLuckyWaveEvents();
                break;

            case PowerupKind.TripleFire:
                game.TripleFireActive = true;
                break;

            case PowerupKind.RiftVolley:
                game.RiftVolleyActive = true;
                break;

            case PowerupKind.LongRange:
                game.LongRangeActive = true;
                break;

            case PowerupKind.LaserShots:
                game.LaserShotsActive = true;
                break;

            case PowerupKind.DoubleShotSize:
                game.DoubleShotSizeActive = true;
                break;

            case PowerupKind.Shields:
                game.Player.Shield = Math.Min(100, game.Player.Shield + 65);
                break;

            case PowerupKind.ReflectionShield:
                game.ReflectionShieldActive = true;
                break;

            case PowerupKind.Freeze:
                game.FreezeTime = 8;
                break;

            case PowerupKind.RicochetArena:
                game.RicochetArenaActive = true;
                break;

            case PowerupKind.GiantShip:
                game.Player.SetGiant(true);
                game.Player.Invulnerable = Math.Max(game.Player.Invulnerable, .65);
                game.SpawnShockwave(game.Player.Position, .72, 0xffffd85a, 145);
                game.Spark(game.Player.Position, 0xffffef9c, 24);
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }

        if (IsTemporaryUpgrade(power))
        {
            // Do not charge the partly completed pickup wave against the
            // duration: upgrades remain through the next four full waves.
            game.UpgradeWavesRemaining[power] = UpgradeDurationWaves + 1;
        }

        game.ShowBanner(PowerupAnnouncementText(power), 2.2);
        game.Audio.Play(SoundCue.Pickup, .9);

        if (power == PowerupKind.GiantShip)
        {
            game.Audio.Play(SoundCue.GiantGrow, .96);
        }
    }

    internal void AwardRarePowerup(GameEngine game, PickupKind kind)
    {
        switch (kind)
        {
            case PickupKind.TimeFreeze:
                game.FreezeTime = 8;
                game.ShowBanner("TIME FREEZE ACQUIRED", 2.2);
                game.Audio.Play(SoundCue.Pickup, .9);
                game.SpawnShockwave(game.Player.Position, .52, 0xff8eecff, 120);
                game.Spark(game.Player.Position, 0xffd7fbff, 16);
                return;
            case PickupKind.SmartBomb:
                SmartBomb(game);
                game.ShowBanner("SMART BOMB DETONATED", 2.2);
                game.Audio.Play(SoundCue.Pickup, .9);
                game.SpawnShockwave(game.Player.Position, .68, 0xffff674f, 155);
                game.Spark(game.Player.Position, 0xffffd49b, 22);
                return;
            case PickupKind.Canister:
            case PickupKind.Multiplier:
            case PickupKind.Bonus:
            case PickupKind.RescueShip:
            case PickupKind.RicochetArena:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
        }

        game.RicochetArenaActive = true;
        game.UpgradeWavesRemaining[PowerupKind.RicochetArena] = UpgradeDurationWaves + 1;
        game.ShowBanner("RICOCHET ARENA ACQUIRED", 2.2);
        game.Audio.Play(SoundCue.Pickup, .9);
        game.SpawnShockwave(game.Player.Position, .52, 0xffd78cff, 120);
        game.Spark(game.Player.Position, 0xffffe7bb, 16);
    }

    internal void ShrinkGiantShip(GameEngine game, V2 impactPosition)
    {
        game.Player.SetGiant(false);
        game.UpgradeWavesRemaining.Remove(PowerupKind.GiantShip);
        game.Player.Invulnerable = Math.Max(game.Player.Invulnerable, 1.2);
        game.Player.Velocity *= .58;
        game.SpawnShockwave(game.Player.Position, .7, 0xffffb44f, 155);
        game.SpawnShockwave(game.Player.Position, .44, 0xffffffff, 92);
        game.Spark(impactPosition, 0xffffe8a3, 28);
        game.SpawnFloatingText(game.Player.Position, "GIANT HULL ABSORBED HIT", 0xffffdc72);
        game.ShowBanner("GIANT SHIP SHRUNK - HULL INTACT", 2.1);
        game.Audio.Play(SoundCue.GiantShrink, .95);
    }

    internal void ClearEquippedPowerups(GameEngine game)
    {
        game.RestoreGiantShipAfterBonus = false;
        game.ReflectionShieldActive = false;
        game.AirBrakesActive = false;
        game.LuckActive = false;
        game.TripleFireActive = false;
        game.RiftVolleyActive = false;
        game.LongRangeActive = false;
        game.LaserShotsActive = false;
        game.DoubleShotSizeActive = false;
        game.RicochetArenaActive = false;
        game.Player.SetGiant(false);
        game.FreezeTime = 0;
        game.UpgradeWavesRemaining.Clear();
    }

    internal void AdvanceTemporaryUpgrades(GameEngine game)
    {
        foreach (PowerupKind power in game.UpgradeWavesRemaining.Keys.ToArray())
        {
            int waves = game.UpgradeWavesRemaining[power] - 1;

            if (waves > 0)
            {
                game.UpgradeWavesRemaining[power] = waves;
                continue;
            }

            game.UpgradeWavesRemaining.Remove(power);
            DeactivateTemporaryUpgrade(game, power);
        }
    }

    internal void DetonateNova(GameEngine game, Nova nova)
    {
        nova.Detonated = true;
        nova.Alive = false;
        int asteroidCount = game.Asteroids.Count;

        for (int i = 0; i < asteroidCount; i++)
        {
            Asteroid asteroid = game.Asteroids[i];

            if (!asteroid.Alive)
            {
                continue;
            }

            if (asteroid.ExitsArena)
            {
                asteroid.Alive = false;
                game.AsteroidBreakup(asteroid.Position, 16, 0xffe8c17a);
                continue;
            }

            asteroid.Steel = false;
            asteroid.HitPoints = 1;
            game.HitAsteroid(asteroid);
        }

        for (int i = 0; i < game.Fighters.Count; i++)
        {
            if (game.Fighters[i].Alive)
            {
                game.DestroyFighter(game.Fighters[i]);
            }
        }

        for (int i = 0; i < game.Mines.Count; i++)
        {
            if (game.Mines[i].Alive)
            {
                game.DestroyMine(game.Mines[i]);
            }
        }

        game.BossInvulnerability = 0;

        for (int i = 0; i < game.Bosses.Count; i++)
        {
            if (game.Bosses[i].Alive)
            {
                game.DamageBoss(game.Bosses[i], game.Bosses[i].HitPoints, game.Bosses[i].Position);
            }
        }

        for (int i = 0; i < game.Shots.Count; i++)
        {
            if (game.Shots[i].Enemy)
            {
                game.Shots[i].Alive = false;
            }
        }

        game.SpawnShockwave(nova.Position, 1.45, 0xffffe8a0, 1250);
        game.Explosion(nova.Position, 80, 0xffffffff);
        game.TriggerScreenShake(1, 16);
        game.Audio.Play(SoundCue.ShipBlast);
        game.Audio.Play(SoundCue.Nova);
        game.Audio.Play(SoundCue.SupernovaDetonation);
        game.ShowBanner("SUPERNOVA", 2.2);
    }

    internal void NeutralizeNova(GameEngine game, Nova nova)
    {
        nova.Detonated = true;
        nova.Alive = false;
        game.AddScore(500);
        game.Spark(nova.Position, 0xffa7efff, 16);
        game.SpawnShockwave(nova.Position, .42, 0xffa7efff, 68);
        game.ShowBanner("NOVA NEUTRALIZED", 1.8);
        game.Audio.Play(SoundCue.NovaHit);
        game.Audio.Play(SoundCue.Explosion, .9);
    }

    private static string PowerupAnnouncementText(PowerupKind power)
    {
        return power switch
        {
            PowerupKind.Shields => "SHIELD ENERGY RESTORED",
            _ => $"{PowerupName(power)} ACQUIRED"
        };
    }

    private static string PowerupName(PowerupKind power)
    {
        return power switch
        {
            PowerupKind.AirBrakes => "AIR BRAKES",
            PowerupKind.Luck => "LUCK",
            PowerupKind.TripleFire => "TRIPLE FIRE",
            PowerupKind.RiftVolley => "RIFT VOLLEY",
            PowerupKind.LongRange => "LONG RANGE",
            PowerupKind.LaserShots => "LASER SHOTS",
            PowerupKind.DoubleShotSize => "DOUBLE SHOT SIZE",
            PowerupKind.ReflectionShield => "REFLECTION SHIELD",
            PowerupKind.Freeze => "TIME FREEZE",
            PowerupKind.RicochetArena => "RICOCHET ARENA",
            PowerupKind.GiantShip => "GIANT SHIP",
            _ => "UPGRADE"
        };
    }

    private static bool CanAwardPowerup(GameEngine game, PowerupKind power)
    {
        return power switch
        {
            PowerupKind.AirBrakes => !game.AirBrakesActive,
            PowerupKind.Luck => !game.LuckActive,
            PowerupKind.TripleFire => !game.TripleFireActive,
            PowerupKind.RiftVolley => !game.RiftVolleyActive,
            PowerupKind.LongRange => !game.LongRangeActive,
            PowerupKind.LaserShots => !game.LaserShotsActive,
            PowerupKind.DoubleShotSize => !game.DoubleShotSizeActive,
            PowerupKind.Shields => game.Player.Shield < 100,
            PowerupKind.ReflectionShield => !game.ReflectionShieldActive,
            PowerupKind.GiantShip => !game.Player.Giant,
            _ => false
        };
    }

    private static bool HasEveryEquipablePowerup(GameEngine game)
    {
        return game.AirBrakesActive &&
               game.LuckActive &&
               game.TripleFireActive &&
               game.RiftVolleyActive &&
               game.LongRangeActive &&
               game.LaserShotsActive &&
               game.DoubleShotSizeActive &&
               game.Player.Shield >= 100 &&
               game.ReflectionShieldActive &&
               game.Player.Giant;
    }

    private static bool IsTemporaryUpgrade(PowerupKind power)
    {
        return power is PowerupKind.AirBrakes or PowerupKind.Luck or PowerupKind.TripleFire or PowerupKind.RiftVolley
            or PowerupKind.LongRange or PowerupKind.LaserShots or PowerupKind.DoubleShotSize
            or PowerupKind.ReflectionShield or PowerupKind.RicochetArena or PowerupKind.GiantShip;
    }

    private static void DeactivateTemporaryUpgrade(GameEngine game, PowerupKind power)
    {
        switch (power)
        {
            case PowerupKind.AirBrakes:
                game.AirBrakesActive = false;
                break;

            case PowerupKind.Luck:
                game.LuckActive = false;
                break;

            case PowerupKind.TripleFire:
                game.TripleFireActive = false;
                break;

            case PowerupKind.RiftVolley:
                game.RiftVolleyActive = false;
                break;

            case PowerupKind.LongRange:
                game.LongRangeActive = false;
                break;

            case PowerupKind.LaserShots:
                game.LaserShotsActive = false;
                break;

            case PowerupKind.DoubleShotSize:
                game.DoubleShotSizeActive = false;
                break;

            case PowerupKind.ReflectionShield:
                game.ReflectionShieldActive = false;
                break;

            case PowerupKind.RicochetArena:
                game.RicochetArenaActive = false;
                break;

            case PowerupKind.GiantShip:
                game.Player.SetGiant(false);
                break;

            case PowerupKind.Shields:
            case PowerupKind.Freeze:
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(power), power, null);
        }
    }

    private static void SmartBomb(GameEngine game)
    {
        // Match a supernova: process only the original asteroids, so every
        // surviving rock fractures once and newly created fragments remain.
        int asteroidCount = game.Asteroids.Count;

        for (int i = 0; i < asteroidCount; i++)
        {
            Asteroid asteroid = game.Asteroids[i];

            if (!asteroid.Alive)
            {
                continue;
            }

            if (asteroid.ExitsArena)
            {
                asteroid.Alive = false;
                game.AsteroidBreakup(asteroid.Position, 16, 0xffe8c17a);
                continue;
            }

            asteroid.Steel = false;
            asteroid.HitPoints = 1;
            game.HitAsteroid(asteroid);
        }

        foreach (Fighter fighter in game.Fighters.Where(f => f.Alive).ToArray())
        {
            game.DestroyFighter(fighter);
        }

        foreach (HomingMine mine in game.Mines.Where(m => m.Alive).ToArray())
        {
            game.DestroyMine(mine);
        }

        game.BossInvulnerability = 0;

        foreach (AlienBoss boss in game.Bosses.Where(b => b.Alive).ToArray())
        {
            game.DamageBoss(boss, boss.HitPoints, boss.Position);
        }

        foreach (Shot shot in game.Shots.Where(shot => shot.Enemy))
        {
            shot.Alive = false;
        }

        game.SpawnShockwave(game.Player.Position, 1.45, 0xffffe8a0, 1250);
        game.Explosion(game.Player.Position, 80, 0xffffffff);
        game.TriggerScreenShake(1, 16);
        game.Audio.Play(SoundCue.ShipBlast);
        game.Audio.Play(SoundCue.Nova);
        game.Audio.Play(SoundCue.SupernovaDetonation);
    }
}
