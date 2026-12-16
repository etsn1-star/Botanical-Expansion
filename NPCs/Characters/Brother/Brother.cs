namespace BotanicalExpansion.NPCs.Characters;

using BotanicalExpansion.NPCData;
using BotanicalExpansion.NPCs.Definitions;
using BotanicalExpansion.NPCs.Residences;
using BotanicalExpansion.NPCs.Storyline;
using BotanicalExpansion.Plants;
using Microsoft.Xna.Framework;
using StardewValley;

public class Brother : BotanicalNPC
{
    public const string NpcId = "BotanicalBrother";

    public Brother()
        : base(
            id: NpcId,
            definition: new NPCDefinition(
                identity: new NPCIdentityData(
                    displayName: "Irmão", // TODO: Nome de exibição definitivo do irmão
                    gender: Gender.Male,
                    canBeRomanced: true,
                    birthdayRule: NPCBirthdayRule.OnUnlock // aniversário = dia em que surgiu no mundo
                ),
                spawn: new NPCSpawnData(
                    location: SiblingsHouse.LocationName,
                    tile: new Point(5, 15), // atrás do balcão da loja
                    direction: "down"
                ),
                content: new NPCContentData(folder: "Brother"),
                unlock: new NPCUnlockData(SiblingsStorylineManager.UnlockQuery),
                gifts: new NPCGiftData(
                    love: $"(O)595 (O)340 (O)394 (O)238 {LunarLotus.FlowerItemId} (O)414 (O){Xadrezal.KingItemId} (O){Xadrezal.QueenItemId}",
                    like: $"(O){Xadrezal.PawnItemId} (O){Xadrezal.KnightItemId} (O){Xadrezal.BishopItemId} (O){Xadrezal.RookItemId}",
                    dislike: "", // TODO: IDs de itens não gostados
                    hate: "", // TODO: IDs de itens odiados
                    neutral: "" // TODO: IDs de itens neutros
                )
            )
        )
    {
        // TODO: Inicializar particularidades exclusivas do irmão (se houver)
    }
}
