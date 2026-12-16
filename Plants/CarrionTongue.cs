namespace BotanicalExpansion.Plants;

using BotanicalExpansion.Data;
using BotanicalExpansion.Shops;
using StardewValley;
using BotanicalExpansion.Categories;
using BotanicalExpansion.Abilities;

public class CarrionTongue : BotanicalPlant
{

    public CarrionTongue()
            : base(
                id: "CarrionTongue",
                category: PlantCategory.Corrupt,

                seed: new SeedData(
                    id: "CarrionTongueSeed",
                    displayName: "Sementes de Língua-de-Carniça",
                    description: "Dizem que suas raízes florescem onde a vida se esvai. Há quem jure que sementes assim nunca deveriam germinar. Plante no outono, cresce em 13 dias",
                    price: 250,
                    spriteIndex: 0,

                    trade: new ShopTradeData(
                        NightSeedShop.DefaultShopId,
                        new TradeStepData("(O)769", 7),   // Essência Nula
                        new TradeStepData("(O)684", 3),   // carne de inseto
                        new TradeStepData("(O)422", 2),   // cogumelo roxo
                        new TradeStepData("(O)446", 1))  // pé de coelho
                ),

                harvest: new HarvestData(
                    id: "CarrionTongueFlower",
                    displayName: "Língua-de-Carniça",
                    description: "Uma flor de origem macabra. Seu perfume lembra a terra recém-revolvida. Dizem que floresce às custas da vida alheia para conceder alguns minutos além da própria mortalidade.",
                    price: 520,
                    spriteIndex: 1,
                    edibility: 300,
                    produceType: ProduceType.Flower
                ),
                growth: new GrowthData(
                    seasons: new List<Season> { Season.Fall },
                    daysInPhase: new List<int> { 3, 3, 3, 4 },
                    regrowDays: -1,
                    spriteIndex: 0
                )

                )
    {
        this.Ability = new CarrionTongueAbility();
    }

}