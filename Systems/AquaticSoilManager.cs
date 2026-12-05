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
        if (!IsFreshwaterTile(location, tile))
            return false;

        if (!location.SeedsIgnoreSeasonsHere() && !plant.Growth.Seasons.Contains(location.GetSeason()))
            return false;

        if (location.objects.ContainsKey(tile))
            return false;

        if (location.terrainFeatures.TryGetValue(tile, out TerrainFeature? feature))
        {
            // Só reutiliza um solo aquático vazio criado pelo próprio mod.
            return feature is HoeDirt dirt && IsAquaticSoil(dirt) && dirt.crop == null;
        }

        return true;
    }

    private static bool HasWater(GameLocation location, Vector2 tile)
    {
        int x = (int)tile.X;
        int y = (int)tile.Y;

        if (location.doesTileHaveProperty(x, y, "Water", "Back") == null)
            return false;

        // Algo desenhado na camada Buildings sobre a água (pontes, píeres, construções) não é água livre.
        Layer? buildings = location.map?.GetLayer("Buildings");
        if (buildings != null
            && x >= 0 && y >= 0 && x < buildings.LayerWidth && y < buildings.LayerHeight
            && buildings.Tiles[x, y] != null)
            return false;

        return true;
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
        Vector2 tile = e.Cursor.GrabTile;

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

        if (!location.terrainFeatures.TryGetValue(tile, out TerrainFeature? existing) || existing is not HoeDirt)
            location.makeHoeDirt(tile, true);

        if (!location.terrainFeatures.TryGetValue(tile, out TerrainFeature? feature) || feature is not HoeDirt dirt)
        {
            this.monitor?.Log($"[AquaticSoil] Não foi possível criar o solo aquático em {tile}.", LogLevel.Warn);
            return;
        }

        dirt.modData[SoilFlagKey] = "1";
        dirt.state.Value = HoeDirt.watered;
        dirt.crop = new Crop(plant.SeedId, (int)tile.X, (int)tile.Y, location);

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
