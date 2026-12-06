namespace BotanicalExpansion.EnvironmentalEffects;

using StardewModdingAPI;

/// <summary>
/// Base de um efeito ambiental: algo que altera as condições do mundo numa região
/// (ex.: o luar do Ídolo Lunar). O EnvironmentalEffectManager registra os efeitos
/// e chama RegisterEvents uma única vez no início do mod.
/// </summary>
public abstract class EnvironmentalEffect
{
    public abstract string Id { get; }

    /// <summary>Permite ao efeito assinar eventos do SMAPI (ex.: para manter caches).</summary>
    public virtual void RegisterEvents(IModHelper helper, IMonitor monitor)
    {
    }
}
