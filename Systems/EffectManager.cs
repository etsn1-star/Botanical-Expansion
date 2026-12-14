
namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Effects;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Buffs;

public class EffectManager
{
    private readonly string modId;

    private readonly List<BotanicalEffect> effects = new();
    private readonly Dictionary<string, BotanicalEffect> effectsById = new();
    private readonly Dictionary<string, List<BotanicalEffect>> effectsByItemId = new(StringComparer.OrdinalIgnoreCase);

    private bool wasEating;
    private string? pendingItemId;

    public IReadOnlyList<BotanicalEffect> Effects => this.effects;

    public EffectManager(string modId)
    {
        if (string.IsNullOrWhiteSpace(modId))
            throw new ArgumentException("O ID do mod não pode ser vazio.", nameof(modId));

        this.modId = modId;
        this.RegisterEffects();
    }

    private void RegisterEffects()
    {
        this.AddEffect(new ImmortalityEffect());
    }

    private void AddEffect(BotanicalEffect effect)
    {
        ArgumentNullException.ThrowIfNull(effect);

        if (this.effectsById.ContainsKey(effect.Id))
            throw new InvalidOperationException($"Já existe um efeito registrado com o ID '{effect.Id}'.");

        this.effects.Add(effect);
        this.effectsById.Add(effect.Id, effect);

        foreach (string itemId in effect.TriggerItemIds)
        {
            if (!this.effectsByItemId.TryGetValue(itemId, out List<BotanicalEffect>? list))
            {
                list = new List<BotanicalEffect>();
                this.effectsByItemId[itemId] = list;
            }

            list.Add(effect);
        }
    }

    public void RegisterEvents(IModHelper helper)
    {
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
    }

    public void ApplyEffect(Farmer player, BotanicalEffect effect)
    {
        Texture2D? iconTexture = effect.Icon != null
            ? Game1.content.Load<Texture2D>(
                effect.Icon.GetTextureAssetName(this.modId))
            : null;

        var buff = new Buff(
            id: effect.Id,
            displayName: effect.DisplayName,
            description: effect.Description,
            duration: effect.DurationMs,
            iconTexture: iconTexture,
            iconSheetIndex: effect.Icon?.SpriteIndex ?? 0
        );

        player.applyBuff(buff);
        effect.OnApplied(player);
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        this.wasEating = false;
        this.pendingItemId = null;
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady || Game1.player == null)
            return;

        Farmer player = Game1.player;

        // 1. Detecta o consumo de itens mapeados e aplica o Buff nativo.
        if (player.isEating)
        {
            this.wasEating = true;

            if (player.itemToEat != null &&
                this.effectsByItemId.ContainsKey(player.itemToEat.ItemId))
            {
                this.pendingItemId = player.itemToEat.ItemId;
            }
        }
        else if (this.wasEating)
        {
            this.wasEating = false;

            if (!string.IsNullOrWhiteSpace(this.pendingItemId) &&
                this.effectsByItemId.TryGetValue(
                    this.pendingItemId,
                    out List<BotanicalEffect>? triggeredEffects))
            {
                foreach (BotanicalEffect effect in triggeredEffects)
                    this.ApplyEffect(player, effect);
            }

            this.pendingItemId = null;
        }

        // 2. Executa a lógica contínua enquanto o buff estiver ativo.
        foreach (BotanicalEffect effect in this.effects)
        {
            if (player.buffs.IsApplied(effect.Id))
                effect.OnActiveTick(player);
        }
    }
}
