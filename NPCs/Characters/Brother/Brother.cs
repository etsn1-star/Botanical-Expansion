namespace BotanicalExpansion.NPCs.Characters.BrotherOne;

using BotanicalExpansion.NPCs.Definitions;
using Microsoft.Xna.Framework;
using StardewValley;

public class Brother : BotanicalNPC
{
    public const string NpcId = "BotanicalBrother";

    public BrotherOne()
        : base(
            id: NpcId,
            definition: new NPCDefinition(
                identity: new NPCIdentityData(
                    displayName: "", // TODO: Nome de exibição do irmão
                    gender: Gender.Male,
                    birthSeason: Season.Spring, // TODO: Estação de nascimento
                    birthDay: 1, // TODO: Dia de nascimento (1 a 28)
                    canBeRomanced: false // TODO: true se puder ser namorado/casado
                ),
                spawn: new NPCSpawnData(
                    location: "", // TODO: Nome da localização inicial (ex.: "Town", "Forest")
                    tile: new Point(0, 0), // TODO: Coordenada (X, Y) do tile inicial
                    direction: "down" // TODO: Direção inicial ("up", "down", "left", "right")
                ),
                gifts: new NPCGiftData(
                    love: $"(O)595 (O)340 (O)394 (O)238 {LunarLotus.FlowerItemId} (O)414", // TODO: IDs de itens amados (separados por espaço)
                    like: "", // TODO: IDs de itens gostados
                    dislike: "", // TODO: IDs de itens não gostados
                    hate: "", // TODO: IDs de itens odiados
                    neutral: "" // TODO: IDs de itens neutros
                )
            )
        )
    {
        // TODO: Inicializar particularidades exclusivas do BrotherOne (se houver)
    }
}