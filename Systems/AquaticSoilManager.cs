namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Categories;
using BotanicalExpansion.Plants;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using xTile.Layers;

/// <summary>
/// Solo aquático: permite que plantas da categoria Aquatic sejam plantadas SOMENTE em água doce
/// (lagos e rios; a praia/oceano fica de fora) e impede que elas sejam plantadas em qualquer outro lugar.
///
/// Em vez de espalhar terra arada invisível por todos os tiles de água, o solo é criado no instante do plantio,
/// apenas no tile da planta: um HoeDirt sempre regado e marcado no modData (SoilFlagKey), desenhado sem a terra
/// (ver AquaticSoilPatches). Para o jogador o efeito é o mesmo (toda água doce aceita plantas Aquatic), mas o resto
/// do lago permanece intacto: pesca, colisões e checagens de água do jogo não são tocados.
/// O solo é removido assim que a planta some (colheita final, planta morta cortada).
/// </summary>
public class AquaticSoilManager
{
    /// <summary>Marca (no modData do HoeDirt) o solo aquático criado por este mod.</summary>
    public const string SoilFlagKey = "BotanicalExpansion.AquaticSoil";

    // Mapas com água salgada (excluídos). Ajuste esta lista se quiser incluir/excluir outros mapas.
    private static readonly HashSet<string> SaltwaterLocations = new()
    {
        "Beach", "BeachNightMarket", "IslandSouth", "IslandSouthEast"
    };

    private readonly PlantManager plantManager;
    private IMonitor? monitor;
    private IModHelper? helper;

    public AquaticSoilManager(PlantManager plantManager)
    {
        this.plantManager = plantManager;
    }

    public void RegisterEvents(IModHelper helper, IMonitor monitor, string modId)
    {
        this.helper = helper;
        this.monitor = monitor;

        AquaticSoilPatches.Apply(modId, monitor, this.plantManager);

        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.GameLoop.DayEnding += this.OnDayEnding;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
    }

    public static bool IsAquaticSoil(HoeDirt dirt)
    {
        return dirt.modData.ContainsKey(SoilFlagKey);
    }

    /// <summary>
    /// Verifica se o tile representa água doce plantável.
    /// Inclui água natural dos mapas e a área de água de edifícios pescáveis, como Fish Ponds.
    /// </summary>
    public static bool IsFreshwaterTile(GameLocation location, Vector2 tile)
    {
        if (!location.IsOutdoors || location is Beach || SaltwaterLocations.Contains(location.Name))
            return false;

        int x = (int)tile.X;
        int y = (int)tile.Y;

        // Fish Ponds construídos por Robin não dependem da propriedade Water/Back do mapa.
        // O jogo já identifica os tiles de água desses edifícios por este método.
        if (location.isTileBuildingFishable(x, y))
            return true;

        // Água natural (rios, lagos da fazenda, lago do jardim secreto etc.).
        return location.isTileOnMap(tile) && HasWater(location, tile);
    }

    /// <summary>
    /// Regra única usada pelo clique de plantio e pela prévia verde/vermelha.
    /// Assim, o tile só fica verde quando a semente realmente pode ser plantada nele.
    /// </summary>
    public static bool CanPlantAquaticAt(GameLocation location, Vector2 tile, BotanicalPlant plant)
    {
        return GetPlantingBlocker(location, tile, plant) == null;
    }

    /// <summary>
    /// Tile-alvo do plantio. O clique e a prévia verde/vermelha usam o mesmo tile
    /// (o que o próprio jogo usa para posicionar sementes), para que nunca divirjam.
    /// </summary>
    public static Vector2 GetTargetTile()
    {
        return Game1.GetPlacementGrabTile();
    }

    /// <summary>
    /// Motivo pelo qual a semente aquática não pode ser plantada no tile, ou null se pode.
    /// É a única fonte de verdade: CanPlantAquaticAt e o comando de diagnóstico a usam.
    /// </summary>
    public static string? GetPlantingBlocker(GameLocation location, Vector2 tile, BotanicalPlant plant)
    {
        if (!IsFreshwaterTile(location, tile))
            return "o tile não é água doce plantável (fora do mapa, mar, ou sem a propriedade Water)";

        if (!location.SeedsIgnoreSeasonsHere() && !plant.Growth.Seasons.Contains(location.GetSeason()))
            return "estação incorreta para esta semente";

        if (location.objects.ContainsKey(tile))
            return "há um objeto no tile";

        if (location.terrainFeatures.TryGetValue(tile, out TerrainFeature? feature))
        {
            // Só reutiliza um solo aquático vazio criado pelo próprio mod.
            if (!(feature is HoeDirt dirt && IsAquaticSoil(dirt) && dirt.crop == null))
                return "há uma feição de terreno no tile";
        }

        return null;
    }

    private static bool HasWater(GameLocation location, Vector2 tile)
    {
        int x = (int)tile.X;
        int y = (int)tile.Y;

        // "Water" na camada Back é o critério do jogo (pesca, encher regador etc.);
        // isWaterTile é a consulta em cache que o próprio jogo faz sobre a mesma propriedade.
        if (location.doesTileHaveProperty(x, y, "Water", "Back") == null && !location.isWaterTile(x, y))
            return false;

        // Algo desenhado na camada Buildings sobre a água (pontes, píeres, construções) não é água livre.
        // Quem decide se esse tile ainda é água aberta é o próprio jogo (isOpenWater, usado na pesca),
        // pois alguns mapas têm tiles de água marcados na camada Buildings.
        Layer? buildings = location.map?.GetLayer("Buildings");
        if (buildings != null
            && x >= 0 && y >= 0 && x < buildings.LayerWidth && y < buildings.LayerHeight
            && buildings.Tiles[x, y] != null)
            return location.isOpenWater(x, y);

        return true;
    }

    /// <summary>Descreve por que um tile é (ou não) aceito. Usado pelo comando botanical_water.</summary>
    public static IEnumerable<string> DescribeTile(GameLocation location, Vector2 tile, BotanicalPlant plant)
    {
        int x = (int)tile.X;
        int y = (int)tile.Y;
        Layer? buildings = location.map?.GetLayer("Buildings");
        bool inLayer = buildings != null && x >= 0 && y >= 0 && x < buildings.LayerWidth && y < buildings.LayerHeight;
        string buildingsTile = inLayer && buildings!.Tiles[x, y] != null
            ? $"sim (índice {buildings.Tiles[x, y].TileIndex})"
            : "não";
        string feature = location.terrainFeatures.TryGetValue(tile, out TerrainFeature? f) ? f.GetType().Name : "nenhuma";

        yield return $"Local: {location.NameOrUniqueName} ({location.GetType().Name}), tile {x},{y}";
        yield return $"IsOutdoors={location.IsOutdoors}, isTileOnMap={location.isTileOnMap(tile)}, salgado={SaltwaterLocations.Contains(location.Name) || location is Beach}";
        yield return $"Back Water={location.doesTileHaveProperty(x, y, "Water", "Back") ?? "(nenhum)"}, isWaterTile={location.isWaterTile(x, y)}, isOpenWater={location.isOpenWater(x, y)}";
        yield return $"Buildings: tile={buildingsTile}, Passable={location.doesTileHaveProperty(x, y, "Passable", "Buildings") ?? "(nenhum)"}";
        yield return $"Edifício pescável (Fish Pond)={location.isTileBuildingFishable(x, y)}, IsFreshwaterTile={IsFreshwaterTile(location, tile)}";
        yield return $"Objeto no tile={location.objects.ContainsKey(tile)}, feição de terreno={feature}";

        string? blocker = GetPlantingBlocker(location, tile, plant);
        yield return blocker == null
            ? "RESULTADO: plantio permitido (indicador verde)"
            : $"RESULTADO: bloqueado — {blocker}";
    }

    // ------------------------------------------------------------------
    // Plantio
    // ------------------------------------------------------------------

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || !Context.IsPlayerFree || !Context.IsMainPlayer)
            return;

        if (!e.Button.IsUseToolButton() && !e.Button.IsActionButton())
            return;

        // -74 = categoria "Seeds" do jogo
        if (Game1.player.CurrentItem is not StardewValley.Object held || held.Category != -74)
            return;

        GameLocation location = Game1.currentLocation;
        // Tile do clique, exatamente como a versão em que o plantio nos rios funcionava.
        // (O tile da prévia vem de GetPlacementGrabTile; se divergirem, o log avisa.)
        Vector2 tile = e.Cursor.GrabTile;
        Vector2 previewTile = GetTargetTile();
        if (previewTile != tile)
            this.monitor?.Log($"[AquaticSoil] Tile do clique {tile} difere do tile da prévia {previewTile}.", LogLevel.Debug);

        location.terrainFeatures.TryGetValue(tile, out TerrainFeature? feature);
        HoeDirt? dirt = feature as HoeDirt;

        // Tile com planta: deixa o jogo agir (colher etc.)
        if (dirt?.crop != null)
            return;

        if (!this.TryGetAquaticPlant(held, out BotanicalPlant? plant) || plant == null)
        {
            // Sementes comuns nunca podem usar o solo aquático
            if (dirt != null && IsAquaticSoil(dirt))
            {
                this.Block(e);
            }

            return;
        }

        // A partir daqui a semente em mãos é de uma planta Aquatic.
        if (CanPlantAquaticAt(location, tile, plant))
        {
            this.Block(e); // o plantio é feito por nós, não pelo jogo
            this.PlantAquatic(location, tile, plant);
            return;
        }

        // Em água doce, sempre intercepta a tentativa para que o jogo não aplique regras
        // de sementes comuns. Isso também permite avisar quando a estação está incorreta.
        if (IsFreshwaterTile(location, tile))
        {
            this.Block(e);
            if (!location.SeedsIgnoreSeasonsHere() && !plant.Growth.Seasons.Contains(location.GetSeason()))
                Game1.showRedMessage("Esta semente não cresce nesta estação.");
            return;
        }

        // Onde o jogo plantaria normalmente (terra arada comum ou vaso), Aquatic é proibida
        bool vanillaWouldPlant = (dirt != null && !IsAquaticSoil(dirt)) || HasEmptyPot(location, tile);
        if (vanillaWouldPlant)
        {
            this.Block(e);
            Game1.showRedMessage("Esta planta só pode ser plantada em água doce.");
            return;
        }

        // Água salgada/fora de lugar: só avisa
        if (HasWater(location, tile) && !IsFreshwaterTile(location, tile))
        {
            this.Block(e);
            Game1.showRedMessage("Esta planta só pode ser plantada em água doce.");
        }
    }

    private void Block(ButtonPressedEventArgs e)
    {
        // Impede que o jogo processe este clique (ex.: plantar a semente em terra comum)
        this.helper?.Input.Suppress(e.Button);
    }

    private bool TryGetAquaticPlant(StardewValley.Object held, out BotanicalPlant? plant)
    {
        if (this.plantManager.TryGetPlant(held.ItemId, out plant) && plant != null && plant.Category == PlantCategory.Aquatic)
            return true;

        plant = null;
        return false;
    }

    private static bool HasEmptyPot(GameLocation location, Vector2 tile)
    {
        return location.objects.TryGetValue(tile, out StardewValley.Object? obj)
            && obj is IndoorPot pot
            && pot.hoeDirt.Value.crop == null;
    }

    private void PlantAquatic(GameLocation location, Vector2 tile, BotanicalPlant plant)
    {
        if (!location.SeedsIgnoreSeasonsHere() && !plant.Growth.Seasons.Contains(location.GetSeason()))
        {
            Game1.showRedMessage("Esta semente não cresce nesta estação.");
            return;
        }

        bool createdDirt = false;
        if (!location.terrainFeatures.TryGetValue(tile, out TerrainFeature? existing) || existing is not HoeDirt)
        {
            location.makeHoeDirt(tile, true);
            createdDirt = true;
        }

        if (!location.terrainFeatures.TryGetValue(tile, out TerrainFeature? feature) || feature is not HoeDirt dirt)
        {
            this.monitor?.Log($"[AquaticSoil] Não foi possível criar o solo aquático em {tile}; semente não consumida.", LogLevel.Warn);
            return;
        }

        try
        {
            dirt.modData[SoilFlagKey] = "1";
            dirt.state.Value = HoeDirt.watered;
            dirt.crop = new Crop(plant.SeedId, (int)tile.X, (int)tile.Y, location);
        }
        catch (Exception ex)
        {
            this.monitor?.Log($"[AquaticSoil] Falha ao criar a planta em {tile}: {ex}", LogLevel.Error);
        }

        // A semente só é consumida se a planta realmente está no tile.
        bool planted = location.terrainFeatures.TryGetValue(tile, out TerrainFeature? check)
            && check is HoeDirt checkedDirt
            && checkedDirt.crop != null
            && checkedDirt.crop.netSeedIndex.Value == plant.SeedId;

        if (!planted)
        {
            if (createdDirt)
                location.terrainFeatures.Remove(tile);
            this.monitor?.Log($"[AquaticSoil] A planta não foi inserida em {location.NameOrUniqueName} {tile}; semente não consumida.", LogLevel.Warn);
            return;
        }

        Game1.player.reduceActiveItemByOne();
        location.playSound("dirtyHit");

        this.monitor?.Log($"[AquaticSoil] {plant.Id} plantada em {location.NameOrUniqueName} {tile}.", LogLevel.Debug);
    }

    // ------------------------------------------------------------------
    // Manutenção do solo (sempre regado e sem sobras)
    // ------------------------------------------------------------------

    private void OnDayEnding(object? sender, DayEndingEventArgs e)
    {
        // Antes da virada do dia: garante o solo regado para o crescimento da noite
        if (Context.IsMainPlayer)
            this.MaintainAllLocations();
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        if (Context.IsMainPlayer)
            this.MaintainAllLocations();
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer || !e.IsMultipleOf(30) || Game1.currentLocation == null)
            return;

        this.Maintain(Game1.currentLocation);
    }

    private void MaintainAllLocations()
    {
        Utility.ForEachLocation(location =>
        {
            this.Maintain(location);
            return true;
        });
    }

    private void Maintain(GameLocation location)
    {
        List<Vector2> orphans = new();

        foreach (KeyValuePair<Vector2, TerrainFeature> pair in location.terrainFeatures.Pairs)
        {
            if (pair.Value is not HoeDirt dirt || !IsAquaticSoil(dirt))
                continue;

            if (dirt.crop == null)
                orphans.Add(pair.Key);
            else if (dirt.state.Value != HoeDirt.watered)
                dirt.state.Value = HoeDirt.watered;
        }

        foreach (Vector2 tile in orphans)
            location.terrainFeatures.Remove(tile);
    }
}
