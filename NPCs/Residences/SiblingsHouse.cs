namespace BotanicalExpansion.NPCs.Residences;

using Microsoft.Xna.Framework;

/// <summary>Residência dos irmãos: uma casinha na Floresta Cindersap, perto da Torre do Mago.</summary>
public static class SiblingsHouse
{
    public const string LocationName = "Expedito.BotanicalExpansion_SiblingsHouse";

    public static readonly ResidenceDefinition Definition = new()
    {
        LocationName = LocationName,
        DisplayName = "Casinha dos Irmãos",
        InteriorMapFile = "assets/SiblingsHouse_interior.tmx",
        ExteriorMapFile = "assets/SiblingsHouse_exterior.tmx",
        ExteriorSize = new Point(6, 5),
        ExteriorDoorOffset = new Point(2, 4),
        InteriorExitTiles = new[] { new Point(7, 12), new Point(8, 12) },
        InteriorArrivalTile = new Point(7, 11),
        OutdoorLocationName = "Forest",
        AnchorLocationName = "WizardHouse",
        SearchRadius = 18
    };
}
