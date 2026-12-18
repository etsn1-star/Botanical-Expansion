namespace BotanicalExpansion.Abilities;

using BotanicalExpansion.Systems;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.TerrainFeatures;

public abstract class PlantAbility
{


    /// <summary>
    /// Retorna os tiles ao redor de um centro dentro de um raio (ex.: radius = 1 gera uma área 3x3).
    /// Por padrão, exclui o próprio tile central.
    /// </summary>
    protected IEnumerable<Vector2> GetSurroundingTiles(Vector2 center, int radius = 1, bool includeCenter = false)
    {
        for (int dx = -radius; dx <= radius; dx++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                if (!includeCenter && dx == 0 && dy == 0)
                    continue;

                yield return new Vector2(center.X + dx, center.Y + dy);
            }
        }
    }

    /// <summary>
    /// Tenta obter o HoeDirt de um tile específico em uma localização.
    /// </summary>
    protected bool TryGetHoeDirt(GameLocation location, Vector2 tile, out HoeDirt? dirt)
    {
        dirt = null;
        if (location.terrainFeatures.TryGetValue(tile, out TerrainFeature? feature) && feature is HoeDirt hoeDirt)
        {
            dirt = hoeDirt;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Verifica se o tile contém uma plantação ativa (não nula e não morta).
    /// </summary>
    protected bool HasActiveCrop(GameLocation location, Vector2 tile, out HoeDirt? dirt, out Crop? crop)
    {
        crop = null;
        if (this.TryGetHoeDirt(location, tile, out dirt) && dirt?.crop != null && !dirt.crop.dead.Value)
        {
            crop = dirt.crop;
            return true;
        }

        return false;
    }


    /// <summary>
    /// Indica se a plantação chegou ao estágio final de crescimento (mesmo critério usado por DestructiveAura).
    /// </summary>
    protected bool IsMature(Crop crop)
    {
        return crop.currentPhase.Value >= crop.phaseDays.Count - 1;
    }

    /// <summary>
    /// Planta uma nova instância de um cultivo em um HoeDirt vazio, no estágio inicial.
    /// Valida: terra arada sem cultivo, sem objeto no tile e estação permitida.
    /// </summary>
    protected bool TryPlantNewCrop(GameLocation location, Vector2 tile, string seedId, IReadOnlyCollection<Season> allowedSeasons)
    {
        if (!this.TryGetHoeDirt(location, tile, out HoeDirt? dirt) || dirt == null || dirt.crop != null)
            return false;

        // Solo aquático é exclusivo de plantas Aquatic: não deve receber propagação de outras plantas.
        if (AquaticSoilManager.IsAquaticSoil(dirt))
            return false;

        if (location.objects.ContainsKey(tile))
            return false;

        if (!location.SeedsIgnoreSeasonsHere() && !allowedSeasons.Contains(location.GetSeason()))
            return false;

        if (!dirt.canPlantThisSeedHere(seedId))
            return false;

        dirt.crop = new Crop(seedId, (int)tile.X, (int)tile.Y, location);
        return true;
    }

    /// <summary>
    /// Executa a habilidade quando o dia começa na posição onde esta planta está plantada.
    /// </summary>
    public abstract void OnDayStarted(GameLocation location, Vector2 tile, HoeDirt dirt, Crop crop);

    /// <summary>Chamado uma vez pelo EventManager quando o dia começa.</summary>
    public virtual void OnDayStarted()
    {
    }

    /// <summary>Retorna true quando a habilidade consumiu a entrada do jogador.</summary>
    public virtual bool OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        return false;
    }

    public virtual void OnDayEnding(object? sender, DayEndingEventArgs e)
    {
    }

    public virtual void OnWarped(object? sender, WarpedEventArgs e)
    {
    }

    public virtual void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
    }

    public virtual void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
    }

    /// <summary>Atualização por frame; diferente de OnUpdateTicked, não é limitada a intervalos de 30 ticks.</summary>
    public virtual void OnGameUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
    }

    /// <summary>
    /// Permite que uma habilidade instale patches Harmony específicos quando o mod inicia.
    /// O padrão não faz nada; habilidades existentes não precisam ser alteradas.
    /// </summary>
    public virtual void ApplyPatches(IModHelper helper, IMonitor monitor, string modId)
    {
    }
    public virtual void OnUpdateTicked(GameLocation location, Vector2 tile, HoeDirt dirt, Crop crop)
    {
    }
}


