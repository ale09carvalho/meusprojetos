namespace ControleBancoHora.Services;

/// <summary>
/// Jornada padrão: 08:00–18:00 com 1h de almoço (12:00–13:00) = 8h/dia.
/// Sextas: home office 13:00–17:00 (ver <see cref="HomeOfficeSexta"/>).
/// </summary>
public class JornadaOptions
{
    public const int MinutosJornadaPadrao = 8 * 60;

    public TimeOnly EntradaPadrao { get; init; } = new(8, 0);

    public TimeOnly SaidaPadrao { get; init; } = new(18, 0);

    public TimeOnly InicioAlmocoPadrao { get; init; } = new(12, 0);

    public TimeOnly FimAlmocoPadrao { get; init; } = new(13, 0);

    public int MinutosJornada { get; init; } = MinutosJornadaPadrao;

    public HomeOfficeSextaOptions HomeOfficeSexta { get; init; } = new();

    public DispensaMedicaOptions DispensaMedica { get; init; } = new();

    public DiasUteisOptions DiasUteis { get; init; } = new();

    public List<FeriadoOptions> Feriados { get; init; } = [];

    public FeriadoOptions? ObterFeriado(DateOnly data)
        => Feriados.FirstOrDefault(f => f.Data == data);
}
