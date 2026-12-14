namespace BotanicalExpansion.Abilities;

using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.TerrainFeatures;

public class CarrionTongueAbility : PlantAbility
{
    private const int AnimalsToConsume = 2;
    private const string ProcessedFlagKey = "Expedito.BotanicalExpansion_CarrionFed";

    public override void OnDayStarted(GameLocation location, Vector2 tile, HoeDirt dirt, Crop crop)
    {
        if (crop.dead.Value || !this.IsMature(crop))
            return;

        if (crop.modData.ContainsKey(ProcessedFlagKey))
            return;

        List<(FarmAnimal Animal, GameLocation Holder)> candidates = this.CollectFarmAnimals();

        // Bloqueia nova ativação para esta instância de planta no ciclo atual.
        crop.modData[ProcessedFlagKey] = "true";

        if (candidates.Count < AnimalsToConsume)
        {
            crop.dead.Value = true;
            return;
        }

        for (int i = 0; i < AnimalsToConsume; i++)
        {
            int index = Game1.random.Next(candidates.Count);
            (FarmAnimal animal, GameLocation holder) = candidates[index];
            candidates.RemoveAt(index);

            holder.animals.Remove(animal.myID.Value);

            GameLocation? homeInterior = animal.home?.GetIndoors();
            if (homeInterior != null && !ReferenceEquals(homeInterior, holder))
                homeInterior.animals.Remove(animal.myID.Value);

            animal.home = null;
        }

        Game1.addHUDMessage(new HUDMessage("Você tem a estranha sensação de que algo está faltando na fazenda...", HUDMessage.newQuest_type));
    }

    private List<(FarmAnimal Animal, GameLocation Holder)> CollectFarmAnimals()
    {
        var result = new List<(FarmAnimal Animal, GameLocation Holder)>();
        var seenIds = new HashSet<long>();

        Utility.ForEachLocation(loc =>
        {
            foreach (KeyValuePair<long, FarmAnimal> pair in loc.animals.Pairs)
            {
                FarmAnimal? animal = pair.Value;
                if (animal != null && seenIds.Add(animal.myID.Value))
                    result.Add((animal, loc));
            }

            foreach (Building building in loc.buildings)
            {
                GameLocation? indoors = building.GetIndoors();
                if (indoors == null)
                    continue;

                foreach (KeyValuePair<long, FarmAnimal> pair in indoors.animals.Pairs)
                {
                    FarmAnimal? animal = pair.Value;
                    if (animal != null && seenIds.Add(animal.myID.Value))
                        result.Add((animal, indoors));
                }
            }

            return true;
        });

        return result;
    }
}