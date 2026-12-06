namespace BotanicalExpansion.Traits;

/// <summary>Características opcionais de uma planta, independentes de sua categoria.</summary>
[Flags]
public enum PlantTrait
{
    None = 0,

    /// <summary>
    /// Planta noturna: suas habilidades e sua aparência noturna ficam ativas à noite
    /// e também durante o dia sob o luar de um efeito ambiental (ex.: Ídolo Lunar).
    /// </summary>
    Nocturnal = 1
}
