namespace BotanicalExpansion.NPCs.Storyline;

using StardewValley;

/// <summary>Etapas da sequência narrativa que culmina no surgimento dos irmãos. A ordem é a da narrativa.</summary>
public enum SiblingsStage
{
    /// <summary>O jogador ainda não conheceu o Mago (cena padrão do jogo).</summary>
    WizardNotMet = 0,

    /// <summary>O Mago foi conhecido; a primeira carta será enviada em 2 ou 3 dias.</summary>
    AwaitingFirstLetter = 1,

    /// <summary>Primeira carta enviada; a cena da semente na torre está disponível.</summary>
    FirstLetterSent = 2,

    /// <summary>Cena da semente concluída; a segunda carta chega no dia seguinte.</summary>
    SeedSceneCompleted = 3,

    /// <summary>Segunda carta enviada; a cena de surgimento dos irmãos está disponível.</summary>
    SecondLetterSent = 4,

    /// <summary>Os irmãos surgiram: os NPCs e a casa passam a existir.</summary>
    SiblingsEmerged = 5
}

/// <summary>Progresso da narrativa dos irmãos, persistido por save (somente pelo anfitrião).</summary>
public class SiblingsStorylineState
{
    public SiblingsStage Stage { get; set; } = SiblingsStage.WizardNotMet;

    // Datas em dias totais do jogo (Game1.Date.TotalDays).
    public int WizardMetDay { get; set; }
    public int FirstLetterDay { get; set; }
    public int SeedSceneDay { get; set; }
    public int EmergenceDay { get; set; }

    /// <summary>Estação e dia do mês em que os irmãos surgiram: o aniversário de ambos.</summary>
    public Season? BirthSeason { get; set; }
    public int BirthDay { get; set; }

    /// <summary>Canto superior esquerdo do exterior da casa no mapa externo, escolhido uma única vez.</summary>
    public bool HouseSiteChosen { get; set; }
    public int HouseSiteX { get; set; }
    public int HouseSiteY { get; set; }
}
