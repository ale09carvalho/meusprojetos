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

    public string? Observacao { get; set; }
}
