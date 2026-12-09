namespace BotanicalExpansion.NPCs.Systems;

using BotanicalExpansion.NPCs.Residences;
using BotanicalExpansion.NPCs.Storyline;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Locations;
using xTile;
using xTile.Layers;
using xTile.ObjectModel;
using xTile.Tiles;


/// <summary>
/// Publica as residências dos NPCs sem substituir mapas do jogo:
/// - o interior é um local novo (Data/Locations + mapa próprio);
/// - o exterior é colado sobre o mapa externo (PatchMap em modo sobreposição) somente depois que
///   os irmãos surgem, em um terreno livre escolhido uma única vez perto da âncora (a Torre do Mago).
/// </summary>
public class NPCResidenceManager
{
    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly NPCManager npcManager;
    private readonly SiblingsStorylineManager storyline;
    private int failedSearchAttempts;

    public NPCResidenceManager(IModHelper helper, IMonitor monitor, NPCManager npcManager, SiblingsStorylineManager storyline)
    {
        this.helper = helper;
        this.monitor = monitor;
        this.npcManager = npcManager;
        this.storyline = storyline;

        helper.Events.Content.AssetRequested += this.OnAssetRequested;
        storyline.SiblingsEmerged += this.OnSiblingsEmerged;
        helper.ConsoleCommands.Add(
            "botanical_house",
            "Mostra onde a casa dos irmãos foi colocada (e por que não foi, se for o caso).",
            (_, _) => this.monitor.Log(this.DescribeSite(), LogLevel.Info)
        );

        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.Player.Warped += this.OnPlayerWarped;
    }


private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
{
    if (!e.IsMultipleOf(60)
        || !Context.IsWorldReady
        || !Context.IsMainPlayer
        || !this.storyline.HasEmerged)
    {
        return;
    }

    // A posição pode ser escolhida antes de a instância do interior existir.
    // Ao entrar na residência, o evento Warped fará o registro imediato; este
    // fallback também repara a lista se a localização for recriada pelo jogo.
    if (!this.storyline.State.HouseSiteChosen)
    {
        this.TryChooseHouseSite();
        return;
    }

    GameLocation? current = Game1.currentLocation;
    if (current == null)
        return;

    foreach (ResidenceDefinition residence in this.npcManager.Residences)
    {
        if (!string.Equals(current.NameOrUniqueName, residence.LocationName, StringComparison.Ordinal))
            continue;

        Point? site = this.GetSite(residence);
        if (site != null)
            this.ApplyInteriorExitWarps(residence, site.Value, current);
        break;
    }
}

private void OnPlayerWarped(object? sender, WarpedEventArgs e)
{
    if (!Context.IsMainPlayer || !e.IsLocalPlayer || !this.storyline.HasEmerged)
        return;

    foreach (ResidenceDefinition residence in this.npcManager.Residences)
    {
        if (!string.Equals(e.NewLocation.NameOrUniqueName, residence.LocationName, StringComparison.Ordinal))
            continue;

        Point? site = this.GetSite(residence);
        if (site != null)
            this.ApplyInteriorExitWarps(residence, site.Value, e.NewLocation);
        break;
    }
}

private void TryChooseHouseSite()
{
    SiblingsStorylineState state = this.storyline.State;
    if (state.HouseSiteChosen)
        return;

    foreach (ResidenceDefinition residence in this.npcManager.Residences)
    {
        GameLocation? outdoor = Game1.getLocationFromName(residence.OutdoorLocationName);
        if (outdoor?.map == null)
            continue;

        Point? site = this.FindPreparablyClearSite(residence, outdoor);
        if (site == null)
            continue;

        Rectangle constructionArea = this.GetConstructionArea(residence, site.Value);
        int removed = this.ClearNaturalObstacles(outdoor, constructionArea);

        // Nunca persiste uma posição antes de confirmar que a limpeza deixou a área segura.
        if (!this.IsAreaFree(outdoor.map, outdoor, constructionArea, out string rejectionReason))
        {
            this.monitor.Log(
                $"[Casa] A área em ({site.Value.X}, {site.Value.Y}) continuou inválida após a limpeza: {rejectionReason}. Posição descartada.",
                LogLevel.Warn
            );
            continue;
        }

        this.failedSearchAttempts = 0;
        state.HouseSiteX = site.Value.X;
        state.HouseSiteY = site.Value.Y;
        state.HouseSiteChosen = true;
        this.storyline.Save();

        this.ApplyInteriorExitWarps(residence, site.Value);

        this.monitor.Log(
            $"[Casa] Terreno preparado em ({site.Value.X}, {site.Value.Y}). Obstáculos naturais removidos: {removed}.",
            LogLevel.Info
        );

        this.helper.GameContent.InvalidateCache($"Maps/{residence.OutdoorLocationName}");
        this.helper.GameContent.InvalidateCache($"Maps/{residence.LocationName}");
        return;
    }

}

private void OnSiblingsEmerged()
{
    // O desbloqueio e a tentativa periódica usam exatamente o mesmo fluxo idempotente.
    this.TryChooseHouseSite();

    foreach (ResidenceDefinition residence in this.npcManager.Residences)
    {
        this.helper.GameContent.InvalidateCache($"Maps/{residence.OutdoorLocationName}");
        this.helper.GameContent.InvalidateCache($"Maps/{residence.LocationName}");
    }
}

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        IAssetName name = e.NameWithoutLocale;

        if (name.IsEquivalentTo("Data/Locations"))
        {
            e.Edit(this.EditLocations);
            return;
        }

        foreach (ResidenceDefinition residence in this.npcManager.Residences)
        {
            if (name.IsEquivalentTo($"Maps/{residence.LocationName}"))
            {
                e.LoadFromModFile<Map>(residence.InteriorMapFile, AssetLoadPriority.Medium);
                e.Edit(asset => this.EditInterior(asset, residence));
                return;
            }

            if (name.IsEquivalentTo($"Maps/{residence.OutdoorLocationName}") && this.storyline.HasEmerged)
            {
                e.Edit(asset => this.PatchExterior(asset, residence), AssetEditPriority.Late);
                return;
            }
        }
    }

    // ------------------------------------------------------------------
    // Interior
    // ------------------------------------------------------------------

    private void EditLocations(IAssetData asset)
    {
        var locations = asset.AsDictionary<string, LocationData>().Data;

        foreach (ResidenceDefinition residence in this.npcManager.Residences)
        {
            locations[residence.LocationName] = new LocationData
            {
                DisplayName = residence.DisplayName,
                DefaultArrivalTile = residence.InteriorArrivalTile,
                CreateOnLoad = new CreateLocationData
                {
                    MapPath = $"Maps/{residence.LocationName}"
                }
            };
        }
    }

    /// <summary>Define a saída do interior: leva à frente da porta da casa, onde quer que ela tenha sido colocada.</summary>
    private void EditInterior(IAssetData asset, ResidenceDefinition residence)
    {
        Map map = asset.AsMap().Data;
        Point? site = this.GetSite(residence);

        if (site == null)
        {
            this.monitor.Log("[Casa] A casa ainda não tem um local no mapa externo; o interior ficou sem saída.", LogLevel.Warn);
            return;
        }

        Point outside = new(site.Value.X + residence.ExteriorDoorOffset.X, site.Value.Y + residence.ExteriorDoorOffset.Y + 1);
        string warps = string.Join(" ", residence.InteriorExitTiles.Select(tile =>
            $"{tile.X} {tile.Y} {residence.OutdoorLocationName} {outside.X} {outside.Y}"));

        map.Properties["Warp"] = warps;
    }

    // ------------------------------------------------------------------
    // Exterior
    // ------------------------------------------------------------------

    private void PatchExterior(IAssetData asset, ResidenceDefinition residence)
    {
        Map outdoor = asset.AsMap().Data;
        Point? chosen = this.GetSite(residence);

        if (chosen == null)
        {
            this.monitor.Log("[Casa] Nenhum terreno livre foi encontrado perto da âncora; a casa não foi colocada. Use 'botanical_house'.", LogLevel.Error);
            return;
        }

        Point site = chosen.Value;
        Map exterior = this.helper.ModContent.Load<Map>(residence.ExteriorMapFile);

        asset.AsMap().PatchMap(
            exterior,
            targetArea: new Rectangle(site.X, site.Y, residence.ExteriorSize.X, residence.ExteriorSize.Y),
            patchMode: PatchMapMode.Overlay
        );

        // A porta é desenhada na camada Buildings, mas precisa ser atravessável.
        int doorX = site.X + residence.ExteriorDoorOffset.X;
        int doorY = site.Y + residence.ExteriorDoorOffset.Y;
        Tile? doorTile = outdoor.GetLayer("Buildings")?.Tiles[doorX, doorY];
        if (doorTile != null)
            doorTile.Properties["Passable"] = "T";

        // Entrada: tocar a porta leva ao interior. Preserva os avisos já existentes do mapa.
        string warp = $"{doorX} {doorY} {residence.LocationName} {residence.InteriorArrivalTile.X} {residence.InteriorArrivalTile.Y}";
        string existing = outdoor.Properties.TryGetValue("Warp", out PropertyValue? currentWarps)
            ? currentWarps?.ToString() ?? string.Empty
            : string.Empty;
        outdoor.Properties["Warp"] = AddWarpIfMissing(existing, warp);
    }

    // ------------------------------------------------------------------
    // Escolha do terreno
    // ------------------------------------------------------------------

    private Point? GetSite(ResidenceDefinition residence)
    {
        SiblingsStorylineState state = this.storyline.State;
        return state.HouseSiteChosen ? new Point(state.HouseSiteX, state.HouseSiteY) : null;
    }

    /// <summary>Área necessária para a casa, sua margem e o acesso à porta.</summary>
    private Rectangle GetConstructionArea(ResidenceDefinition residence, Point site)
    {
        const int margin = 1;
        return new Rectangle(
            site.X - margin,
            site.Y - margin,
            residence.ExteriorSize.X + margin * 2,
            residence.ExteriorSize.Y + margin * 2 + 1
        );
    }

    /// <summary>
    /// Procura o terreno seguro mais próximo da âncora. Vegetação e detritos naturais
    /// removíveis não reprovam o candidato; estruturas bloqueadoras, água e feições especiais sim.
    /// </summary>
    private Point? FindPreparablyClearSite(ResidenceDefinition residence, GameLocation live)
    {
        Map map = live.map;
        Point? anchor = this.FindAnchor(residence, map);
        if (anchor == null)
        {
            this.monitor.Log($"[Casa] A porta de '{residence.AnchorLocationName}' não foi encontrada no mapa '{residence.OutdoorLocationName}'.", LogLevel.Warn);
            return null;
        }

        Layer? back = map.GetLayer("Back");
        if (back == null)
        {
            this.monitor.Log($"[Casa] O mapa '{residence.OutdoorLocationName}' não possui a camada Back.", LogLevel.Error);
            return null;
        }

        var candidates = new List<(Point Site, double Distance)>();
        for (int dx = -residence.SearchRadius; dx <= residence.SearchRadius; dx++)
        {
            for (int dy = -residence.SearchRadius; dy <= residence.SearchRadius; dy++)
            {
                double distance = Math.Sqrt(dx * dx + dy * dy);
                // Mantém distância da entrada e da área imediata da Torre do Mago.
                if (distance >= 5)
                    candidates.Add((new Point(anchor.Value.X + dx, anchor.Value.Y + dy), distance));
            }
        }

        var rejected = new SortedDictionary<string, int>(StringComparer.Ordinal);
        int evaluated = 0;

        foreach ((Point site, _) in candidates.OrderBy(candidate => candidate.Distance))
        {
            evaluated++;
            Rectangle area = this.GetConstructionArea(residence, site);
            if (this.CanPrepareArea(map, back, live, area, out string reason))
            {
                this.monitor.Log(
                    $"[Casa] Candidato encontrado em ({site.X}, {site.Y}); âncora ({anchor.Value.X}, {anchor.Value.Y}); " +
                    $"{evaluated} candidatos avaliados.",
                    LogLevel.Trace
                );
                return site;
            }

            rejected.TryGetValue(reason, out int count);
            rejected[reason] = count + 1;
        }

        string rejectionSummary = rejected.Count == 0
            ? "nenhuma reprovação registrada"
            : string.Join(", ", rejected.Select(pair => $"{pair.Key}: {pair.Value}"));

        this.failedSearchAttempts++;
        if (this.failedSearchAttempts == 1 || this.failedSearchAttempts % 10 == 0)
        {
            this.monitor.Log(
                $"[Casa] Nenhum candidato válido. Âncora=({anchor.Value.X}, {anchor.Value.Y}); " +
                $"mapa={back.LayerWidth}x{back.LayerHeight}; raio={residence.SearchRadius}; " +
                $"candidatos avaliados={evaluated}; rejeições: {rejectionSummary}. " +
                $"Nova tentativa em 1 segundo; diagnóstico registrado na tentativa {this.failedSearchAttempts}.",
                LogLevel.Warn
            );
        }

        return null;
    }

    private bool CanPrepareArea(Map map, Layer back, GameLocation live, Rectangle area, out string rejectionReason)
    {
        rejectionReason = "desconhecido";

        if (area.Left < 0 || area.Top < 0 || area.Right > back.LayerWidth || area.Bottom > back.LayerHeight)
        {
            rejectionReason = "fora dos limites do mapa";
            return false;
        }

        Layer? buildings = map.GetLayer("Buildings");

        for (int x = area.Left; x < area.Right; x++)
        {
            for (int y = area.Top; y < area.Bottom; y++)
            {
                Tile? ground = back.Tiles[x, y];
                if (ground == null)
                {
                    rejectionReason = "tile de chão inexistente";
                    return false;
                }
                if (IsWater(ground))
                {
                    rejectionReason = "água";
                    return false;
                }

                // Buildings é a camada de colisão. Tiles com Passable=T não bloqueiam;
                // ações/warps continuam protegidos mesmo quando são atravessáveis.
                if (IsProtectedBuildingTile(buildings?.Tiles[x, y]))
                {
                    rejectionReason = "estrutura ou tile bloqueador na camada Buildings";
                    return false;
                }

                // A camada Paths não é uma camada de colisão: contém pisos, caminhos e
                // detritos removíveis. Não deve reprovar um terreno por si só.
            }
        }

        Rectangle areaPixels = new(area.X * 64, area.Y * 64, area.Width * 64, area.Height * 64);

        foreach (var feature in live.largeTerrainFeatures)
        {
            if (feature is StardewValley.TerrainFeatures.Bush)
                continue;
            if (feature.getBoundingBox().Intersects(areaPixels))
            {
                rejectionReason = "feição natural grande não removível";
                return false;
            }
        }

        foreach (var clump in live.resourceClumps)
        {
            Rectangle clumpArea = new((int)clump.Tile.X, (int)clump.Tile.Y, clump.width.Value, clump.height.Value);
            if (clumpArea.Intersects(area) && !area.Contains(clumpArea))
            {
                rejectionReason = "resource clump cruza o limite da área";
                return false;
            }
        }

        foreach (var pair in live.terrainFeatures.Pairs)
        {
            if (pair.Value is StardewValley.TerrainFeatures.Tree || pair.Value is StardewValley.TerrainFeatures.Grass)
                continue;
            if (pair.Value.getBoundingBox().Intersects(areaPixels))
            {
                rejectionReason = "feição do terreno preservada (plantação ou semelhante)";
                return false;
            }
        }

        foreach (var pair in live.objects.Pairs)
        {
            if (!IsInside(area, pair.Key))
                continue;
            if (!IsRemovableNaturalDebris(pair.Value))
            {
                rejectionReason = "objeto colocado ou não removível";
                return false;
            }
        }

        rejectionReason = string.Empty;
        return true;
    }

    private bool IsAreaFree(Map map, GameLocation live, Rectangle area, out string rejectionReason)
    {
        rejectionReason = "desconhecido";
        Layer? back = map.GetLayer("Back");
        if (back == null || area.Left < 0 || area.Top < 0
            || area.Right > back.LayerWidth || area.Bottom > back.LayerHeight)
        {
            rejectionReason = "área fora dos limites ou sem camada Back";
            return false;
        }

        Layer? buildings = map.GetLayer("Buildings");
        for (int x = area.Left; x < area.Right; x++)
        {
            for (int y = area.Top; y < area.Bottom; y++)
            {
                Tile? ground = back.Tiles[x, y];
                if (ground == null)
                {
                    rejectionReason = "tile de chão inexistente após limpeza";
                    return false;
                }
                if (IsWater(ground))
                {
                    rejectionReason = "água após limpeza";
                    return false;
                }
                if (IsProtectedBuildingTile(buildings?.Tiles[x, y]))
                {
                    rejectionReason = "estrutura ou tile bloqueador na camada Buildings após limpeza";
                    return false;
                }

                Vector2 tile = new(x, y);
                if (live.objects.ContainsKey(tile))
                {
                    rejectionReason = "objeto permaneceu na área após limpeza";
                    return false;
                }
                if (live.terrainFeatures.TryGetValue(tile, out var feature)
                    && feature is not StardewValley.TerrainFeatures.Grass)
                {
                    rejectionReason = "feição do terreno permaneceu na área após limpeza";
                    return false;
                }
            }
        }

        Rectangle areaPixels = new(area.X * 64, area.Y * 64, area.Width * 64, area.Height * 64);
        if (live.largeTerrainFeatures.Any(feature => feature.getBoundingBox().Intersects(areaPixels)))
        {
            rejectionReason = "feição natural grande permaneceu na área após limpeza";
            return false;
        }
        if (live.resourceClumps.Any(clump => new Rectangle((int)clump.Tile.X, (int)clump.Tile.Y, clump.width.Value, clump.height.Value).Intersects(area)))
        {
            rejectionReason = "resource clump permaneceu na área após limpeza";
            return false;
        }

        rejectionReason = string.Empty;
        return true;
    }

    /// <summary>
    /// Tiles em Buildings bloqueiam por padrão, a menos que declarem Passable=T.
    /// Tiles de ação/warp são protegidos mesmo se forem atravessáveis.
    /// </summary>
    private static bool IsProtectedBuildingTile(Tile? tile)
    {
        if (tile == null)
            return false;

        if (HasTileProperty(tile, "Action")
            || HasTileProperty(tile, "TouchAction")
            || HasTileProperty(tile, "Warp")
            || HasTileProperty(tile, "NPCBarrier")
            || HasTileProperty(tile, "BuildingType"))
        {
            return true;
        }

        if (tile.Properties.TryGetValue("Passable", out PropertyValue? passable))
            return !string.Equals(passable?.ToString(), "T", StringComparison.OrdinalIgnoreCase);

        if (tile.TileIndexProperties.TryGetValue("Passable", out PropertyValue? indexPassable))
            return !string.Equals(indexPassable?.ToString(), "T", StringComparison.OrdinalIgnoreCase);

        // Pela convenção dos mapas de Stardew, Buildings é bloqueadora por padrão.
        return true;
    }

    private static bool HasTileProperty(Tile tile, string propertyName)
    {
        return tile.Properties.ContainsKey(propertyName)
            || tile.TileIndexProperties.ContainsKey(propertyName);
    }

    private int ClearNaturalObstacles(GameLocation location, Rectangle area)
    {
        int removed = 0;
        Rectangle areaPixels = new(area.X * 64, area.Y * 64, area.Width * 64, area.Height * 64);

        // Árvores comuns na área da obra. Árvores frutíferas e plantações não são tocadas.
        foreach (var pair in location.terrainFeatures.Pairs.ToArray())
        {
            if (pair.Value is StardewValley.TerrainFeatures.Tree
                && pair.Value.getBoundingBox().Intersects(areaPixels))
            {
                location.terrainFeatures.Remove(pair.Key);
                removed++;
            }
        }

        // Pedras pequenas, galhos e ervas daninhas gerados pelo jogo são objetos
        // frágeis gerados no mapa. Nunca removemos objetos colocados pelo jogador.
        foreach (var pair in location.objects.Pairs.ToArray())
        {
            if (IsInside(area, pair.Key) && IsRemovableNaturalDebris(pair.Value))
            {
                location.objects.Remove(pair.Key);
                removed++;
            }
        }

        // Rochas grandes, troncos e tocos naturais (resource clumps) que estejam
        // dentro da área necessária também são removidos; não são construções do jogador.
        foreach (var clump in location.resourceClumps.ToArray())
        {
            Rectangle clumpArea = new((int)clump.Tile.X, (int)clump.Tile.Y, clump.width.Value, clump.height.Value);
            if (clumpArea.Intersects(area))
            {
                location.resourceClumps.Remove(clump);
                removed++;
            }
        }

        // Arbustos naturais que cruzem a área da construção.
        foreach (var bush in location.largeTerrainFeatures
            .OfType<StardewValley.TerrainFeatures.Bush>()
            .Where(bush => bush.getBoundingBox().Intersects(areaPixels))
            .ToArray())
        {
            location.largeTerrainFeatures.Remove(bush);
            removed++;
        }

        return removed;
    }

    private static bool IsRemovableNaturalDebris(StardewValley.Object obj)
    {
        return obj.IsSpawnedObject
            && obj.Fragility == 2
            && !obj.bigCraftable.Value
            && obj is not StardewValley.Objects.Chest;
    }

    private static bool IsInside(Rectangle area, Vector2 tile)
    {
        return tile.X >= area.Left && tile.X < area.Right
            && tile.Y >= area.Top && tile.Y < area.Bottom;
    }

    private static bool IsWater(Tile tile)
    {
        return tile.TileIndexProperties.ContainsKey("Water") || tile.Properties.ContainsKey("Water");
    }

    /// <summary>Acha o tile da porta da âncora: primeiro pelos avisos do mapa; depois pelas ações das portas.</summary>
    private Point? FindAnchor(ResidenceDefinition residence, Map map)
    {
        if (map.Properties.TryGetValue("Warp", out PropertyValue? warpProperty) && warpProperty != null)
        {
            string[] parts = warpProperty.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i + 4 < parts.Length; i += 5)
            {
                if (parts[i + 2] == residence.AnchorLocationName
                    && int.TryParse(parts[i], out int x) && int.TryParse(parts[i + 1], out int y))
                    return new Point(x, y);
            }
        }

        Layer? buildings = map.GetLayer("Buildings");
        if (buildings == null)
            return null;

        for (int x = 0; x < buildings.LayerWidth; x++)
        {
            for (int y = 0; y < buildings.LayerHeight; y++)
            {
                Tile? tile = buildings.Tiles[x, y];
                if (tile != null && tile.Properties.TryGetValue("Action", out PropertyValue? action)
                    && action?.ToString().Contains(residence.AnchorLocationName) == true)
                    return new Point(x, y);
            }
        }

        return null;
    }

    private string DescribeSite()
    {
        SiblingsStorylineState state = this.storyline.State;
        return state.HouseSiteChosen
            ? $"Casa dos irmãos em ({state.HouseSiteX}, {state.HouseSiteY}) de {SiblingsHouse.Definition.OutdoorLocationName}; porta em "
              + $"({state.HouseSiteX + SiblingsHouse.Definition.ExteriorDoorOffset.X}, {state.HouseSiteY + SiblingsHouse.Definition.ExteriorDoorOffset.Y})."
            : this.storyline.HasEmerged
                ? "Os irmãos já surgiram, mas nenhum terreno foi escolhido (veja o log do SMAPI)."
                : "Os irmãos ainda não surgiram; a casa só é colocada depois da cena de surgimento.";
    }

private void ApplyInteriorExitWarps(
    ResidenceDefinition residence,
    Point site,
    GameLocation? loadedInterior = null)
{
    Point outside = new(
        site.X + residence.ExteriorDoorOffset.X,
        site.Y + residence.ExteriorDoorOffset.Y + 1
    );

    GameLocation? interior = loadedInterior;
    if (interior == null
        || !string.Equals(interior.NameOrUniqueName, residence.LocationName, StringComparison.Ordinal))
    {
        interior = Game1.getLocationFromName(residence.LocationName);
    }

    // Não é um erro se a escolha do terreno acontecer antes do carregamento do
    // interior: o registro será repetido no evento Player.Warped.
    if (interior?.map == null)
        return;

    string warpData = string.Join(" ", residence.InteriorExitTiles.Select(tile =>
        $"{tile.X} {tile.Y} {residence.OutdoorLocationName} {outside.X} {outside.Y}"
    ));

    bool changed = false;
    string currentProperty = interior.map.Properties.TryGetValue("Warp", out PropertyValue? property)
        ? property?.ToString() ?? string.Empty
        : string.Empty;
    if (!string.Equals(currentProperty, warpData, StringComparison.Ordinal))
    {
        interior.map.Properties["Warp"] = warpData;
        changed = true;
    }

    // Remove apenas warps que ocupam os tiles de saída desta residência.
    // Outras portas eventualmente existentes no interior são preservadas.
    foreach (Point tile in residence.InteriorExitTiles)
    {
        Warp[] existingAtTile = interior.warps
            .Where(warp => warp.X == tile.X && warp.Y == tile.Y)
            .ToArray();

        bool hasCorrectWarp = existingAtTile.Any(warp =>
            string.Equals(warp.TargetName, residence.OutdoorLocationName, StringComparison.Ordinal)
            && warp.TargetX == outside.X
            && warp.TargetY == outside.Y);

        foreach (Warp staleWarp in existingAtTile.Where(warp =>
            !string.Equals(warp.TargetName, residence.OutdoorLocationName, StringComparison.Ordinal)
            || warp.TargetX != outside.X
            || warp.TargetY != outside.Y))
        {
            interior.warps.Remove(staleWarp);
            changed = true;
        }

        if (!hasCorrectWarp)
        {
            interior.warps.Add(new Warp(
                tile.X,
                tile.Y,
                residence.OutdoorLocationName,
                outside.X,
                outside.Y,
                false
            ));
            changed = true;
        }
    }

    if (changed)
    {
        this.monitor.Log(
            $"[Casa] Saída do interior atualizada: {string.Join(", ", residence.InteriorExitTiles.Select(tile => $"({tile.X}, {tile.Y})"))} -> " +
            $"{residence.OutdoorLocationName} ({outside.X}, {outside.Y}).",
            LogLevel.Debug
        );
    }
}

private static string AddWarpIfMissing(string existing, string desiredWarp)
{
    string[] desired = desiredWarp.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    string[] tokens = existing.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    for (int i = 0; i + 4 < tokens.Length; i += 5)
    {
        bool matches = true;
        for (int j = 0; j < 5; j++)
        {
            if (!string.Equals(tokens[i + j], desired[j], StringComparison.OrdinalIgnoreCase))
            {
                matches = false;
                break;
            }
        }

        if (matches)
            return string.Join(" ", tokens);
    }

    return string.Join(" ", tokens.Concat(desired));
}

}