namespace BotanicalExpansion.NPCData;

/// <summary>
/// Condição de existência do NPC. É publicada em Data/Characters (campo UnlockConditions):
/// enquanto for falsa, o jogo não cria o NPC, que portanto não aparece em mapas,
/// agendas, calendário, loja ou menu social.
/// </summary>
public sealed class NPCUnlockData
{
    /// <summary>Game state query. Vazio significa que o NPC existe desde o início do save.</summary>
    public string Condition { get; }

    public NPCUnlockData(string condition = "")
    {
        this.Condition = condition ?? "";
    }
}
