namespace ControleBancoHora.Models;

public class ResumoBancoHoras
{
    public int SaldoTotalMinutos { get; init; }

    public IReadOnlyList<ResumoDia> Dias { get; init; } = [];

    public string Status => SaldoTotalMinutos switch
    {
        > 0 => "Você está com saldo de horas",
        < 0 => "Você está devendo horas",
        _ => "Banco de horas zerado"
    };
}
