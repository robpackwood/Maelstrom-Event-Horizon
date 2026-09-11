using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Domain.Math;

namespace MaelstromEventHorizon.Domain.Entities;

internal sealed class Pickup(V2 position, V2 velocity, PickupKind kind, int value = 0)
    : Body(position, velocity,
        kind switch
        {
            PickupKind.RescueShip => 22,
            PickupKind.TimeFreeze or PickupKind.SmartBomb or PickupKind.RicochetArena => 19,
            _ => 15
        })
{
    public readonly PickupKind Kind = kind;

    public readonly double Lifetime = kind switch
    {
        PickupKind.Canister => 16,
        PickupKind.RescueShip => 18,
        PickupKind.TimeFreeze or PickupKind.SmartBomb or PickupKind.RicochetArena => 13,
        _ => 10
    };

    public readonly int Value = value;
}
