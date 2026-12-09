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
        ExteriorSize = new Point(10, 8),
        ExteriorDoorOffset = new Point(5, 6),
        InteriorExitTiles = new[] { new Point(4, 24) },
        InteriorArrivalTile = new Point(4, 23),
        OutdoorLocationName = "Forest",
        AnchorLocationName = "WizardHouse",
        SearchRadius = 18
    };
}
