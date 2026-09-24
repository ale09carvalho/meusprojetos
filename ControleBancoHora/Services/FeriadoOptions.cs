namespace ControleBancoHora.Services;

/// <summary>Feriado sem expediente: não conta no banco de horas.</summary>
public class FeriadoOptions
{
    public DateOnly Data { get; init; }

    public string Descricao { get; init; } = "Feriado";
}
