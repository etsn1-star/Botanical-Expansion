namespace BotanicalExpansion.Furniture.Abilities;

/// <summary>Configuração de interação para um móvel que não pode ser removido.</summary>
public sealed class FixedDecorAbility : FurnitureAbility
{
    public IReadOnlyList<string> Messages { get; }

    public FixedDecorAbility(params string[] messages)
    {
        string[] safeMessages = messages?
            .Where(message => !string.IsNullOrWhiteSpace(message))
            .ToArray() ?? Array.Empty<string>();

        this.Messages = safeMessages.Length > 0
            ? Array.AsReadOnly(safeMessages)
            : Array.AsReadOnly(new[]
            {
                "Uma peça antiga fixada ao chão. Não parece possível removê-la."
            });
    }
}
