namespace BotanicalExpansion.Plants;

using BotanicalExpansion.Data;
using StardewValley;
using BotanicalExpansion.Categories;
using BotanicalExpansion.Abilities;
using BotanicalExpansion.Shops;

public class FurrowWanderer : BotanicalPlant
{
    public FurrowWanderer()
        : base(
            id: "FurrowWanderer",
            category: PlantCategory.Mystic,

            seed: new SeedData(
                id: "WanderingSeed",
                displayName: "Semente de Peregrina do Sulco",
                description: "Uma semente inquieta que parece estremecer quando colocada no solo. Leva 12 dias para amadurecer. Quando adulta, percorre a terra em uma direção imprevisível, quebrando pedras, removendo ervas daninhas e preparando o solo por onde passa.",
                price: 300,
                spriteIndex: 0,
                trade: new ShopTradeData(
                    NightSeedShop.DefaultShopId,
                    new TradeStepData("(O)709", 5),   // Madeira de lei
                    new TradeStepData("(O)335", 2),   // barra de ferro
                    new TradeStepData("(O)771", 50))   // fibras
            ),

            harvest: new HarvestData(
                id: "EarthCore",
                displayName: "Núcleo de Terra",
                description: "Um fruto denso e terroso, envolto por raízes finas que continuam se movendo mesmo após a colheita. Dizem que ele guarda a memória de todos os caminhos percorridos por sua planta.",
                price: 180,
                spriteIndex: 1,
                edibility: -300,
                produceType: ProduceType.Fruit
            ),

            growth: new GrowthData(
                seasons: new List<Season> { Season.Spring },
                daysInPhase: new List<int> { 2, 3, 3, 4 }, // 12 dias no total
                regrowDays: -1,
                spriteIndex: 0
            )
        )
    {
        this.Ability = new FurrowWandererAbility(this.SeedId, this.Id);
    }
}
