namespace ControleBancoHora.Services;

/// <summary>
/// Intervalos de dispensa médica a pré-lançar no histórico (dias úteis).
/// </summary>
public class DispensaMedicaOptions
{
    public bool Ativo { get; init; } = true;

    public string ObservacaoPadrao { get; init; } =
        "Dispensa médica — preencher justificativa e anexar atestado/declaração.";

    public List<IntervaloDispensa> Intervalos { get; init; } = [];

    /// <summary>
    /// Datas que devem ficar livres para lançar horários (não como dispensa).
    /// </summary>
    public List<DateOnly> LiberarParaLancamento { get; init; } = [];
}

public class IntervaloDispensa
{
    public DateOnly Inicio { get; init; }

    public DateOnly Fim { get; init; }
}
