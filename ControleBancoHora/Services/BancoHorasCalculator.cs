using ControleBancoHora.Models;
using Microsoft.Extensions.Options;

namespace ControleBancoHora.Services;

public class BancoHorasCalculator
{
    private readonly JornadaOptions _jornada;

    public BancoHorasCalculator(IOptions<JornadaOptions> options)
    {
        _jornada = options.Value;
    }

    /// <summary>Sexta com manhã presencial e tarde home office.</summary>
    public bool EhHomeOfficeSexta(DateOnly data)
        => _jornada.HomeOfficeSexta.ContemData(data);

    public bool UsaRegimeHomeOffice(RegistroDia registro)
        => registro.HomeOffice || EhHomeOfficeSexta(registro.Data);

    /// <summary>Meta diária permanece 8h (manhã + tarde), inclusive nas sextas.</summary>
    public int MinutosEsperados(RegistroDia registro)
        => _jornada.MinutosJornada;

    public int CalcularMinutosTrabalhados(RegistroDia registro)
    {
        var manha = DiferencaMinutos(registro.Entrada, registro.SaidaAlmoco);
        var tarde = DiferencaMinutos(registro.RetornoAlmoco, registro.Saida);
        return manha + tarde;
    }

    public ResumoDia CalcularDia(RegistroDia registro)
    {
        var trabalhados = CalcularMinutosTrabalhados(registro);
        var esperados = MinutosEsperados(registro);
        return new ResumoDia
        {
            Registro = registro,
            MinutosTrabalhados = trabalhados,
            MinutosEsperados = esperados,
            SaldoMinutos = trabalhados - esperados
        };
    }

    public ResumoBancoHoras CalcularBanco(IEnumerable<RegistroDia> registros)
    {
        var dias = registros
            .OrderByDescending(r => r.Data)
            .Select(CalcularDia)
            .ToList();

        return new ResumoBancoHoras
        {
            Dias = dias,
            SaldoTotalMinutos = dias.Sum(d => d.SaldoMinutos)
        };
    }

    public string? Validar(RegistroDia registro)
    {
        if (registro.SaidaAlmoco <= registro.Entrada)
            return "A saída para o almoço deve ser depois da entrada.";

        if (registro.RetornoAlmoco <= registro.SaidaAlmoco)
            return "O retorno do almoço deve ser depois da saída para o almoço.";

        if (registro.Saida <= registro.RetornoAlmoco)
            return "A saída do expediente deve ser depois do retorno do almoço.";

        return null;
    }

    private static int DiferencaMinutos(TimeOnly inicio, TimeOnly fim)
        => (int)(fim.ToTimeSpan() - inicio.ToTimeSpan()).TotalMinutes;
}
