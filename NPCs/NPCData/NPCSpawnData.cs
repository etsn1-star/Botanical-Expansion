namespace BotanicalExpansion.NPCData;

using Microsoft.Xna.Framework;

public sealed class NPCSpawnData
{
    public string Location { get; }
    public Point Tile { get; }
    public string Direction { get; }

    public NPCSpawnData(string location, Point tile, string direction = "down")
    {
        if (string.IsNullOrWhiteSpace(location))
            throw new ArgumentException("A localização inicial do NPC não pode ser vazia.", nameof(location));

        this.Location = location;
        this.Tile = tile;
        this.Direction = direction;
    }
}
