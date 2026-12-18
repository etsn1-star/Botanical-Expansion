namespace BotanicalExpansion.Furniture.Definitions;

using BotanicalExpansion.Furniture.Abilities;
using Microsoft.Xna.Framework;

public sealed class WizardSeedPotDecor : BotanicalFurniture
{
    public const string FurnitureId = "Expedito.BotanicalExpansion_WizardSeedPotDecor";

    public WizardSeedPotDecor()
        : base(
            item: new FurnitureItemData(
                id: FurnitureId,
                displayName: "Vaso Ritualístico — Semente",
                price: 0,
                spriteIndex: 0,
                type: "decor",
                rotations: 1,
                textureSize: new Point(1, 2),
                boundingBoxSize: new Point(1, 2),
                placementRestriction: 0,
                textureAssetSuffix: "WizardSeedPotDecor_furniture",
                excludeFromRandomSale: true
            ),
            ability: new FixedDecorAbility(
                "Um vaso de pedra marcado por runas recentes do Mago.",
                "A terra no interior pulsa de leve, mas está presa demais para ser retirada."
            )
        )
    {
    }
}
