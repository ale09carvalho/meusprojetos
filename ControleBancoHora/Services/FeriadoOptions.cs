namespace ControleBancoHora.Services;

/// <summary>Dia sem expediente: não conta no banco de horas.</summary>
public class FeriadoOptions
{
    public DateOnly Data { get; init; }

    public string Descricao { get; init; } = "Feriado";

    /// <summary>
    /// Ponto facultativo do calendário oficial: também sem expediente e fora do banco,
    /// com rótulo distinto do feriado nacional.
    /// </summary>
    public bool PontoFacultativo { get; init; }
}
