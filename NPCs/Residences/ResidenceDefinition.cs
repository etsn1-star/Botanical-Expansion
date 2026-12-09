namespace BotanicalExpansion.NPCs.Residences;

using Microsoft.Xna.Framework;

/// <summary>
/// Dados de uma residência de NPCs: o interior (um local próprio do jogo) e a entrada
/// no mundo (um mapa exterior colado sobre um mapa existente, sem substituí-lo).
/// </summary>
public sealed class ResidenceDefinition
{
    /// <summary>Nome do local do interior (ID único, também usado como nome do mapa em Maps/).</summary>
    public string LocationName { get; init; } = "";

    public string DisplayName { get; init; } = "";

    /// <summary>Arquivo .tmx do interior dentro do mod.</summary>
    public string InteriorMapFile { get; init; } = "";

    /// <summary>Arquivo .tmx do exterior (somente camadas Buildings/Front) dentro do mod.</summary>
    public string ExteriorMapFile { get; init; } = "";

    /// <summary>Tamanho do exterior, em tiles.</summary>
    public Point ExteriorSize { get; init; }

    /// <summary>Tile da porta, relativo ao canto superior esquerdo do exterior.</summary>
    public Point ExteriorDoorOffset { get; init; }

    /// <summary>Tiles do interior onde o jogador sai (todos levam à porta do exterior).</summary>
    public Point[] InteriorExitTiles { get; init; } = Array.Empty<Point>();

    /// <summary>Tile do interior onde o jogador chega ao entrar.</summary>
    public Point InteriorArrivalTile { get; init; }

    /// <summary>Local do mundo onde o exterior é colado.</summary>
    public string OutdoorLocationName { get; init; } = "";

    /// <summary>Local cuja porta serve de referência de proximidade para escolher o terreno.</summary>
    public string AnchorLocationName { get; init; } = "";

    /// <summary>Raio máximo, em tiles, da busca por terreno livre a partir da âncora.</summary>
    public int SearchRadius { get; init; } = 18;
}
