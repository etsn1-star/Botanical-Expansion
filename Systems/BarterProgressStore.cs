namespace BotanicalExpansion.Systems;

using StardewValley;

/// <summary>
/// Persistência do progresso de escambo. O índice da etapa atual de cada receita fica no modData do
/// jogador (Farmer.modData): é salvo junto com o save, sincronizado no multiplayer e isolado por jogador.
/// Uma chave por (loja, semente): receitas diferentes nunca interferem entre si.
/// </summary>
public class BarterProgressStore
{
    private readonly string modId;

    public BarterProgressStore(string modId)
    {
        this.modId = modId;
    }

    private string KeyFor(string shopId, string seedId) => $"{this.modId}/Barter/{shopId}/{seedId}";

    /// <summary>Etapa atual (0 = primeiro ingrediente). Valores ausentes, inválidos ou fora da faixa viram 0.</summary>
    public int GetStep(Farmer player, string shopId, string seedId, int stepCount)
    {
        if (player.modData.TryGetValue(this.KeyFor(shopId, seedId), out string? raw)
            && int.TryParse(raw, out int step)
            && step >= 0 && step < stepCount)
        {
            return step;
        }

        return 0;
    }

    public void SetStep(Farmer player, string shopId, string seedId, int step)
    {
        string key = this.KeyFor(shopId, seedId);
        if (step <= 0)
            player.modData.Remove(key); // etapa 0 = estado inicial: não guarda nada
        else
            player.modData[key] = step.ToString();
    }
}
