namespace ControleBancoHora.Services;

/// <summary>
/// Garante um registro por dia útil (segunda a sexta) até hoje,
/// para lançar as horas direto no histórico.
/// </summary>
public class DiasUteisOptions
{
    public bool Ativo { get; init; } = true;

    /// <summary>Primeiro dia útil a aparecer no histórico.</summary>
    public DateOnly DataInicio { get; init; } = new(2026, 7, 1);
}
