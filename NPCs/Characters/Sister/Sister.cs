namespace BotanicalExpansion.NPCs.Characters;

using BotanicalExpansion.NPCData;
using BotanicalExpansion.NPCs.Definitions;
using BotanicalExpansion.NPCs.Residences;
using BotanicalExpansion.NPCs.Storyline;
using Microsoft.Xna.Framework;
using StardewValley;

public class Sister : BotanicalNPC
{
    public const string NpcId = "BotanicalSister";

    public Sister()
        : base(
            id: NpcId,
            definition: new NPCDefinition(
                identity: new NPCIdentityData(
                    displayName: "Irmã", // TODO: Nome de exibição definitivo da irmã
                    gender: Gender.Female,
                    canBeRomanced: true,
                    birthdayRule: NPCBirthdayRule.OnUnlock // mesmo aniversário do irmão
                ),
                spawn: new NPCSpawnData(
                    location: SiblingsHouse.LocationName,
                    tile: new Point(5, 6), // ponto inicial (quarto de Selene) na casa; a rotina de exploração virá com as agendas
                    direction: "down"
                ),
                content: new NPCContentData(folder: "Sister"),
                unlock: new NPCUnlockData(SiblingsStorylineManager.UnlockQuery)
                // TODO: presentes da irmã (NPCGiftData)
            )
        )
    {
        // TODO: Inicializar particularidades exclusivas da irmã (se houver)
    }
}
