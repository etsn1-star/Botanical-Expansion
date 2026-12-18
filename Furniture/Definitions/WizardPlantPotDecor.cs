namespace BotanicalExpansion.Furniture.Definitions;

using BotanicalExpansion.Furniture.Abilities;
using Microsoft.Xna.Framework;

/// <summary>Vaso ritualístico após a germinação da semente.</summary>
public sealed class WizardPlantPotDecor : BotanicalFurniture
{
    public const string FurnitureId = "Expedito.BotanicalExpansion_WizardPlantPotDecor";

    public WizardPlantPotDecor()
        : base(
            item: new FurnitureItemData(
                id: FurnitureId,
                displayName: "Vaso Ritualístico — Muda",
                price: 0,
                spriteIndex: 0,
                type: "decor",
                rotations: 1,
                textureSize: new Point(1, 2),
                boundingBoxSize: new Point(1, 2),
                placementRestriction: 0,
                textureAssetSuffix: "WizardPlantPotDecor_furniture",
                excludeFromRandomSale: true
            ),
            ability: new FixedDecorAbility(
                "Uma muda nasceu no interior do vaso, entre as marcas rúnicas.",
                "As folhas parecem reagir à luz, embora o vaso esteja longe de qualquer janela."
            )
        )
    {
    }
}
