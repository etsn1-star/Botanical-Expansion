namespace BotanicalExpansion.Objects.Abilities;

using StardewModdingAPI;
using StardewModdingAPI.Events;

/// <summary>
/// Comportamento opcional de um objeto do mod. O EventManager centraliza o registro
/// dos eventos do SMAPI e encaminha cada evento às habilidades registradas.
/// </summary>
public abstract class ObjectAbility
{
    /// <summary>Aplica patches Harmony necessários ao comportamento do objeto.</summary>
    public virtual void ApplyPatches(IMonitor monitor, string modId) { }

    /// <summary>
    /// Notifica a habilidade de um clique do jogador. Retorna true quando a habilidade
    /// tratou a interação e o EventManager deve suprimir o botão.
    /// </summary>
    public virtual bool OnButtonPressed(object? sender, ButtonPressedEventArgs e) => false;
}
