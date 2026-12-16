namespace BotanicalExpansion.Abilities;

using System.Globalization;
using BotanicalExpansion.Data;
using StardewModdingAPI;
using StardewValley;
using StardewValley.TerrainFeatures;
using Microsoft.Xna.Framework;

/// <summary>
/// Escolhe e persiste qual peça a Xadrezal produzirá no ciclo atual.
/// A colheita e a rebrota continuam sendo inteiramente gerenciadas pelo jogo.
/// </summary>
public sealed class XadrezalAbility : PlantAbility
{
    public const string SelectedPieceKey = "Expedito.BotanicalExpansion_XadrezalPiece";
    public const string MatureFrameKey = "Expedito.BotanicalExpansion_XadrezalFrame";

    private readonly string seedId;
    private readonly HarvestPoolData piecePool;
    private readonly string matureTextureName;

    public XadrezalAbility(
        string seedId,
        HarvestPoolData piecePool,
        string matureTextureName)
    {
        this.seedId = seedId ?? throw new ArgumentNullException(nameof(seedId));
        this.piecePool = piecePool ?? throw new ArgumentNullException(nameof(piecePool));
        this.matureTextureName = matureTextureName
            ?? throw new ArgumentNullException(nameof(matureTextureName));
    }

    /// <summary>A planta chegou à fase final. Não depende de Crop.fullyGrown, que o jogo
    /// só ativa depois da primeira colheita de uma cultura com rebrota.</summary>
    internal static bool IsRipeStage(Crop crop)
    {
        return crop.phaseDays.Count > 1 && crop.currentPhase.Value >= crop.phaseDays.Count - 1;
    }

    /// <summary>Há uma peça pronta: primeira maturação ou rebrota concluída.</summary>
    internal static bool IsHarvestReady(Crop crop)
    {
        return IsRipeStage(crop)
            && (!crop.fullyGrown.Value || crop.dayOfCurrentPhase.Value <= 0);
    }

    public override void OnDayStarted(
        GameLocation location,
        Vector2 tile,
        HoeDirt dirt,
        Crop crop)
    {
        if (!IsRipeStage(crop))
            return;

        // Depois de colher, o jogo ativa fullyGrown e conta os dias de rebrota.
        // Enquanto o contador for maior que zero, não há peça.
        if (!IsHarvestReady(crop))
        {
            crop.modData.Remove(SelectedPieceKey);
            crop.modData.Remove(MatureFrameKey);
            return;
        }

        // Evita sortear novamente a cada manhã enquanto a peça atual está disponível.
        if (crop.modData.TryGetValue(SelectedPieceKey, out string? selectedId)
            && selectedId == crop.indexOfHarvest.Value
            && crop.modData.ContainsKey(MatureFrameKey))
        {
            return;
        }

        HarvestData selectedPiece = this.piecePool.Choose(Game1.random);

        // Crop.indexOfHarvest é o identificador que o método vanilla de colheita usa
        // para criar o objeto. Assim não precisamos substituir ou interceptar a colheita.
        crop.indexOfHarvest.Value = selectedPiece.Id;
        crop.modData[SelectedPieceKey] = selectedPiece.Id;

        // A spritesheet dos objetos reserva o primeiro quadro para a semente;
        // Xadrezal_madura começa diretamente pelo quadro do Peão (índice 0).
        int matureFrame = selectedPiece.SpriteIndex - 1;
        crop.modData[MatureFrameKey] = matureFrame.ToString(CultureInfo.InvariantCulture);
    }

    public override void ApplyPatches(
        IModHelper helper,
        IMonitor monitor,
        string modId)
    {
        XadrezalPatches.Apply(
            monitor,
            modId,
            this.seedId,
            this.matureTextureName);
    }
}
