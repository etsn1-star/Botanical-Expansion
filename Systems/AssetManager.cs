namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Data;
using BotanicalExpansion.BigCraftables;
using BotanicalExpansion.Plants;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley.GameData.BigCraftables;
using StardewValley.GameData.Crops;
using StardewValley.GameData.Objects;
using StardewValley.GameData.Shops;

public class AssetManager
{
    private readonly IModHelper helper;
    private readonly IManifest manifest;
    private readonly PlantManager plantManager;
    private readonly BigCraftableManager bigCraftableManager;

    public AssetManager(
        IModHelper helper,
        IManifest manifest,
        PlantManager plantManager,
        BigCraftableManager bigCraftableManager)
    {
        this.helper = helper;
        this.manifest = manifest;
        this.plantManager = plantManager;
        this.bigCraftableManager = bigCraftableManager;

        this.helper.Events.Content.AssetRequested += this.OnAssetRequested;
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        string modId = this.manifest.UniqueID;

        // 1. Registra itens colocáveis do tipo Big Craftable em Data/BigCraftables.
        if (e.NameWithoutLocale.IsEquivalentTo("Data/BigCraftables"))
        {
            e.Edit(asset =>
            {
                var bigCraftables = asset.AsDictionary<string, BigCraftableData>().Data;

                foreach (BotanicalBigCraftable botanicalBigCraftable in this.bigCraftableManager.BigCraftables)
                {
                    BigCraftableItemData item = botanicalBigCraftable.Item;
                    bigCraftables[item.Id] = new BigCraftableData
                    {
                        Name = item.Id,
                        DisplayName = item.DisplayName,
                        Description = item.Description,
                        Price = item.Price,
                        Fragility = item.Fragility,
                        CanBePlacedIndoors = item.CanBePlacedIndoors,
                        CanBePlacedOutdoors = item.CanBePlacedOutdoors,
                        IsLamp = item.IsLamp,
                        Texture = $"{modId}/{item.Id}_bigcraftable",
                        SpriteIndex = item.SpriteIndex
                    };
                }
            });
        }
        // 2. Registra sementes e colheitas (itens comuns) em Data/Objects.
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Objects"))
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
                        Category = plant.Harvest.Category,
                        Edibility = plant.Harvest.Edibility,
                        Price = plant.Harvest.Price,
                        Texture = $"{modId}/{plant.Id}_objetos",
                        SpriteIndex = plant.Harvest.SpriteIndex
                    };

                    foreach (HarvestData additionalHarvest in plant.AdditionalHarvests)
                    {
                        dados[additionalHarvest.Id] = new ObjectData
                        {
                            Name = additionalHarvest.Id,
                            DisplayName = additionalHarvest.DisplayName,
                            Description = additionalHarvest.Description,
                            Type = "Basic",
                            Category = additionalHarvest.Category,
                            Edibility = additionalHarvest.Edibility,
                            Price = additionalHarvest.Price,
                            Texture = $"{modId}/{plant.Id}_objetos",
                            SpriteIndex = additionalHarvest.SpriteIndex
                        };
                    }
                }

            });
        }
        // 3. Registra o comportamento de cultivo em Data/Crops
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Crops"))
        {
            e.Edit(asset =>
            {
                var colheitas = asset.AsDictionary<string, CropData>().Data;

                foreach (BotanicalPlant plant in this.plantManager.Plants)
                {
                   colheitas[plant.SeedId] = new CropData
{
    Seasons = new System.Collections.Generic.List<StardewValley.Season>(plant.Growth.Seasons),
    DaysInPhase = new System.Collections.Generic.List<int>(plant.Growth.DaysInPhase),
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
        // 4. Registra receitas de crafting em Data/CraftingRecipes
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/CraftingRecipes"))
        {
            e.Edit(asset =>
            {
                var receitas = asset.AsDictionary<string, string>().Data;

                foreach (BotanicalBigCraftable botanicalBigCraftable in this.bigCraftableManager.BigCraftables)
                {
                    if (botanicalBigCraftable.Crafting == null || string.IsNullOrWhiteSpace(botanicalBigCraftable.Crafting.Ingredients))
                        continue;

                    CraftingData crafting = botanicalBigCraftable.Crafting;
                    receitas[botanicalBigCraftable.Id] =
                        $"{crafting.Ingredients}/Home/{botanicalBigCraftable.Id} {crafting.OutputCount}/{crafting.IsBigCraftable.ToString().ToLowerInvariant()}/{crafting.UnlockCondition}";
                }
            });
        }
        // 5. Adiciona as sementes às lojas do jogo
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Shops"))
        {
            e.Edit(asset =>
            {
                var lojas = asset.AsDictionary<string, ShopData>().Data;

                foreach (BotanicalPlant plant in this.plantManager.Plants)
                {
                    string? shopId = plant.Seed.ShopId;
                    if (shopId == null || !lojas.TryGetValue(shopId, out ShopData? loja))
                        continue;

                    loja.Items.Add(new ShopItemData
                    {
                        Id = $"{modId}_{plant.SeedId}",
                        ItemId = $"(O){plant.SeedId}",
                        Price = plant.Seed.Price
                    });
                }
            });
        }
        // 6. Carrega os PNGs das plantas por convenção de nome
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

            foreach (BotanicalBigCraftable bc in this.bigCraftableManager.BigCraftables)
            {
               if (e.NameWithoutLocale.IsEquivalentTo($"{modId}/{bc.Id}_bigcraftable"))
                     {
        e.LoadFromModFile<Texture2D>($"assets/{bc.Id}_bigcraftable.png", AssetLoadPriority.Medium);
        return;
                        }
        }
        }
    }
}