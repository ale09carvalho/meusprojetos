namespace ControleBancoHora.Services;

/// <summary>
/// Sextas: manhã presencial + tarde home office (VPN) 13:00–17:00
/// conforme ADT DOC Nº 30 ao BI do DEC Nº 71, de 23 ABR 26.
/// </summary>
public class HomeOfficeSextaOptions
{
    public bool Ativo { get; init; } = true;

    /// <summary>Início do home office (tarde).</summary>
    public TimeOnly Inicio { get; init; } = new(13, 0);

    /// <summary>Fim do home office / saída da sexta.</summary>
    public TimeOnly Fim { get; init; } = new(17, 0);

    /// <summary>
    /// Datas específicas autorizadas (yyyy-MM-dd), além das sextas se TodasAsSextas=true.
    /// </summary>
    public List<DateOnly> Datas { get; init; } = [];

    /// <summary>Se true, aplica o regime em todas as sextas-feiras.</summary>
    public bool TodasAsSextas { get; init; } = true;

    public string ObservacaoPadrao { get; init; } =
        "Sexta: manhã presencial · tarde home office (VPN) 13:00–17:00 — ADT DOC Nº 30 / BI DEC Nº 71";

    public bool ContemData(DateOnly data)
    {
        if (!Ativo)
            return false;

        if (Datas.Contains(data))
            return true;

        return TodasAsSextas && data.DayOfWeek == DayOfWeek.Friday;
    }
}
