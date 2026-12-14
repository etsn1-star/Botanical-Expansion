
namespace BotanicalExpansion.Effects;

using StardewValley;

public sealed class ImmortalityEffect : BotanicalEffect
{
    public const string EffectId = "Expedito.BotanicalExpansion_Immortality";
    public const int ThreeMinutesMs = 180_000;

    public ImmortalityEffect()
        : base(
            id: EffectId,
            displayName: "Imortalidade Efêmera",
            description: "Duas vidas por alguns instantes de eternidade. Uma barganha conveniente, sobretudo para quem não precisou pagá-la.",
            durationMs: ThreeMinutesMs,
            triggerItemIds: new[] { "CarrionTongueFlower" },
            icon: new EffectIcon(
                name: "Immortality",
                spriteIndex: 0
            ))
    {
    }

    public override void OnApplied(Farmer player)
    {
        if (player.health < 1)
            player.health = 1;
    }

    public override void OnActiveTick(Farmer player)
    {
        if (player.health < 1)
            player.health = 1;
    }
}
