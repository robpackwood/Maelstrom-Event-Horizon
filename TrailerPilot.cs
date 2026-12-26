#if TOOLS
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Domain.Math;

namespace EventHorizon;

// Only the editor's trailer director installs this pilot. The real simulation
// moves the ship and handles shots, impacts, upgrades, shields and engine trails.
internal sealed class TrailerPilot
{
    private static TrailerPilot? current;
    private Key? thrust;
    private Key? shield;
    private Body? target;
    private double nextShot;

    internal Body? Focus { get; set; }
    internal double FireInterval { get; set; } = .17;
    internal static bool Active => current != null;
    internal static bool? IsKeyDown(Key key) =>
        current == null ? null : key == current.thrust || key == current.shield;
    internal static void Release() => current = null;

    internal void Step(GameEngine g, double t, double dt)
    {
        current = this;
        thrust = shield = null;
        if (g.Mode != GameMode.Playing || g.BossCountdownActive || g.PlayerRespawning) return;
        var ship = g.Player;
        ship.Invulnerable = Math.Max(ship.Invulnerable, .1);
        g.TurnVelocity = 0;
        double phase = t * 1.5 + g.Wave * .6;
        V2 aim;
        V2 velocity;
        if (g.IsBonusStage)
        {
            velocity = Dodge(g, t);
            aim = g.BonusStageVariant switch
            {
                BonusStageKind.SlalomGates => new V2(240, velocity.Y),
                BonusStageKind.DiagonalStorm => new V2(175, -110) + velocity * .6,
                _ => velocity
            };
        }
        else
        {
            target = Focus is { Alive: true } ? Focus : SelectTarget(g);
            if (target != null)
            {
                var delta = target.Position - ship.Position;
                bool collect = Collectible(target);
                // Shots inherit part of the launcher's velocity. Lead moving
                // enemies with the same speed and inheritance as FirePlayer().
                var relative = target.Velocity - ship.Velocity * .231;
                aim = delta;
                for (int i = 0; i < 3; i++)
                    aim = delta + relative * Math.Min(1, aim.Length / GameEngine.PlayerShotSpeed);

                var direction = delta.Normalized;
                var side = new V2(-direction.Y, direction.X);
                double approach = delta.Length - (target is AlienBoss ? 300 : 205);
                velocity = collect
                    ? Limit(delta * 4 + target.Velocity, 330)
                    : direction * Math.Clamp(approach * 1.45, -165, 235) + side * (170 * Math.Sin(phase));
            }
            else
            {
                velocity = new V2(210 * Math.Cos(phase * .7), 135 * Math.Sin(phase));
                aim = velocity;
            }

            Avoid(g.Asteroids);
            Avoid(g.Mines);
            Avoid(g.Bosses);
            Avoid(g.Vortices);
            Avoid(g.Shots);
        }

        // Keep both ends of the encounter visible. Brake before the HUD and
        // change course continuously instead of resetting the ship at an edge.
        var projected = ship.Position + ship.Velocity * .35;
        velocity += new V2(Math.Clamp(projected.X, 130, 1150) - projected.X,
            Math.Clamp(projected.Y, 104, 616) - projected.Y) * 4;
        velocity = Limit(velocity, 355);
        double turn = SignedAngle(aim, ship.Angle);
        ship.Angle += Math.Clamp(turn * 11, -4.5, 4.5) * dt;
        bool burn = Math.Abs(turn) < 1.15 && (Math.Sin(t * 6 + .3) > -.25 || velocity.Length > 240);
        if (burn) thrust = g.Bindings[GameAction.Thrust];

        if (!g.IsBonusStage && target != null && !Collectible(target) &&
            double.IsFinite(FireInterval) && t >= nextShot && g.FireCooldown <= 0 &&
            Math.Abs(turn) < .085 + Math.Atan2(target.Radius, aim.Length))
        {
            g.FirePlayer();
            nextShot = t + FireInterval;
        }

        // The engine applies thrust after this step. Compensate in the steering
        // calculation so a long burn can still follow a curved camera path.
        ship.Velocity += Limit((velocity - ship.Velocity) * 7, 1150) * dt;
        if (burn)
            ship.Velocity -= V2.FromAngle(ship.Angle) * ((493 + 195.5 * g.ThrustRamp) * dt);

        void Avoid<T>(List<T> threats) where T : Body
        {
            foreach (var threat in threats)
            {
                if (!threat.Alive || threat is Shot { Enemy: false }) continue;
                V2 diff = threat.Position - ship.Position + (threat.Velocity - ship.Velocity) * .22;
                double gap = diff.Length - ship.Radius - threat.Radius;
                if (gap < 100) velocity -= diff.Normalized * Math.Min(300, (100 - gap) * 2.8);
                if (gap < 40 && !g.ReflectionShieldActive) shield = g.Bindings[GameAction.Shield];
            }
        }
    }

    private Body? SelectTarget(GameEngine g)
    {
        Body? chosen = null;
        double best = double.PositiveInfinity;
        Score(g.Bosses, -750);
        Score(g.Pickups, -260);
        Score(g.Comets, -230);
        Score(g.Fighters, -150);
        Score(g.Mines, -130);
        Score(g.Novas, -115);
        Score(g.Vortices, -110);
        Score(g.Asteroids, 0);
        return chosen;

        void Score<T>(List<T> bodies, double priority) where T : Body
        {
            foreach (var body in bodies)
            {
                if (!body.Alive || body is Nova { Detonated: true }) continue;
                V2 delta = body.Position - g.Player.Position;
                double distance = delta.Length;
                double score = priority + distance + Math.Abs(SignedAngle(delta, g.Player.Angle)) * 90;
                if (body == target) score -= 150;
                if (body is Asteroid { Mega: true }) score -= 130;
                if (score >= best) continue;
                best = score;
                chosen = body;
            }
        }
    }

    private static V2 Dodge(GameEngine g, double t)
    {
        var ship = g.Player;
        // Probe several short flight paths to find open space between the
        // moving rocks. The bank of rocks in a slalom is considered as a unit.
        var goal = new V2(620 + Math.Sin(t * 1.42) * 175, 360 + Math.Sin(t * 1.89) * 138);
        if (g.BonusStageVariant == BonusStageKind.SlalomGates)
            goal = new V2(510 + Math.Sin(t * 1.55) * 94, GapHeight(g));
        V2 desired = Limit((goal - ship.Position) * 3, 290);
        V2 best = desired;
        double least = double.PositiveInfinity;
        for (int k = -1; k < 24; k++)
        {
            V2 candidate = k < 0 ? desired : V2.FromAngle(k * Math.PI / 12) * 260;
            double cost = (candidate - desired).LengthSquared +
                .18 * (candidate - ship.Velocity).LengthSquared;
            for (int i = 1; i <= 7 && cost < least; i++)
            {
                double ahead = i * .12;
                V2 projected = ship.Position + candidate * ahead +
                    (ship.Velocity - candidate) * Math.Min(.15, ahead);
                if (projected.X is < 95 or > 1185 || projected.Y is < 85 or > 635) cost += 1e5;
                foreach (var rock in g.Asteroids)
                {
                    var p = rock.Position + rock.Velocity * ahead;
                    double clearance = V2.Distance(p, projected) - rock.Radius - ship.Radius;
                    if (clearance < 36) cost += (36 - clearance) * (36 - clearance) * 850 / i;
                }
            }
            if (cost >= least) continue;
            least = cost;
            best = candidate;
        }
        return best;
    }

    private static double GapHeight(GameEngine g)
    {
        double x = g.Player.Position.X;
        double front = double.PositiveInfinity;
        foreach (var rock in g.Asteroids)
            if (rock.Position.X >= x - 50) front = Math.Min(front, rock.Position.X);
        double start = 0, width = 0, middle = 360;
        foreach (var y in g.Asteroids.Where(a => Math.Abs(a.Position.X - front) < 120)
            .Select(a => a.Position.Y + a.Velocity.Y * Math.Max(0, (a.Position.X - x) / Math.Max(1, -a.Velocity.X)))
            .Append(GameEngine.Height).Order())
        {
            if (y - start > width)
            {
                width = y - start;
                middle = start + width / 2;
            }
            start = y;
        }
        return middle;
    }

    private static bool Collectible(Body body) =>
        body is Pickup { Kind: not (PickupKind.Bonus or PickupKind.Multiplier) };

    private static V2 Limit(V2 v, double limit) => v.LengthSquared > limit * limit ? v.Normalized * limit : v;

    private static double SignedAngle(V2 direction, double currentAngle)
    {
        double delta = Math.Atan2(direction.Y, direction.X) - currentAngle;
        return Math.Atan2(Math.Sin(delta), Math.Cos(delta));
    }
}
#endif
