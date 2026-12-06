namespace BotanicalExpansion.EnvironmentalEffects;

using BotanicalExpansion.EnvironmentalEffects.Effects;
using BotanicalExpansion.EnvironmentalEffects.Rendering;
using BotanicalExpansion.Plants;
using BotanicalExpansion.Systems;
using BotanicalExpansion.Traits;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;

/// <summary>
/// Registra os efeitos ambientais do mod e responde às consultas das plantas.
/// Segue o padrão dos demais gerenciadores: é criado em ModEntry e registra seus eventos uma vez.
/// </summary>
public class EnvironmentalEffectManager
{
    /// <summary>Hora (formato do jogo) em que a noite começa e as flores noturnas abrem.</summary>
    public const int NightStartTime = 1800;

    /// <summary>
    /// Instância única, necessária porque os patches Harmony (métodos estáticos) das plantas
    /// precisam consultar o efeito sem receber o gerenciador por parâmetro.
    /// </summary>
    public static EnvironmentalEffectManager? Instance { get; private set; }

    private readonly PlantManager plantManager;
    private readonly List<EnvironmentalEffect> effects = new();
    private readonly MoonlightRenderer moonlightRenderer;

    public MoonlightEffect Moonlight { get; }

    public EnvironmentalEffectManager(PlantManager plantManager, BigCraftableManager bigCraftableManager)
    {
        this.plantManager = plantManager;

        this.Moonlight = new MoonlightEffect(bigCraftableManager);
        this.effects.Add(this.Moonlight);
        this.moonlightRenderer = new MoonlightRenderer(this.Moonlight);

        Instance = this;
    }

    public void RegisterEvents(IModHelper helper, IMonitor monitor)
    {
        foreach (EnvironmentalEffect effect in this.effects)
            effect.RegisterEvents(helper, monitor);

        this.moonlightRenderer.RegisterEvents(helper);
    }

    /// <summary>
    /// Indica se, para esta planta neste tile, vale a "condição de noite".
    /// - Noite de verdade: vale para todas as plantas.
    /// - Sob o luar de um Ídolo Lunar durante o dia: vale somente para plantas com a
    ///   característica Nocturnal; as demais continuam seguindo o horário normal.
    /// </summary>
    public bool IsNightFor(Crop crop, GameLocation location, Vector2 tile)
    {
        if (Game1.timeOfDay >= NightStartTime)
            return true;

        return this.plantManager.TryGetPlant(crop.netSeedIndex.Value, out BotanicalPlant? plant)
            && plant != null
            && plant.HasTrait(PlantTrait.Nocturnal)
            && this.Moonlight.IsMoonlit(location, tile);
    }
}
