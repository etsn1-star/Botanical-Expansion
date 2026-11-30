namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Plants;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley.GameData.Crops;
using StardewValley.GameData.Objects;

public class AssetManager
{
    private readonly IModHelper helper;
    private readonly IManifest manifest;
    private readonly PlantManager plantManager;

    public AssetManager(IModHelper helper, IManifest manifest, PlantManager plantManager)
    {
        this.helper = helper;
        this.manifest = manifest;
        this.plantManager = plantManager;

        this.helper.Events.Content.AssetRequested += this.OnAssetRequested;
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        string modId = this.manifest.UniqueID;

        // 1. Registra as sementes e os produtos colhidos em Data/Objects
        if (e.NameWithoutLocale.IsEquivalentTo("Data/Objects"))
        {
            e.Edit(asset =>
            {
                var dados = asset.AsDictionary<string, ObjectData>().Data;

                foreach (BotanicalPlant plant in this.plantManager.Plants)
                {
                    dados[plant.SeedId] = new ObjectData
                    {
                        Name = plant.Seed.Id,
                        DisplayName = plant.Seed.DisplayName,
                        Description = plant.Seed.Description,
                        Type = "Seeds",
                        Category = -74,
                        Price = plant.Seed.Price,
                        Texture = $"{modId}/{plant.Id}_objetos",
                        SpriteIndex = plant.Seed.SpriteIndex
                    };

                    dados[plant.HarvestId] = new ObjectData
                    {
                        Name = plant.Harvest.Id,
                        DisplayName = plant.Harvest.DisplayName,
                        Description = plant.Harvest.Description,
                        Type = "Basic",
                        Category = -79,
                        Edibility = -300,
                        Price = plant.Harvest.Price,
                        Texture = $"{modId}/{plant.Id}_objetos",
                        SpriteIndex = plant.Harvest.SpriteIndex
                    };
                }
            });
        }
        // 2. Registra o comportamento de cultivo em Data/Crops
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Crops"))
        {
            e.Edit(asset =>
            {
                var colheitas = asset.AsDictionary<string, CropData>().Data;

                foreach (BotanicalPlant plant in this.plantManager.Plants)
                {
                    colheitas[plant.SeedId] = new CropData
                    {
                        Seasons = plant.Growth.Seasons,
                        DaysInPhase = plant.Growth.DaysInPhase,
                        HarvestItemId = plant.HarvestId,
                        HarvestMinStack = 1,
                        HarvestMaxStack = 1,
                        RegrowDays = plant.Growth.RegrowDays,
                        Texture = $"{modId}/{plant.Id}_planta",
                        SpriteIndex = plant.Growth.SpriteIndex
                    };
                }
            });
        }
        // 3. Carrega os arquivos PNG correspondentes por convenção de nome
        else
        {
            foreach (BotanicalPlant plant in this.plantManager.Plants)
            {
                if (e.NameWithoutLocale.IsEquivalentTo($"{modId}/{plant.Id}_objetos"))
                {
                    e.LoadFromModFile<Texture2D>($"assets/{plant.Id}_objetos.png", AssetLoadPriority.Medium);
                    return;
                }

                if (e.NameWithoutLocale.IsEquivalentTo($"{modId}/{plant.Id}_planta"))
                {
                    e.LoadFromModFile<Texture2D>($"assets/{plant.Id}_planta.png", AssetLoadPriority.Medium);
                    return;
                }
            }
        }
    }
}