namespace ControleBancoHora.Models;

public class ResumoDia
{
    public required RegistroDia Registro { get; init; }

    public int MinutosTrabalhados { get; init; }

    public int MinutosEsperados { get; init; }

    public int SaldoMinutos { get; init; }

    /// <summary>Descrição do dia sem expediente (feriado ou ponto facultativo).</summary>
    public string? Feriado { get; init; }

    public bool PontoFacultativo { get; init; }

    public bool EhFeriado => Feriado is not null;

    public string RotuloSemExpediente => PontoFacultativo ? "Ponto facultativo" : "Feriado";

    public bool EhCompensacao => !EhFeriado && Registro.CompensacaoBancoHoras;

    public bool AJustificar =>
        !EhFeriado && Registro.DispensaMedica && string.IsNullOrWhiteSpace(Registro.AnexoArquivo);

    public bool ALancar => !EhFeriado && !EhCompensacao && Registro.PendenteLancamento;

    /// <summary>Dia sem ponto a exibir (feriado, dispensa, compensação ou pendente).</summary>
    public bool SemPonto =>
        EhFeriado || Registro.DispensaMedica || EhCompensacao || Registro.PendenteLancamento;

    /// <summary>Saldo devedor exibido, mas compensado pela justificativa de saída antecipada.</summary>
    public bool SaldoAbonado => !SemPonto && Registro.SaidaAntecipadaJustificada && SaldoMinutos < 0;

    /// <summary>Não entra no cálculo do banco de horas (compensação entra e desconta).</summary>
    public bool NaoContaNoBanco =>
        EhFeriado || Registro.DispensaMedica || Registro.PendenteLancamento || SaldoAbonado;

    public string Status
    {
        get
        {
            if (EhFeriado)
                return $"{RotuloSemExpediente} (não conta)";

            if (EhCompensacao)
                return "Compensação de banco de horas";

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
