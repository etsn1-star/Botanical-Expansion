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
        ExteriorSize = new Point(9, 8),
        ExteriorDoorOffset = new Point(4, 7),
        InteriorExitTiles = new[] { new Point(15, 23), new Point(16, 23) },
        InteriorArrivalTile = new Point(15, 22),
        OutdoorLocationName = "Forest",
        AnchorLocationName = "WizardHouse",
        SearchRadius = 18
    };
}
