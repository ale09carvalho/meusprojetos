namespace ControleBancoHora.Models;

public class ResumoDia
{
    public required RegistroDia Registro { get; init; }

    public int MinutosTrabalhados { get; init; }

    public int MinutosEsperados { get; init; }

    public int SaldoMinutos { get; init; }

    /// <summary>Descrição do feriado (sem expediente), quando a data for feriado.</summary>
    public string? Feriado { get; init; }

    public bool EhFeriado => Feriado is not null;

    public bool AJustificar =>
        !EhFeriado && Registro.DispensaMedica && string.IsNullOrWhiteSpace(Registro.AnexoArquivo);

    public bool ALancar => !EhFeriado && Registro.PendenteLancamento;

    /// <summary>Dia sem ponto a exibir (feriado, dispensa ou pendente).</summary>
    public bool SemPonto => EhFeriado || Registro.DispensaMedica || Registro.PendenteLancamento;

    /// <summary>Saldo devedor exibido, mas compensado pela justificativa de saída antecipada.</summary>
    public bool SaldoAbonado => !SemPonto && Registro.SaidaAntecipadaJustificada && SaldoMinutos < 0;

    /// <summary>Não entra no cálculo do banco de horas.</summary>
    public bool NaoContaNoBanco => SemPonto || SaldoAbonado;

    public string Status
    {
        get
        {
            if (EhFeriado)
                return "Feriado (não conta)";

            if (Registro.DispensaMedica)
            {
                return AJustificar
                    ? "A justificar"
                    : "Justificado (não conta)";
            }

            if (Registro.PendenteLancamento)
                return "A lançar";

            if (SaldoAbonado)
                return "Saída antecipada justificada (não conta)";

            return SaldoMinutos switch
            {
                > 0 => "Saldo positivo",
                < 0 => "Devendo horas",
                _ => "Jornada completa"
            };
        }
    }
}
