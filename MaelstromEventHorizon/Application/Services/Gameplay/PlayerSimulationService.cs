using System.Windows.Input;
using MaelstromEventHorizon.Domain.Effects;
using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Domain.Math;

namespace MaelstromEventHorizon.Application.Services.Gameplay;

internal sealed class PlayerSimulationService
{
    private readonly List<Shot> splittingSludge = [];
    private readonly List<(V2 Position, V2 Velocity, double Lifetime, double Radius, int Damage, int PowerLevel)>
        riftShots = [];

    internal void TickTimers(GameEngine game, double dt)
    {
        game.FireCooldown -= dt;
        game.BannerTime -= dt;
        bool bossCountdownWasActive = game.BossCountdown > 0;
        game.BossCountdown = Math.Max(0, game.BossCountdown - dt);
        game.BossInvulnerability = Math.Max(0, game.BossInvulnerability - dt);

        if (bossCountdownWasActive && game.BossCountdown <= 0)
        {
            game.BossInvulnerability = 2;
        }

        game.LastPowerupTime -= dt;
        game.FreezeTime -= dt;
        game.Player.Invulnerable -= dt;
        game.Player.SpawnShieldTime -= dt;
        game.ThreatRetreatTime = Math.Max(0, game.ThreatRetreatTime - dt);
        game.ShieldImpactTime = Math.Max(0, game.ShieldImpactTime - dt);

        if (game.RespawnTimer > 0)
        {
            game.RespawnTimer = Math.Max(0, game.RespawnTimer - dt);

            if (game.RespawnTimer <= 0)
            {
                game.RespawnPlayer();
            }
        }

        game.ScreenShakeTime = Math.Max(0, game.ScreenShakeTime - dt);

        if (game.IsBonusStage)
        {
            game.BonusTravelTime += dt;
        }

        game.UpdateLevelBonus(dt);
    }

    internal void UpdatePlayer(GameEngine game, double dt)
    {
        double turn = 0;

        if (Keyboard.IsKeyDown(game.Bindings[GameAction.TurnLeft]))
        {
            turn -= 1;
        }

        if (Keyboard.IsKeyDown(game.Bindings[GameAction.TurnRight]))
        {
            turn += 1;
        }

        double targetTurnVelocity = turn * 3.48;
        game.TurnVelocity += (targetTurnVelocity - game.TurnVelocity) * Math.Min(1, dt * 12);
        game.Player.Angle += game.TurnVelocity * dt;
        bool wasShielding = game.Player.Shielding;
        game.Player.Thrusting = Keyboard.IsKeyDown(game.Bindings[GameAction.Thrust]);
        bool shieldHeld = !game.IsBonusStage && Keyboard.IsKeyDown(game.Bindings[GameAction.Shield]);

        if (shieldHeld && game.Player.Shield > 0)
        {
            game.ShieldReleaseTimer = GameEngine.ShieldReleaseDelay;
        }
        else
        {
            game.ShieldReleaseTimer = Math.Max(0, game.ShieldReleaseTimer - dt);
        }

        if (game.IsBonusStage)
        {
            game.ShieldReleaseTimer = 0;
        }

        game.Player.Shielding = game is { IsBonusStage: false, Player.Shield: > 0 } &&
                                (shieldHeld || game.ShieldReleaseTimer > 0);

        if (game.Player.Thrusting)
        {
            game.ThrustRamp = Math.Min(1, game.ThrustRamp + dt * 2.4);
            V2 facing = V2.FromAngle(game.Player.Angle);
            double acceleration = 493 + game.ThrustRamp * 195.5;
            game.Player.Velocity += facing * (acceleration * dt);
            game.EmitThrust();
            SetThrustSound(game);
        }
        else
        {
            game.ThrustRamp = Math.Max(0, game.ThrustRamp - dt * 1.8);
            game.Audio.SetThrustIntensity(0);
        }

        if (game.AirBrakesActive && !game.Player.Thrusting)
        {
            game.Player.Velocity *= Math.Pow(.08, dt);
        }
        else
        {
            game.Player.Velocity *= Math.Pow(.99965, dt * 60);
        }

        if (game.Player.Shielding)
        {
            game.Player.Shield = Math.Max(0, game.Player.Shield - 11 * dt);
        }

        UpdateShieldHum(game, wasShielding, dt);
        game.ApplyPlayerGravity(dt);
        const double maxSpeed = GameEngine.PlayerMaxSpeed;

        if (game.Player.Velocity.Length > maxSpeed)
        {
            game.Player.Velocity = game.Player.Velocity.Normalized * maxSpeed;
        }

        game.Player.Position = game.MoveBody(game.Player, game.Player.Position + game.Player.Velocity * dt);
    }

    internal void UpdateDemoPlayer(GameEngine game, double dt)
    {
        Body? target = FindDemoTarget(game);

        V2 targetDelta = target is null
            ? V2.FromAngle(game.Player.Angle)
            : game.ArenaDelta(game.Player.Position, target.Position);

        bool combatTarget = target is Asteroid or Fighter or GravityVortex;

        if (combatTarget && target is not null)
        {
            double lead = Math.Min(.7, targetDelta.Length / GameEngine.PlayerShotSpeed);
            targetDelta += target.Velocity * lead;
        }

        double desiredAngle = Math.Atan2(targetDelta.Y, targetDelta.X);

        double angleError = Math.Atan2(
            Math.Sin(desiredAngle - game.Player.Angle), Math.Cos(desiredAngle - game.Player.Angle));

        double targetTurnVelocity = Math.Clamp(angleError * 5.5, -3.75, 3.75);
        game.TurnVelocity += (targetTurnVelocity - game.TurnVelocity) * Math.Min(1, dt * 9);
        game.Player.Angle += game.TurnVelocity * dt;
        bool wasShielding = game.Player.Shielding;
        double targetDistance = targetDelta.Length;

        game.Player.Thrusting = target is Pickup
            ? targetDistance > 34 && game.Player.Velocity.Length < 325
            : target is not null && targetDistance > 285 && game.Player.Velocity.Length < 290;

        if (game.Player.Thrusting)
        {
            game.ThrustRamp = Math.Min(1, game.ThrustRamp + dt * 2.4);
            double acceleration = 493 + game.ThrustRamp * 195.5;
            game.Player.Velocity += V2.FromAngle(game.Player.Angle) * (acceleration * dt);
            game.EmitThrust();
            SetThrustSound(game);
        }
        else
        {
            game.ThrustRamp = Math.Max(0, game.ThrustRamp - dt * 1.8);
            game.Audio.SetThrustIntensity(0);
        }

        bool shieldWanted = HasNearbyThreat(game);

        if (shieldWanted && game.Player.Shield > 0)
        {
            game.ShieldReleaseTimer = GameEngine.ShieldReleaseDelay;
        }
        else
        {
            game.ShieldReleaseTimer = Math.Max(0, game.ShieldReleaseTimer - dt);
        }

        game.Player.Shielding = game.Player.Shield > 0 && (shieldWanted || game.ShieldReleaseTimer > 0);

        if (game.Player.Shielding)
        {
            game.Player.Shield = Math.Max(0, game.Player.Shield - 11 * dt);
        }

        UpdateShieldHum(game, wasShielding, dt);
        game.DemoFireCooldown -= dt;
        bool weaponReady = game.FireCooldown <= 0;

        if (combatTarget &&
            Math.Abs(angleError) < .11 &&
            targetDistance < 690 &&
            game.DemoFireCooldown <= 0 &&
            weaponReady)
        {
            FirePlayer(game);
            game.DemoFireCooldown = .19;
        }

        game.ApplyPlayerGravity(dt);
        game.Player.Velocity *= Math.Pow(.9988, dt * 60);

        if (game.Player.Velocity.Length > 340)
        {
            game.Player.Velocity = game.Player.Velocity.Normalized * 340;
        }

        game.Player.Position = game.MoveBody(game.Player, game.Player.Position + game.Player.Velocity * dt);
    }

    internal void UpdateDemoScript(GameEngine game)
    {
        if (game.DemoStage == 0)
        {
            if (!game.DemoPowerupCollected)
            {
                if (!HasCanister(game))
                {
                    game.Pickups.Add(new Pickup(game.Wrap(
                        game.Player.Position + V2.FromAngle(game.Player.Angle) * 230), V2.Zero, PickupKind.Canister));
                }

                return;
            }

            game.DemoStage = 1;
            game.FighterSpawnedThisWave = true;
            V2 fighterPosition = game.Wrap(game.Player.Position + new V2(390, 115));
            game.Fighters.Add(new Fighter(fighterPosition, new V2(-24, 18), FighterKind.Raider) { FireDelay = 3.4 });
            game.ShowBanner("AUTOPILOT TARGET: RAIDER", 1.8);
            game.Audio.Play(SoundCue.EnemyWarning, .62);
            return;
        }

        if (game is { DemoStage: 1, DemoEnemyDestroyed: true })
        {
            game.DemoStage = 2;
            SpawnDemoBlackHole(game);
            return;
        }

        if (game.DemoStage != 2)
        {
            return;
        }

        if (game.DemoBlackHoleDestroyed)
        {
            game.DemoStage = 3;
            game.ShowBanner("AUTOPILOT COMBAT PATROL", 1.8);
        }
        else if (!HasVortex(game))
        {
            SpawnDemoBlackHole(game);
        }
    }

    internal void FirePlayer(GameEngine game)
    {
        V2 facing = V2.FromAngle(game.Player.Angle);
        double range = game.LongRangeActive ? 1.45 : 1;

        Add(0);

        if (game.TripleFireActive)
        {
            Add(-.17, !game.RiftVolleyActive);
            Add(.17, !game.RiftVolleyActive);
        }

        game.FireCooldown = 0;
        game.Player.Velocity -= facing * .8;
        game.Audio.Play(SoundCue.Fire, .58);
        return;

        void Add(double offset, bool createRiftShots = true)
        {
            V2 direction = V2.FromAngle(game.Player.Angle + offset);

            Shot shot = game.SpawnShot(
                game.Player.Position + direction * (22 * game.Player.VisualScale),
                game.Player.Velocity * .231 + direction * GameEngine.PlayerShotSpeed, false, .82 * range);

            shot.Radius = (game.Player.Giant ? 7.42 : 4.945) * (game.DoubleShotSizeActive ? 2 : 1);
            shot.Damage = 1;
            shot.Laser = game.LaserShotsActive;
            shot.PowerLevel = 0;
            shot.RiftDelay = game.RiftVolleyActive && createRiftShots ? .18 : -1;
        }
    }

    internal void UpdateWorld(GameEngine game, double dt)
    {
        if (game.FreezeTime > 0)
        {
            UpdateShots(game, dt, true);
            UpdateVisualEffects(game, dt);
            return;
        }

        foreach (Asteroid asteroid in game.Asteroids)
        {
            asteroid.Age += dt;
            asteroid.Angle += asteroid.Spin * dt;

            if (asteroid.ExitsArena)
            {
                if (Math.Abs(asteroid.BonusCurve) > .001)
                {
                    asteroid.Velocity = game.Rotate(asteroid.Velocity, asteroid.BonusCurve * dt);
                }

                asteroid.Position += asteroid.Velocity * dt;
                double margin = asteroid.Radius * 1.6;

                bool inside = asteroid.Position.X >= -margin * .15 &&
                              asteroid.Position.X <= GameEngine.Width + margin * .15 &&
                              asteroid.Position.Y >= -margin * .15 &&
                              asteroid.Position.Y <= GameEngine.Height + margin * .15;

                if (inside)
                {
                    asteroid.EnteredArena = true;
                }

                bool outside = asteroid.Position.X < -margin ||
                               asteroid.Position.X > GameEngine.Width + margin ||
                               asteroid.Position.Y < -margin ||
                               asteroid.Position.Y > GameEngine.Height + margin;

                if (asteroid.EnteredArena && outside)
                {
                    game.CompleteBonusAsteroid(asteroid);
                }
            }
            else
            {
                game.ApplyGravity(asteroid, dt);
                asteroid.Position = game.MoveBody(asteroid, asteroid.Position + asteroid.Velocity * dt);
            }
        }

        foreach (Fighter fighter in game.Fighters)
        {
            fighter.Age += dt;
            V2 toShip = game.ArenaDelta(fighter.Position, game.Player.Position);
            V2 tangent = new(-toShip.Y, toShip.X);
            bool retreating = game.PlayerRespawning || game.ThreatRetreatTime > 0;
            V2 pursuit = retreating ? -toShip.Normalized : toShip.Normalized;
            double eliteScale = fighter.Elite ? 1.18 : 1;

            (double pursuitSpeed, double tangentSpeed, double weaveFrequency) = fighter.Kind switch
            {
                FighterKind.Wisp => (56, 112, 3.8),
                FighterKind.Bulwark => (42, 24, .9),
                FighterKind.Lancer => (76 + 64 * Math.Max(0, Math.Sin(fighter.Age * 1.55)), 34, 2.15),
                FighterKind.Interceptor => (68, 38, 2.8),
                _ => (72, 68, 1.5)
            };

            double weave = Math.Sin(fighter.Age * weaveFrequency);
            V2 desired = pursuit * pursuitSpeed * eliteScale + tangent.Normalized * weave * tangentSpeed * eliteScale;
            desired += AsteroidAvoidance(game, fighter, desired);
            fighter.Velocity += (desired - fighter.Velocity) * Math.Min(1, dt * 1.15);
            const double enemyShotSpeed = 335;

            V2 predictedAim = game.PredictAim(
                fighter.Position, game.Player.Position, game.Player.Velocity, enemyShotSpeed);

            double desiredAngle = Math.Atan2(predictedAim.Y, predictedAim.X);

            double angleError = Math.Atan2(
                Math.Sin(desiredAngle - fighter.Angle), Math.Cos(desiredAngle - fighter.Angle));

            fighter.Angle += Math.Clamp(angleError, -1.74 * dt, 1.74 * dt);
            fighter.Position = game.MoveBody(fighter, fighter.Position + fighter.Velocity * dt);
            fighter.FireDelay -= dt;

            if (retreating || !(fighter.FireDelay <= 0) || !(toShip.Length < 720) || !(Math.Abs(angleError) < .1))
            {
                continue;
            }

            V2 direction = V2.FromAngle(fighter.Angle);
            FireFighterPattern(game, fighter, direction, enemyShotSpeed);
            fighter.FireDelay = FighterFireInterval(game, fighter);
            game.Audio.Play(SoundCue.EnemyFire, .55);
        }

        game.UpdateBosses(dt);

        foreach (HomingMine mine in game.Mines)
        {
            mine.Age += dt;
            V2 delta = game.ArenaDelta(mine.Position, game.Player.Position);
            mine.Velocity += delta.Normalized * (105 * dt);

            if (mine.Velocity.Length > 220)
            {
                mine.Velocity = mine.Velocity.Normalized * 220;
            }

            mine.Angle += dt * 4.5;
            mine.Position = game.MoveBody(mine, mine.Position + mine.Velocity * dt);
        }

        foreach (GravityVortex vortex in game.Vortices)
        {
            vortex.Age += dt;
            vortex.Angle -= dt * 1.8;

            if (vortex.Age >= vortex.Lifetime)
            {
                vortex.Alive = false;
            }
        }

        foreach (Nova nova in game.Novas)
        {
            nova.Age += dt;
            nova.Angle += dt * (1 + nova.Age);

            if (nova is { Detonated: false, Age: >= Nova.Fuse })
            {
                game.DetonateNova(nova);
            }
        }

        foreach (Pickup pickup in game.Pickups)
        {
            pickup.Age += dt;
            pickup.Angle += dt * (pickup.Kind == PickupKind.RescueShip ? 4.6 : 1.7);
            V2 nextPosition = pickup.Position + pickup.Velocity * dt;
            pickup.Position = game.MoveBody(pickup, nextPosition, pickup.Kind != PickupKind.RescueShip);

            if (pickup.Age >= pickup.Lifetime)
            {
                pickup.Alive = false;
            }
        }

        foreach (Comet comet in game.Comets)
        {
            comet.Age += dt;
            comet.Position = game.MoveBody(comet, comet.Position + comet.Velocity * dt);
            comet.Angle = Math.Atan2(comet.Velocity.Y, comet.Velocity.X);

            if (comet.Age >= comet.Lifetime)
            {
                comet.Alive = false;
            }

            if (!(game.Random.NextDouble() < Math.Min(1, dt * 70)))
            {
                continue;
            }

            V2 tail = -comet.Velocity.Normalized;

            game.SpawnParticle(
                comet.Position + tail * 16 + game.RandomDirection() * 6,
                tail * game.Random.Next(90, 250) + game.RandomDirection() * 24,
                .35 + game.Random.NextDouble() * .45, game.Random.Next(3) == 0 ? 0xffffffff : comet.Tint,
                2 + game.Random.NextDouble() * 5);
        }

        UpdateShots(game, dt, false);
        UpdateVisualEffects(game, dt);
        game.UpdateShipDebris(dt);
    }

    private static bool HasCanister(GameEngine game)
    {
        for (int i = 0; i < game.Pickups.Count; i++)
        {
            if (game.Pickups[i] is { Alive: true, Kind: PickupKind.Canister })
            {
                return true;
            }
        }

        return false;
    }

    private static void UpdateShieldHum(GameEngine game, bool wasShielding, double dt)
    {
        if (!game.Player.Shielding)
        {
            game.ShieldHumTimer = 0;
            return;
        }

        game.ShieldHumTimer -= dt;

        if (wasShielding && !(game.ShieldHumTimer <= 0))
        {
            return;
        }

        game.Audio.Play(SoundCue.Shield);
        game.Audio.Play(SoundCue.Shield, .92);
        game.ShieldHumTimer = 2.25;
    }

    private static bool HasVortex(GameEngine game)
    {
        return game.Vortices.Any(t => t.Alive);
    }

    private static Body? FindDemoTarget(GameEngine game)
    {
        switch (game.DemoStage)
        {
            case 0:
            {
                for (int i = 0; i < game.Pickups.Count; i++)
                {
                    if (game.Pickups[i] is { Alive: true, Kind: PickupKind.Canister } pickup)
                    {
                        return pickup;
                    }
                }

                break;
            }
            case 1:
            {
                for (int i = 0; i < game.Fighters.Count; i++)
                {
                    if (game.Fighters[i].Alive)
                    {
                        return game.Fighters[i];
                    }
                }

                break;
            }
            case 2:
            {
                for (int i = 0; i < game.Vortices.Count; i++)
                {
                    if (game.Vortices[i].Alive)
                    {
                        return game.Vortices[i];
                    }
                }

                break;
            }
        }

        Asteroid? nearest = null;
        double distance = double.MaxValue;

        for (int i = 0; i < game.Asteroids.Count; i++)
        {
            if (!game.Asteroids[i].Alive)
            {
                continue;
            }

            double candidate = game.ArenaDelta(game.Player.Position, game.Asteroids[i].Position).LengthSquared;

            if (!(candidate < distance))
            {
                continue;
            }

            distance = candidate;
            nearest = game.Asteroids[i];
        }

        return nearest;
    }

    private static bool HasNearbyThreat(GameEngine game)
    {
        for (int i = 0; i < game.Shots.Count; i++)
        {
            if (game.Shots[i] is { Alive: true, Enemy: true } shot &&
                game.ArenaDelta(game.Player.Position, shot.Position).LengthSquared < 21_025)
            {
                return true;
            }
        }

        foreach (Asteroid asteroid in game.Asteroids)
        {
            if (asteroid.Alive && game.ArenaDelta(game.Player.Position, asteroid.Position).LengthSquared < 8_464)
            {
                return true;
            }
        }

        return false;
    }

    private static void SetThrustSound(GameEngine game)
    {
        double speed = Math.Clamp(game.Player.Velocity.Length / 650, 0, 1);
        game.Audio.SetThrustIntensity(.38 + speed * .35);
    }

    private static void SpawnDemoBlackHole(GameEngine game)
    {
        game.BlackHoleSpawned = true;
        V2 position = game.Wrap(game.Player.Position + new V2(355, -125));
        game.Vortices.Add(new GravityVortex(position) { Lifetime = 20 });
        game.ShowBanner("AUTOPILOT TARGET: BLACK HOLE", 1.8);
    }

    private static V2 AsteroidAvoidance(GameEngine game, Fighter fighter, V2 desired)
    {
        V2 travelDirection = desired.Normalized;

        if (travelDirection.Length <= 0)
        {
            return V2.Zero;
        }

        V2 avoidance = V2.Zero;

        foreach (Asteroid asteroid in game.Asteroids)
        {
            if (!asteroid.Alive)
            {
                continue;
            }

            V2 toAsteroid = game.ArenaDelta(fighter.Position, asteroid.Position);
            double distance = toAsteroid.Length;
            double clearance = fighter.Radius + asteroid.Radius + 30;
            double lookAhead = clearance + 175;

            if (distance <= 0 || distance >= lookAhead)
            {
                continue;
            }

            V2 asteroidDirection = toAsteroid / distance;
            double proximity = 1 - distance / lookAhead;

            double ahead = Math.Max(
                0, asteroidDirection.X * travelDirection.X + asteroidDirection.Y * travelDirection.Y);

            V2 away = -asteroidDirection;

            V2 around = travelDirection.X * toAsteroid.Y - travelDirection.Y * toAsteroid.X >= 0
                ? new V2(asteroidDirection.Y, -asteroidDirection.X)
                : new V2(-asteroidDirection.Y, asteroidDirection.X);

            double force = fighter.Kind switch
            {
                FighterKind.Wisp => 76,
                FighterKind.Bulwark => 115,
                FighterKind.Lancer => 92,
                FighterKind.Interceptor => 62,
                _ => 82
            } * (fighter.Elite ? 1.16 : 1) * proximity;

            avoidance += away * force + around * (force * ahead * 1.8);
        }

        return avoidance;
    }

    private static void FireFighterPattern(GameEngine game, Fighter fighter, V2 direction, double baseSpeed)
    {
        switch (fighter.Kind)
        {
            case FighterKind.Wisp:
                SpawnEnemyShot(game, fighter, direction, baseSpeed * .93, -.20, 1);
                SpawnEnemyShot(game, fighter, direction, baseSpeed, 0, 1);
                SpawnEnemyShot(game, fighter, direction, baseSpeed * .93, .20, 1);
                break;

            case FighterKind.Bulwark:
                SpawnEnemyShot(game, fighter, direction, baseSpeed * .79, -.27, 2);
                SpawnEnemyShot(game, fighter, direction, baseSpeed * .82, 0, 2);
                SpawnEnemyShot(game, fighter, direction, baseSpeed * .79, .27, 2);
                break;

            case FighterKind.Lancer:
                SpawnEnemyShot(game, fighter, direction, baseSpeed * 1.28, -.075, 1);
                SpawnEnemyShot(game, fighter, direction, baseSpeed * 1.28, .075, 1);
                break;

            case FighterKind.Interceptor:
                SpawnEnemyShot(game, fighter, direction, baseSpeed, (game.Random.NextDouble() * 2 - 1) * .23, 1);
                break;

            case FighterKind.Raider:
            default:
                SpawnEnemyShot(game, fighter, direction, baseSpeed, (game.Random.NextDouble() * 2 - 1) * .32, 1);
                break;
        }
    }

    private static void SpawnEnemyShot(
        GameEngine game, Fighter fighter, V2 direction, double speed, double spread, int damage)
    {
        V2 shotDirection = game.Rotate(direction, spread);

        Shot shot = game.SpawnShot(
            fighter.Position + shotDirection * (fighter.Radius + 5), shotDirection * speed, true, 2.35);

        shot.Damage = damage;
    }

    private static double FighterFireInterval(GameEngine game, Fighter fighter)
    {
        double interval = fighter.Kind switch
        {
            FighterKind.Wisp => 1.95 + game.Random.NextDouble() * .65,
            FighterKind.Bulwark => 3.05 + game.Random.NextDouble() * .9,
            FighterKind.Lancer => 1.55 + game.Random.NextDouble() * .55,
            FighterKind.Interceptor => 1.2 + game.Random.NextDouble() * .65,
            _ => 1.85 + game.Random.NextDouble() * .9
        };

        return interval * (fighter.Elite ? .78 : 1);
    }

    private void UpdateShots(GameEngine game, double dt, bool playerShotsOnly)
    {
        splittingSludge.Clear();
        riftShots.Clear();

        foreach (Shot shot in game.Shots)
        {
            if (playerShotsOnly && shot.Enemy)
            {
                continue;
            }

            shot.Age += dt;
            shot.Angle += dt * (shot.Enemy ? -5.4 : 6.8);
            V2 nextPosition = shot.Position + shot.Velocity * dt;

            if (shot.BossShot)
            {
                shot.Position = nextPosition;

                if (nextPosition.X < -shot.Radius ||
                    nextPosition.X > GameEngine.Width + shot.Radius ||
                    nextPosition.Y < -shot.Radius ||
                    nextPosition.Y > GameEngine.Height + shot.Radius)
                {
                    shot.Alive = false;
                    continue;
                }
            }
            else
            {
                shot.Position = game.MoveBody(shot, nextPosition);
            }

            if (shot.Age >= shot.Lifetime)
            {
                shot.Alive = false;
            }
            else if (shot is { Sludge: true, SplitAge: > 0 } && shot.Age >= shot.SplitAge)
            {
                splittingSludge.Add(shot);
            }

            if (shot is not { Alive: true, Enemy: false, RiftDelay: > 0 } || !(shot.Age >= shot.RiftDelay))
            {
                continue;
            }

            shot.RiftDelay = -1;
            V2 direction = shot.Velocity.Normalized;
            V2 offset = new V2(-direction.Y, direction.X) * 18;
            double remainingLifetime = Math.Max(.12, shot.Lifetime - shot.Age);

            riftShots.Add((shot.Position - direction * 46 - offset, shot.Velocity, remainingLifetime,
                shot.Radius, shot.Damage, Math.Max(1, shot.PowerLevel)));

            riftShots.Add((shot.Position - direction * 46 + offset, shot.Velocity, remainingLifetime,
                shot.Radius, shot.Damage, Math.Max(1, shot.PowerLevel)));

            game.SpawnShockwave(shot.Position - direction * 46 - offset, .18, 0xffa774ff, 28);
            game.SpawnShockwave(shot.Position - direction * 46 + offset, .18, 0xffa774ff, 28);
        }

        foreach (Shot glob in splittingSludge)
        {
            game.SplitSludgeGlob(glob);
        }

        foreach ((V2 position, V2 velocity, double lifetime, double radius, int damage, int powerLevel) in riftShots)
        {
            Shot riftShot = game.SpawnShot(position, velocity, false, lifetime);
            riftShot.Radius = radius;
            riftShot.Damage = damage;
            riftShot.PowerLevel = powerLevel;
        }
    }

    private static void UpdateVisualEffects(GameEngine game, double dt)
    {
        double drag = game.Particles.Count == 0 ? 1 : Math.Pow(.96, dt * 60);
        bool ricochet = game.RicochetArenaActive;

        foreach (Particle particle in game.Particles)
        {
            particle.Age += dt;
            V2 next = particle.Position + particle.Velocity * dt;
            particle.Position = ricochet ? game.MoveBody(particle, next, false) : next;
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
    }
}
