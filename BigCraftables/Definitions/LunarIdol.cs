namespace BotanicalExpansion.BigCraftables.Definitions;

using BotanicalExpansion.BigCraftables;
using BotanicalExpansion.BigCraftables.Abilities;
using BotanicalExpansion.Data;
using BotanicalExpansion.Plants;

/// <summary>Estatueta colocável do Lótus-Lunar; é um Big Craftable (tipo BC).</summary>
public class LunarIdol : BotanicalBigCraftable
{
    public const string BigCraftableId = "LunarIdol";

    public LunarIdol()
        : base(
            item: new BigCraftableItemData(
                id: BigCraftableId,
                displayName: "Ídolo Lunar",
                description: "Uma pequena estátua esculpida em pedra e adornada com uma flor lunar. Sua superfície parece guardar o brilho de uma noite sem nuvens. Dizem que sua luz desperta aquilo que só deveria florescer sob o luar.",
                price: 1500,
                spriteIndex: 0,
                fragility: 0,
                canBePlacedIndoors: true,
                canBePlacedOutdoors: true,
                isLamp: false
            ),
            crafting: new CraftingData(
                ingredients: $"{LunarLotus.FlowerItemId} 1 338 10 768 3 337 2",
                outputCount: 1,
                isBigCraftable: true,
                unlockCondition: "default"
            ),
            ability: new LunarIdolAbility()
        )
    {
    }
}
