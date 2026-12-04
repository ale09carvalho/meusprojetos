namespace ControleBancoHora.Models;

/// <summary>
/// Registro diário de ponto com as 4 marcações do trabalhador.
/// </summary>
public class RegistroDia
{
    public int Id { get; set; }

    public DateOnly Data { get; set; }

    public TimeOnly Entrada { get; set; }

    public TimeOnly SaidaAlmoco { get; set; }

    public TimeOnly RetornoAlmoco { get; set; }

    public TimeOnly Saida { get; set; }

    /// <summary>
    /// Sexta-feira com tarde em home office (manhã presencial + VPN 13:00–17:00).
    /// </summary>
    public bool HomeOffice { get; set; }

    /// <summary>
    /// Ausência por dispensa médica (sem ponto; exige justificativa/atestado).
    /// </summary>
    public bool DispensaMedica { get; set; }

    /// <summary>
    /// Saída antecipada com justificativa: o saldo devedor do dia é exibido, mas não entra no banco.
    /// </summary>
    public bool SaidaAntecipadaJustificada { get; set; }

    /// <summary>
    /// Compensação de banco de horas (ex.: Diex): sem ponto e desconta a jornada do saldo.
    /// </summary>
    public bool CompensacaoBancoHoras { get; set; }

    /// <summary>
    /// Justificativa (consulta, dispensa, atestado, declaração etc.).
    /// </summary>
    public string? Observacao { get; set; }

    /// <summary>
    /// Nome original do arquivo anexado (atestado/declaração).
    /// </summary>
    public string? AnexoNomeOriginal { get; set; }

    /// <summary>
    /// Nome do arquivo salvo em data/anexos.
    /// </summary>
    public string? AnexoArquivo { get; set; }

    /// <summary>Dia útil criado automaticamente, ainda sem horários lançados.</summary>
    public bool PendenteLancamento =>
        !DispensaMedica &&
        !CompensacaoBancoHoras &&
        Entrada == default &&
        SaidaAlmoco == default &&
        RetornoAlmoco == default &&
        Saida == default;
}
