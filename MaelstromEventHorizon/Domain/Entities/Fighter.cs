using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Domain.Math;

namespace MaelstromEventHorizon.Domain.Entities;

internal sealed class Fighter(V2 position, V2 velocity, FighterKind kind, bool elite = false)
    : Body(position, velocity, RadiusFor(kind) * (elite ? 1.12 : 1))
{
    private static double RadiusFor(FighterKind kind) => kind switch
    {
        FighterKind.Raider => 27,
        FighterKind.Interceptor => 18,
        FighterKind.Wisp => 16,
        FighterKind.Bulwark => 31,
        FighterKind.Lancer => 20,
        _ => 20
    };

    public readonly FighterKind Kind = kind;
    public readonly bool Elite = elite;

    public double FireDelay = kind switch
    {
        FighterKind.Wisp => 1.25,
        FighterKind.Bulwark => 2.5,
        FighterKind.Lancer => 1.55,
        FighterKind.Interceptor => 1.45,
        _ => 2.1
    };

    public int HitPoints = (kind switch
    {
        FighterKind.Bulwark => 7,
        FighterKind.Raider => 4,
        FighterKind.Lancer => 3,
        _ => 2
    }) + (elite ? 2 : 0);
}
