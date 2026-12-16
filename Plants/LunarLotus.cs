namespace BotanicalExpansion.Plants;

using BotanicalExpansion.Abilities;
using BotanicalExpansion.Categories;
using BotanicalExpansion.Data;
using BotanicalExpansion.Traits;
using StardewValley;
using BotanicalExpansion.Shops;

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
                spriteIndex: 0,
                 trade: new ShopTradeData(
                    NightSeedShop.DefaultShopId,
                    new TradeStepData("(O)152", 5),   //alga marnha
                    new TradeStepData("(O)393", 2),   // coral
                    new TradeStepData("(O)84", 2),  // lágrima congelada
                    new TradeStepData("(O)394", 1))  // concha arco íris

            ),

            harvest: new HarvestData(
                id: FruitItemId,
                displayName: "Baga Lunar",
                description: "Uma fruta aquática de polpa translúcida e doce, que absorve o frescor dos lagos durante o dia.",
                price: 110,
                spriteIndex: 1,
                edibility: 20,
                produceType: ProduceType.Fruit
            ),

            growth: new GrowthData(
                seasons: new List<Season> { Season.Summer },
                // Cinco fases somando oito dias. Pela convenção do jogo, a fase N usa a coluna N+1
                // do spritesheet (fases 0 e 1 usam as colunas 0/1): a planta madura é a coluna 6
                // e a coluna 7 é o quadro vanilla de "rebrota", que o mod substitui por
                // LunarLotus_rebrota.png (ver LunarLotusPatches).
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
                    produceType: ProduceType.Flower
                )
            }
        )
    {
        this.Traits = PlantTrait.Nocturnal;
        this.Ability = new LunarLotusAbility(this.SeedId, this.Growth.RegrowDays);
    }
}
