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
}
