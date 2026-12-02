namespace BotanicalExpansion.Plants;

using BotanicalExpansion.Data;
using StardewValley;
using BotanicalExpansion.Categories;
using BotanicalExpansion.Abilities;

public class MuddyRoot : BotanicalPlant
{
    public MuddyRoot()
        : base(
            id: "MuddyRoot",
            category: PlantCategory.Toxic,

            seed: new SeedData(
                id: "MuddyRootSeed",
                displayName: "Esporo de Raiz-de-Lodo",
                description: "O Krobus diz que encontrou isso perto dos canos. Não vale muito, mas parece ter vontade própria na terra fofa. Plante em qualquer estação, exceto inverno. Cresce em 5 dias.",
                price: 75,
                spriteIndex: 0,
                shopId: "ShadowShop" // loja do Krobus
            ),

            harvest: new HarvestData(
                id: "MuddyRootTuber",
                displayName: "Raiz-de-Lodo",
                description: "Um tubérculo viscoso e esverdeado com cheiro forte de umidade. Embora pareça intragável, se multiplica com uma velocidade assustadora.",
                price: 25,
                spriteIndex: 1,
                edibility: -20
            ),

            growth: new GrowthData(
                seasons: new List<Season> { Season.Spring, Season.Summer, Season.Fall },
                daysInPhase: new List<int> { 1, 1, 1, 2 }, // 5 dias no total
                regrowDays: -1,
                spriteIndex: 0
            )
        )
    {
        this.Ability = new Propagation(this.SeedId, this.Growth.Seasons);
    }
}
