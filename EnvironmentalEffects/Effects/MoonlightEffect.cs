namespace BotanicalExpansion.EnvironmentalEffects.Effects;

using BotanicalExpansion.BigCraftables;
using BotanicalExpansion.BigCraftables.Abilities;
using BotanicalExpansion.BigCraftables.Definitions;
using BotanicalExpansion.Systems;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

/// <summary>
/// Luar produzido pelos Ídolos Lunares colocados no mapa.
/// Responde à pergunta "este tile está sob a aura de algum ídolo?".
/// A forma da aura vem de LunarIdolAbility.
/// </summary>
public class MoonlightEffect : EnvironmentalEffect
{
    private static readonly string IdolQualifiedId = $"(BC){LunarIdol.BigCraftableId}";

    private readonly BigCraftableManager bigCraftableManager;

    // Cache dos tiles de ídolo por local. Consultado a cada quadro pelo desenho das plantas,
    // então a varredura de location.objects só é refeita quando a lista de objetos muda.
    private readonly Dictionary<GameLocation, List<Vector2>> idolCache = new();

    public MoonlightEffect(BigCraftableManager bigCraftableManager)
    {
        this.bigCraftableManager = bigCraftableManager;
    }

    public override string Id => "Moonlight";

    public override void RegisterEvents(IModHelper helper, IMonitor monitor)
    {
        helper.Events.World.ObjectListChanged += this.OnObjectListChanged;
        helper.Events.GameLoop.SaveLoaded += (_, _) => this.idolCache.Clear();
        helper.Events.GameLoop.DayStarted += (_, _) => this.idolCache.Clear();
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => this.idolCache.Clear();
    }

    private void OnObjectListChanged(object? sender, ObjectListChangedEventArgs e)
    {
        this.idolCache.Remove(e.Location);
    }

    /// <summary>Tiles onde há um Ídolo Lunar colocado no local.</summary>
    public IReadOnlyList<Vector2> GetIdolTiles(GameLocation location)
    {
        if (this.idolCache.TryGetValue(location, out List<Vector2>? cached))
            return cached;

        var tiles = new List<Vector2>();
        foreach (KeyValuePair<Vector2, StardewValley.Object> pair in location.objects.Pairs)
        {
            if (pair.Value.QualifiedItemId == IdolQualifiedId)
                tiles.Add(pair.Key);
        }

        this.idolCache[location] = tiles;
        return tiles;
    }

    /// <summary>O tile está dentro da aura de pelo menos um Ídolo Lunar do local.</summary>
    public bool IsMoonlit(GameLocation location, Vector2 tile)
    {
        if (!this.bigCraftableManager.TryGetBigCraftable(LunarIdol.BigCraftableId, out BotanicalBigCraftable? idol)
            || idol?.Ability is not LunarIdolAbility)
        {
            return false;
        }

        foreach (Vector2 idolTile in this.GetIdolTiles(location))
        {
            if (LunarIdolAbility.IsInsideAura(idolTile, tile))
                return true;
        }

        return false;
    }
}
