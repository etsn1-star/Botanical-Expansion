namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Abilities;
using BotanicalExpansion.BigCraftables;
using BotanicalExpansion.Data;
using BotanicalExpansion.Effects;
using BotanicalExpansion.Furniture;
using BotanicalExpansion.NPCs.Storyline;
using BotanicalExpansion.Objects;
using BotanicalExpansion.Plants;
using BotanicalExpansion.Shops;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley.GameData.BigCraftables;
using StardewValley.GameData.Crops;
using StardewValley.GameData.Furniture;
using StardewValley.GameData.Objects;
using StardewValley.GameData.Shops;
using xTile.Layers;
using xTile.Tiles;

public class AssetManager
{
    private readonly IModHelper helper;
    private readonly IManifest manifest;
    private readonly PlantManager plantManager;
    private readonly BigCraftableManager bigCraftableManager;
    private readonly ObjectManager objectManager;
    private readonly FurnitureManager furnitureManager;
    private readonly ShopManager shopManager;
    private readonly IReadOnlyList<BotanicalEffect> effects;

    public AssetManager(
        IModHelper helper,
        IManifest manifest,
        PlantManager plantManager,
        BigCraftableManager bigCraftableManager,
        ObjectManager objectManager,
        FurnitureManager furnitureManager,
        ShopManager shopManager,
        IReadOnlyList<BotanicalEffect> effects)
    {
        this.helper = helper;
        this.manifest = manifest;
        this.plantManager = plantManager;
        this.bigCraftableManager = bigCraftableManager;
        this.objectManager = objectManager ?? throw new ArgumentNullException(nameof(objectManager));
        this.furnitureManager = furnitureManager ?? throw new ArgumentNullException(nameof(furnitureManager));
        this.shopManager = shopManager;
        this.effects = effects ?? throw new ArgumentNullException(nameof(effects));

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
        // 1b. Registra móveis e decorativos nativos em Data/Furniture.
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Furniture"))
        {
            e.Edit(asset =>
            {
                var furnitureData = asset.AsDictionary<string, FurnitureData>().Data;

                foreach (BotanicalFurniture botanicalFurniture in this.furnitureManager.Furniture)
                {
                    FurnitureItemData item = botanicalFurniture.Item;
                    string textureKey = item.TextureAssetSuffix ?? $"{item.Id}_furniture";

                    furnitureData[item.Id] = new FurnitureData
                    {
                        Id = item.Id,
                        Name = item.Id,
                        DisplayName = item.DisplayName,
                        Description = item.Description,
                        Type = item.Type,
                        Price = item.Price,
                        Texture = $"{modId}/{textureKey}",
                        Rotations = item.Rotations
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

                    foreach (HarvestData harvest in plant.HarvestOutputs)
                    {
                        dados[harvest.Id] = new ObjectData
                        {
                            Name = harvest.Id,
                            DisplayName = harvest.DisplayName,
                            Description = harvest.Description,
                            Type = "Basic",
                            Category = harvest.Category,
                            Edibility = harvest.Edibility,
                            Price = harvest.Price,
                            Texture = $"{modId}/{plant.Id}_objetos",
                            SpriteIndex = harvest.SpriteIndex
                        };
                    }
                }

                // 2b. Registra os objetos comuns definidos no catálogo próprio do mod.
                foreach (BotanicalObject botanicalObject in this.objectManager.Objects)
                {
                    ObjectItemData item = botanicalObject.Item;
                    dados[item.Id] = new ObjectData
                    {
                        Name = item.Id,
                        DisplayName = item.DisplayName,
                        Description = item.Description,
                        Type = item.Type,
                        Category = item.Category,
                        Edibility = item.Edibility,
                        Price = item.Price,
                        Texture = $"{modId}/{item.TextureName}",
                        SpriteIndex = item.SpriteIndex
                    };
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
                        Seasons = new List<StardewValley.Season>(plant.Growth.Seasons),
                        DaysInPhase = new List<int>(plant.Growth.DaysInPhase),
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

                // Receitas de objetos comuns (não Big Craftables) são publicadas no mesmo asset,
                // mas mantêm o indicador isBigCraftable=false.
                foreach (BotanicalObject botanicalObject in this.objectManager.Objects)
                {
                    if (botanicalObject.Crafting == null
                        || string.IsNullOrWhiteSpace(botanicalObject.Crafting.Ingredients))
                    {
                        continue;
                    }

                    CraftingData crafting = botanicalObject.Crafting;
                    receitas[botanicalObject.Id] =
                        $"{crafting.Ingredients}/Home/{botanicalObject.Id} {crafting.OutputCount}/{crafting.IsBigCraftable.ToString().ToLowerInvariant()}/{crafting.UnlockCondition}";
                }
            });
        }
        // 4b. Registra missões nativas do mod em Data/Quests.
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Quests"))
        {
            e.Edit(asset =>
            {
                var quests = asset.AsDictionary<string, string>().Data;
                quests[EntomologicalFertilizerQuestManager.QuestId] =
                    EntomologicalFertilizerQuestManager.QuestData;
            });
        }
        // 5. Adiciona sementes às lojas existentes E cria as lojas customizadas de escambo
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Shops"))
        {
            e.Edit(asset =>
            {
                var lojas = asset.AsDictionary<string, ShopData>().Data;

                // 5a. Lojas vanilla existentes (ex.: Krobus / Pierre)
                foreach (BotanicalPlant plant in this.plantManager.Plants)
                {
                    string? shopId = plant.Seed.ShopId;
                    if (shopId == null || !lojas.TryGetValue(shopId, out ShopData? loja))
                        continue;

                    loja.Items.Add(new ShopItemData
                    {
                        Id = $"{modId}_{plant.SeedId}",
                        ItemId = $"(O){plant.SeedId}",
                        Price = plant.Seed.Price,
                        Condition = BuildSeasonCondition(plant.Growth.Seasons)
                    });
                }

                // 5b. Lojas customizadas do mod (ex.: NightSeedShop)
                foreach (BotanicalShop shop in this.shopManager.Shops)
                {
                    var shopData = new ShopData
                    {
                        Currency = 0,
                        SalableItemTags = new List<string>(), // nada pode ser vendido a esta loja
                        // Sem ao menos um dono válido o jogo não abre a loja. "AnyOrNone": abre com qualquer NPC
                        // na área da loja ou sem nenhum (a loja noturna não depende de o Silas estar presente).
                        Owners = new List<ShopOwnerData>
                        {
                            new ShopOwnerData { Id = $"{modId}_Default", Name = "AnyOrNone" }
                        },
                        OpenSound = "dwop",
                        PurchaseSound = "purchaseClick",
                        Items = new List<ShopItemData>()
                    };

                    foreach (BotanicalPlant plant in this.plantManager.Plants)
                    {
                        ShopTradeData? trade = plant.Seed.Trade;
                        if (trade == null || trade.ShopId != shop.Id)
                            continue;

                        shopData.Items.Add(new ShopItemData
                        {
                            Id = $"{modId}_{plant.SeedId}_Trade",
                            ItemId = $"(O){plant.SeedId}",
                            Price = 0,
                            // Apenas o estado inicial: o ShopMenuBarterIntegration atualiza o ingrediente
                            // exibido conforme o progresso de cada jogador.
                            TradeItemId = trade.Steps[0].ItemId,
                            TradeItemAmount = trade.Steps[0].Amount,
                            Condition = BuildSeasonCondition(plant.Growth.Seasons, trade.Condition)
                        });
                    }

                    lojas[shop.Id] = shopData;
                }
            });
        }
        // 6. Injeta a propriedade "Action" nos tiles interativos dos mapas das lojas
        else if (this.TryGetShopForMapAsset(e.NameWithoutLocale, out BotanicalShop? targetShop) && targetShop != null)
        {
            e.Edit(asset =>
            {
                var map = asset.AsMap().Data;
                Layer? buildingsLayer = map.GetLayer("Buildings");
                if (buildingsLayer == null)
                    return;

                foreach (Point pt in targetShop.InteractiveTiles)
                {
                    if (pt.X < 0 || pt.Y < 0 || pt.X >= buildingsLayer.LayerWidth || pt.Y >= buildingsLayer.LayerHeight)
                        continue;

                    Tile? tile = buildingsLayer.Tiles[pt.X, pt.Y];
                    if (tile != null)
                    {
                        tile.Properties["Action"] = targetShop.TileActionId;
                    }
                }
            });
        }
        // 7. Carrega os PNGs das plantas, animações, Big Craftables, Objetos e Furniture
        else
        {
            if (e.NameWithoutLocale.IsEquivalentTo($"{modId}/{InsectivoraVisualController.DigestionSheetAssetSuffix}"))
            {
                e.LoadFromModFile<Texture2D>(
                    $"assets/{InsectivoraVisualController.DigestionSheetAssetSuffix}.png",
                    AssetLoadPriority.Medium);
                return;
            }

            foreach (BotanicalPlant plant in this.plantManager.Plants)
            {
                if (!string.IsNullOrWhiteSpace(plant.Growth.MatureTextureName)
                    && e.NameWithoutLocale.IsEquivalentTo($"{modId}/{plant.Growth.MatureTextureName}"))
                {
                    e.LoadFromModFile<Texture2D>(
                        $"assets/{plant.Growth.MatureTextureName}.png",
                        AssetLoadPriority.Medium);
                    return;
                }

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

            foreach (BotanicalObject botanicalObject in this.objectManager.Objects)
            {
                if (e.NameWithoutLocale.IsEquivalentTo(
                    $"{modId}/{botanicalObject.Item.TextureName}"))
                {
                    e.LoadFromModFile<Texture2D>(
                        $"assets/{botanicalObject.Item.TextureName}.png",
                        AssetLoadPriority.Medium);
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

            foreach (BotanicalFurniture furniture in this.furnitureManager.Furniture)
            {
                string textureKey = furniture.Item.TextureAssetSuffix ?? $"{furniture.Id}_furniture";
                if (e.NameWithoutLocale.IsEquivalentTo($"{modId}/{textureKey}"))
                {
                    e.LoadFromModFile<Texture2D>($"assets/{textureKey}.png", AssetLoadPriority.Medium);
                    return;
                }
            }

            // 8. Carrega os ícones dos efeitos por convenção de nome.
            if (this.TryLoadEffectIcon(e, modId))
                return;
        }
    }

    private bool TryGetShopForMapAsset(IAssetName assetName, out BotanicalShop? matchingShop)
    {
        foreach (BotanicalShop shop in this.shopManager.Shops)
        {
            if (assetName.IsEquivalentTo($"Maps/{shop.LocationName}"))
            {
                matchingShop = shop;
                return true;
            }
        }

        matchingShop = null;
        return false;
    }

    private static string? BuildSeasonCondition(IEnumerable<StardewValley.Season>? seasons, string? extraCondition = null)
    {
        var parts = new List<string>();

        if (seasons != null)
        {
            var seasonNames = seasons
                .Distinct()
                .Select(s => s.ToString()) // Spring, Summer, Fall, Winter
                .ToList();

            if (seasonNames.Count > 0)
                parts.Add($"SEASON {string.Join(" ", seasonNames)}");
        }

        if (!string.IsNullOrWhiteSpace(extraCondition))
            parts.Add(extraCondition.Trim());

        return parts.Count > 0 ? string.Join(", ", parts) : null;
    }

    private bool TryLoadEffectIcon(
        AssetRequestedEventArgs e,
        string modId)
    {
        foreach (BotanicalEffect effect in this.effects)
        {
            EffectIcon? icon = effect.Icon;

            if (icon == null)
                continue;

            if (e.NameWithoutLocale.IsEquivalentTo(
                icon.GetTextureAssetName(modId)))
            {
                e.LoadFromModFile<Texture2D>(
                    icon.FilePath,
                    AssetLoadPriority.Medium);

                return true;
            }
        }

        return false;
    }
}
