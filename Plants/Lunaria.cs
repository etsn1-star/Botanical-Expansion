namespace BotanicalExpansion.Plants;

using BotanicalExpansion.Abilities;
using BotanicalExpansion.Categories;
using BotanicalExpansion.Data;
using BotanicalExpansion.Shops;
using BotanicalExpansion.Traits;
using StardewValley;

public class Lunaria : BotanicalPlant
{
    public Lunaria()
        : base(
            id: "Lunaria",
            category: PlantCategory.Mystic,
            seed: new SeedData(
                id: "LunariaSeed",
                displayName: "Sementes de Lunária",
                description: "Uma planta peculiar que prospera durante o inverno. Seu crescimento depende das horas de escuridão, mesmo quando o céu está encoberto. Curiosamente, a influência do Ídolo Lunar permite que ela encontre a noite até mesmo durante o dia",
                price: 250,
                spriteIndex: 0,
                trade: new ShopTradeData(
                    NightSeedShop.DefaultShopId,
                    new TradeStepData("(O)414", 2),   // Fruta de cristal
                    new TradeStepData("(O)84", 3),    // Lágrimas congeladas
                    new TradeStepData("(O)80", 5),    // Quartzo
                    new TradeStepData("(O)412", 2)    // Raiz de inverno
                )
            ),
            harvest: new HarvestData(
                id: "LunariaFlower",
                displayName: "Lunária",
                description: "Uma flor de natureza noturna que desabrocha na escuridão e se fecha ao amanhecer. Suas pétalas prateadas parecem guardar o luar entre suas delicadas camadas. Mesmo depois de colhida, conserva um pouco da beleza silenciosa das noites de inverno",
                price: 550,
                spriteIndex: 1,
                edibility: 25,
                produceType: ProduceType.Flower
            ),
            growth: new GrowthData(
                seasons: new List<Season> { Season.Winter },
                daysInPhase: new List<int> { 1, 1, 1, 1 },
                regrowDays: -1,
                spriteIndex: 0
            )
        )
    {
        this.Traits = PlantTrait.Nocturnal;
        this.Ability = new LunariaAbility(this.Seed.Id);
    }
}