
namespace BotanicalExpansion.Effects;

using StardewValley;

public abstract class BotanicalEffect
{
    public string Id { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public int DurationMs { get; }

    public EffectIcon? Icon { get; }

    /// <summary>
    /// IDs dos itens consumíveis que disparam este efeito ao serem comidos.
    /// </summary>
    public IReadOnlyList<string> TriggerItemIds { get; }

    protected BotanicalEffect(
        string id,
        string displayName,
        string description,
        int durationMs,
        IReadOnlyList<string> triggerItemIds,
        EffectIcon? icon = null)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("O ID do efeito não pode ser vazio.", nameof(id));

        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("O nome de exibição do efeito não pode ser vazio.", nameof(displayName));

        if (durationMs <= 0)
            throw new ArgumentOutOfRangeException(nameof(durationMs), "A duração deve ser maior que zero.");

        this.Id = id;
        this.DisplayName = displayName;
        this.Description = description ?? string.Empty;
        this.DurationMs = durationMs;
        this.TriggerItemIds = triggerItemIds
            ?? throw new ArgumentNullException(nameof(triggerItemIds));

        this.Icon = icon;
    }

    /// <summary>
    /// Executado no momento em que o buff nativo é aplicado ao jogador.
    /// </summary>
    public virtual void OnApplied(Farmer player)
    {
    }

    /// <summary>
    /// Executado a cada tick enquanto este Buff estiver ativo em player.buffs.
    /// </summary>
    public virtual void OnActiveTick(Farmer player)
    {
    }
}
