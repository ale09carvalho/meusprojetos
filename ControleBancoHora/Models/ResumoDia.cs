namespace ControleBancoHora.Models;

public class ResumoDia
{
    public required RegistroDia Registro { get; init; }

    public int MinutosTrabalhados { get; init; }

    public int MinutosEsperados { get; init; }

    public int SaldoMinutos { get; init; }

    public string Status => SaldoMinutos switch
    {
        > 0 => "Saldo positivo",
        < 0 => "Devendo horas",
        _ => "Jornada completa"
    };
}
