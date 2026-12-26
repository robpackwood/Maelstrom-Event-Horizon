using Godot;

namespace EventHorizon;

internal sealed partial class GameScreens
{
    private readonly record struct Guide(string Sprite, string Name, string Tip);

    private static readonly Guide[] Hazards =
    [
        new("asteroid-basalt", "ASTEROID", "Break the rock and destroy every fragment."),
        new("asteroid-metal", "STEEL ASTEROID", "Resists gunfire. Give it room to pass."),
        new("enemy-raider", "RAIDER", "Pursues your ship and fires scattered shots."),
        new("enemy-interceptor", "INTERCEPTOR", "Moves quickly and leads its shots."),
        new("enemy-wisp", "WISP", "Circles your ship and fires three-shot arcs."),
        new("enemy-bulwark", "BULWARK", "Slow and armored with a wide spread of fire."),
        new("enemy-lancer", "LANCER", "Dashes in and fires paired lance bolts."),
        new("hazard-mine-v2", "HOMING MINE", "Tracks your ship. Destroy it with five shots."),
        new("hazard-black-hole-core-v2", "BLACK HOLE", "Shoot the core before it pulls you in."),
        new("hazard-supernova-core-v2", "SUPERNOVA", "Shoot the core before it detonates."),
        new("asteroid-metal", "DODGE TRIAL", "Stay clear of debris without weapons or shields."),
        new("boss-sludgemaw-00", "ALIEN BOSS", "Learn the attack pattern and dodge the volleys.")
    ];

    private static readonly Guide[] Items =
    [
        new("item-canister", "ITEM CANISTER", "Fly through a canister to collect an upgrade."),
        new("player-ship", "AIR BRAKES", "Cut thrust to slow down faster."),
        new("item-canister", "LUCK OF THE IRISH", "Increases your chance of finding bonus items."),
        new("player-shot-sprite", "TRIPLE FIRE", "Fire in three directions at once."),
        new("player-shot-sprite", "RIFT VOLLEY", "Twin rifts echo your shots after a short delay."),
        new("player-shot-sprite", "LONG RANGE", "Your shots travel farther."),
        new("laser-shot-sprite", "LASER SHOTS", "Replace standard rounds with lasers."),
        new("player-shot-sprite", "DOUBLE SHOT SIZE", "Larger rounds make small targets easier to hit."),
        new("item-canister", "SHIELD ENERGY", "Recharge your shield."),
        new("player-ship", "REFLECTION SHIELD", "Deflect one enemy shot back at its source."),
        new("pickup-time-freeze", "TIME FREEZE", "Stop everything except your ship for eight seconds."),
        new("pickup-smart-bomb", "SMART BOMB", "Blast enemies and fracture every asteroid."),
        new("pickup-ricochet-arena", "RICOCHET ARENA", "Objects rebound from the edges of the arena."),
        new("player-ship-giant", "GIANT SHIP", "Double in size and absorb one lethal hit."),
        new("bonus-dollar", "CASH BONUS", "Add dollars to your wave earnings."),
        new("bonus-multiplier", "MULTIPLIER", "Multiply comet cash and the level bonus."),
        new("comet-head-ff62dcff", "COMET", "Shoot the head or tail for $1,000 to $5,000."),
        new("rescue-ship", "RESCUE SHIP", "Touch the spinning ship to gain an extra life.")
    ];

    private static readonly string[] Missions =
    [
        "Shoot every asteroid and destroy incoming fighters.",
        "Survive each wave to deposit your earnings.",
        "Hit a comet before it leaves the playfield.",
        "Collect canisters to upgrade your ship.",
        "Every fifth wave tests your dodging skills.",
        "Watch for an alien boss after each dodge trial.",
        "Upgrade counters turn red in their final wave.",
        "Elite fighters grow stronger as you advance.",
        "Rescue ships replenish your fleet up to five ships.",
        "Earn a place among the top ten pilots."
    ];

    private void DrawGuide(Guide[] entries, double phase, float x, string category)
    {
        Guide guide = entries[(int)phase % entries.Length];
        double fraction = phase % 1;
        float alpha = Math.Clamp((float)Math.Min(fraction, 1 - fraction) * 15, 0, 1);
        Texture2D sprite = assets.Sprite(guide.Sprite + ".png");
        Vector2 size = sprite.GetSize();
        size *= 52 / Math.Max(size.X, size.Y);
        canvas.DrawTextureRect(sprite, new Rect2(new Vector2(x + 25, 621) - size / 2, size), false,
            new Color(Colors.White, alpha));
        Text(category, x + 69, 615, 12, Dim, true);
        Text(guide.Name, x + (entries == Hazards ? 139 : 165), 615, 15,
            new Color(entries == Hazards ? Gold : Ice, alpha), true);
        Text(guide.Tip, x + 69, 642, 16, new Color(White, alpha));
    }
}
