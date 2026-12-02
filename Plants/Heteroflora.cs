namespace BotanicalExpansion.Plants;

using BotanicalExpansion.Data;
using StardewValley;
using BotanicalExpansion.Categories;
using BotanicalExpansion.Abilities;

public class Heteroflora : BotanicalPlant
{
    
public Heteroflora()
: base(

id: "Heteroflora",
category: PlantCategory.Mystic,
seed: new SeedData(

 id: "HeterofloraSeeds",
                displayName: "Sementes de Heteroflora",
                description: "Uma semente de origem desconhecida que desafia as leis da botânica. Leva 10 dias para amadurecer. Ao florescer, assume a forma de uma espécie vegetal aleátoria da estação. Ninguém sabe o que nascerá dela, nem mesmo a prŕpria planta",
                price: 200,
                spriteIndex: 0

),

 harvest: new HarvestData(
                id: "HeterofloraFruit",
                displayName: "Heterofruta",
                description: "Um fruto de origem tão incerta quanto a planta que o produziu. Sua aparência e propriedades mudam a cada colehita. Dizem que consumí-lo provoca efeitos imprevisíveis no organismo. Talvez seja melhor não descobrir quais",
                price: 0,
                
                spriteIndex: 1,
                edibility: 1
            ),

               growth: new GrowthData(
                seasons: new List<Season> { Season.Spring, Season.Summer, Season.Fall},
                daysInPhase: new List<int> { 2, 3, 2, 3 },
                regrowDays: -1,
                spriteIndex: 0
            )



)
    {
        this.Ability = new HeterofloraTransmutationAbility(this.SeedId);
        
    }




}