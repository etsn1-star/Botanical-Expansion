namespace BotanicalExpansion.Plants;

using BotanicalExpansion.Data;
using BotanicalExpansion.Shops;
using StardewValley;
using BotanicalExpansion.Categories;
using BotanicalExpansion.Abilities;

public class CrimsonMandrake : BotanicalPlant
{
    public CrimsonMandrake()
        : base(
            id: "CrimsonMandrake",
            category: PlantCategory.Mystic,

            seed: new SeedData(
                id: "CrimsonMandrakeSeed",
                displayName: "Semente de Mandrágora Carmesim",
                description: "Uma planta exótica infundida com sangue de serpentes das cavernas. Plante no outono, leva 7 dias para crescer. Não aproxime de espécies nativas.",
                price: 250,
                spriteIndex: 0,
                // Escambo sequencial na loja noturna: Essência Nula -> Asas de Morcego -> Cogumelos Vermelhos.
                trade: new ShopTradeData(
                    NightSeedShop.DefaultShopId,
                    new TradeStepData("(O)769", 1),   // Essência Nula (Void Essence)
                    new TradeStepData("(O)767", 5),   // Asa de Morcego (Bat Wing)
                    new TradeStepData("(O)420", 2))   // Cogumelo Vermelho (Red Mushroom)
            ),

            harvest: new HarvestData(
                id: "CrimsonMandrakeRoot",
                displayName: "Raiz de Mandrágora Carmesim",
                description: "Uma raiz pulsante de cor vermelho-sangue que emite um leve zumbido. Sua energia mágica é tão intensa que sufoca qualquer vida ao redor.",
                price: 750,
                spriteIndex: 1,
                edibility: -150,
                produceType: ProduceType.Vegetable
            ),

            growth: new GrowthData(
                seasons: new List<Season> { Season.Fall },
                daysInPhase: new List<int> { 1, 2, 2, 2 },
                regrowDays: -1,
                spriteIndex: 0
            )
        
            )
        
    {
        this.Ability = new DestructiveAura(this.SeedId);
    }
}