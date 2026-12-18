namespace BotanicalExpansion.Plants;

using BotanicalExpansion.Abilities;
using BotanicalExpansion.Categories;
using BotanicalExpansion.Data;
using StardewValley;
using BotanicalExpansion.Shops;

/// <summary>Planta outonal que produz uma peça de xadrez aleatória a cada colheita.</summary>
public sealed class Xadrezal : BotanicalPlant
{
    public const string SeedItemId = "XadrezalSeeds";
    public const string PawnItemId = "XadrezalPawn";
    public const string KnightItemId = "XadrezalKnight";
    public const string BishopItemId = "XadrezalBishop";
    public const string RookItemId = "XadrezalRook";
    public const string QueenItemId = "XadrezalQueen";
    public const string KingItemId = "XadrezalKing";

    private const string MatureTextureName = "Xadrezal_madura";

    private static readonly HarvestData Pawn = new(
        id: PawnItemId,
        displayName: "Peão",
        description: "Uma peça simples, cultivada em vez de esculpida. Silas promete não perdê-la desta vez.",
        price: 25,
        spriteIndex: 1,
        produceType: ProduceType.Basic);

    private static readonly HarvestData Knight = new(
        id: KnightItemId,
        displayName: "Cavalo",
        description: "Uma peça de movimentos peculiares. A Bruxa garante que não nasceu de um cavalo de verdade.",
        price: 80,
        spriteIndex: 2,
        produceType: ProduceType.Basic);

    private static readonly HarvestData Bishop = new(
        id: BishopItemId,
        displayName: "Bispo",
        description: "Uma peça de formas elegantes. Silas afirma que esta ainda estava faltando em seu tabuleiro.",
        price: 80,
        spriteIndex: 3,
        produceType: ProduceType.Basic);

    private static readonly HarvestData Rook = new(
        id: RookItemId,
        displayName: "Torre",
        description: "Uma peça robusta, embora suas raízes não tenham ajudado muito na construção.",
        price: 140,
        spriteIndex: 4,
        produceType: ProduceType.Basic);

    private static readonly HarvestData Queen = new(
        id: QueenItemId,
        displayName: "Dama",
        description: "A peça mais versátil do tabuleiro. Selene recomenda que Silas não a deixe dando sopa.",
        price: 250,
        spriteIndex: 5,
        produceType: ProduceType.Basic);

    private static readonly HarvestData King = new(
        id: KingItemId,
        displayName: "Rei",
        description: "A peça mais importante do jogo. A Bruxa recomenda que Silas cuide melhor desta.",
        price: 500,
        spriteIndex: 6,
        produceType: ProduceType.Basic);

    // Pesos provisórios sugeridos para a distribuição: peão 40%, cavalo/bispo 17%,
    // torre 12%, dama 9% e rei 5%. A soma é 100, então os pesos também são percentuais.
    private static readonly HarvestPoolData PiecePool = new(
        new HarvestPoolEntry(Pawn, 40),
        new HarvestPoolEntry(Knight, 17),
        new HarvestPoolEntry(Bishop, 17),
        new HarvestPoolEntry(Rook, 12),
        new HarvestPoolEntry(Queen, 9),
        new HarvestPoolEntry(King, 5));

    public Xadrezal()
        : base(
            id: "Xadrezal",
            category: PlantCategory.Mystic,
            seed: new SeedData(
                id: SeedItemId,
                displayName: "Sementes de Xadrezal",
                description: "Depois de perder uma aposta para Silas, Selene pediu ajuda à Bruxa. O resultado foi uma planta que produz peças de xadrez aleatórias. Cresce no outono em 8 dias e volta a produzir a cada 2 dias.",
                price: 250,
                spriteIndex: 0,
                 trade: new ShopTradeData(
                    NightSeedShop.DefaultShopId,
                    new TradeStepData("(O)709", 10),   //Madeira de lei
                    new TradeStepData("(O)338", 5),   // quartzo refinado
                    new TradeStepData("(O)335", 5),  // barra de ferro
                    new TradeStepData("(O)769", 3))  // essencia nula

                ),
            harvest: Pawn,
            growth: new GrowthData(
                seasons: new[] { Season.Fall },
                daysInPhase: new[] { 1, 1, 2, 2, 2 }, // 8 dias até amadurecer.
                regrowDays: 2,
                spriteIndex: 0,
                matureTextureName: MatureTextureName),
            randomHarvestPool: PiecePool)
    {
        this.Ability = new XadrezalAbility(
            this.SeedId,
            PiecePool,
            MatureTextureName);
    }
}
