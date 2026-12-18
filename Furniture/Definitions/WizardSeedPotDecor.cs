namespace BotanicalExpansion.Furniture.Definitions;

using BotanicalExpansion.Furniture.Abilities;
using Microsoft.Xna.Framework;

public class WizardSeedPotDecor : BotanicalFurniture
{
    public const string FurnitureId = "WizardSeedPotDecor";

    public WizardSeedPotDecor()
        : base(
            item: new FurnitureItemData(
                id: FurnitureId,
                displayName: "Vaso Ritualístico",
                description: "Um vaso de pedra marcado por runas recentes do Mago. Contém uma semente adormecida que não deve ser removida.",
                price: 0,
                spriteIndex: 0,
                type: "decor",
                rotations: 1,
                size: new Point(1, 2),
                textureAssetSuffix: "WizardSeedPotDecor_furniture"
            ),
            ability: new FixedDecorAbility(
                FurnitureId,
                "Um vaso de pedra marcado por runas recentes do Mago.",
                "A terra no interior pulsa de leve, mas está presa demais para ser retirada."
            )
        )
    {
    }
}
