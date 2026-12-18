namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Objects;
using BotanicalExpansion.Objects.Definitions;

/// <summary>Catálogo central das definições de objetos comuns do mod.</summary>
public sealed class ObjectManager
{
    private readonly List<BotanicalObject> objects = new();
    private readonly Dictionary<string, BotanicalObject> byId =
        new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<BotanicalObject> Objects => this.objects;

    public ObjectManager()
    {
        this.AddObject(new EntomologicalFertilizer());
    }

    private void AddObject(BotanicalObject botanicalObject)
    {
        ArgumentNullException.ThrowIfNull(botanicalObject);

        if (!this.byId.TryAdd(botanicalObject.Id, botanicalObject))
        {
            throw new InvalidOperationException(
                $"Já existe um objeto do Botanical Expansion com o ID '{botanicalObject.Id}'.");
        }

        this.objects.Add(botanicalObject);
    }

    public bool TryGetObject(string id, out BotanicalObject? botanicalObject)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            botanicalObject = null;
            return false;
        }

        return this.byId.TryGetValue(id, out botanicalObject);
    }
}
