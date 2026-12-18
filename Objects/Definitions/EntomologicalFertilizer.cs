namespace BotanicalExpansion.Objects.Definitions;

using BotanicalExpansion.Data;
using BotanicalExpansion.Objects.Abilities;

/// <summary>Fertilizante especial produzido a partir da Essência Entomológica.</summary>
public sealed class EntomologicalFertilizer : BotanicalObject
{
    public const string ObjectId = "EntomologicalFertilizer";
    public const string UnlockConditionKey = "Expedito.BotanicalExpansion_EntomologicalFertilizerUnlocked";

    public EntomologicalFertilizer()
        : base(
            item: new ObjectItemData(
                id: ObjectId,
                displayName: "Adubo Entomológico",
                description: "Um composto de origem entomológica, preparado com Essência Entomológica. Aplicado à terra arada, pode render de 1 a 3 unidades extras na colheita. Em plantas que rebrotam, reduz em um dia o intervalo entre colheitas.",
                price: 300,
                spriteIndex: 0,
                category: -19,
                edibility: -300,
                type: "Basic",
                textureName: "entomologicalFertilizer"
            ),
            crafting: new CraftingData(
                ingredients: "(O)EntomologicalEssence 1 (O)390 5",
                outputCount: 5,
                isBigCraftable: false,
                unlockCondition: "null"
            ),
            ability: new EntomologicalFertilizerAbility()
        )
    {
    }
}
