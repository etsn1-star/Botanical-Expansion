namespace BotanicalExpansion.Plants;

using BotanicalExpansion.Abilities;
using BotanicalExpansion.Categories;
using BotanicalExpansion.Data;
using BotanicalExpansion.Shops;
using StardewValley;

public class Insectivora : BotanicalPlant
{
    public Insectivora()
        : base(
            id: "Insectivora",
            category: PlantCategory.Mystic,

            seed: new SeedData(
                id: "InsectivoraSeed",
                displayName: "Semente de Insectivora",
                description: "Uma planta carnívora de comportamento peculiar. Quando adulta, precisa ser alimentada com carne de inseto para produzir uma essência de propriedades fertilizantes. Plante na primavera, cresce em 9 dias.",
                price: 250,
                spriteIndex: 0,
                trade: new ShopTradeData(
                    NightSeedShop.DefaultShopId,
                    new TradeStepData("(O)684", 30),   // carne de inseto
                    new TradeStepData("(O)766", 15),   // gosma
                    new TradeStepData("(O)768", 2))   // essência solar
            ),

            harvest: new HarvestData(
                id: "EntomologicalEssence",
                displayName: "Essência Entomológica",
                description: "Uma essência densa e rica em nutrientes extraída após a digestão de carnes de inseto pela Insectivora, com fortes propriedades fertilizantes.",
                price: 450,
                spriteIndex: 1,
                edibility: -150,
                produceType: ProduceType.Basic
            ),

            growth: new GrowthData(
                seasons: new List<Season> { Season.Spring },
                daysInPhase: new List<int> { 2, 2, 2, 3 },
                regrowDays: -1,
                spriteIndex: 0
            )
        )
    {
        this.Ability = new InsectivoraAbility(this.SeedId, $"(O){this.HarvestId}");
    }
}
