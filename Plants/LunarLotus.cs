namespace BotanicalExpansion.Plants;

using BotanicalExpansion.Abilities;
using BotanicalExpansion.Categories;
using BotanicalExpansion.Data;
using StardewValley;

public class LunarLotus : BotanicalPlant
{
    public const string SeedItemId = "LunarLotusSeed";
    public const string FruitItemId = "LunarBerry";
    public const string FlowerItemId = "LunarLotusFlower";

    public LunarLotus()
        : base(
            id: "LunarLotus",
            category: PlantCategory.Aquatic,

            seed: new SeedData(
                id: SeedItemId,
                displayName: "Semente de Lótus-Lunar",
                description: "Plante na água rasa durante o verão. Leva 8 dias para amadurecer e continua produzindo após a primeira colheita. Suas pétalas só se abrem sob o luar.",
                price: 400,
                spriteIndex: 0
            ),

            harvest: new HarvestData(
                id: FruitItemId,
                displayName: "Baga Lunar",
                description: "Uma fruta aquática de polpa translúcida e doce, que absorve o frescor dos lagos durante o dia.",
                price: 110,
                spriteIndex: 1,
                edibility: 80
            ),

            growth: new GrowthData(
                seasons: new List<Season> { Season.Summer },
                // Cinco fases somando oito dias; as colunas 6 e 7 são reservadas
                // pelo spritesheet para a planta madura e o período de rebrota.
                daysInPhase: new List<int> { 1, 1, 2, 2, 2 },
                regrowDays: 4,
                spriteIndex: 0
            ),

            // Segundo produto da mesma planta: a flor usa a terceira célula de objetos.
            additionalHarvests: new[]
            {
                new HarvestData(
                    id: FlowerItemId,
                    displayName: "Flor do Lótus-Lunar",
                    description: "Uma flor delicada que só desabrocha após as 18h. Suas pétalas guardam um brilho suave do luar.",
                    price: 225,
                    spriteIndex: 2,
                    edibility: -300,
                    category: -80
                )
            }
        )
    {
        this.Ability = new LunarLotusAbility(this.SeedId);
    }
}
