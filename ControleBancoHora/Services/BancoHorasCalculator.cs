using ControleBancoHora.Models;
using Microsoft.Extensions.Options;

namespace ControleBancoHora.Services;

public class BancoHorasCalculator
{
    private readonly int _minutosJornada;

    public BancoHorasCalculator(IOptions<JornadaOptions> options)
    {
        _minutosJornada = options.Value.MinutosJornada;
    }

    public int CalcularMinutosTrabalhados(RegistroDia registro)
    {
        var manha = DiferencaMinutos(registro.Entrada, registro.SaidaAlmoco);
        var tarde = DiferencaMinutos(registro.RetornoAlmoco, registro.Saida);
        return manha + tarde;
    }

    public ResumoDia CalcularDia(RegistroDia registro)
    {
        var trabalhados = CalcularMinutosTrabalhados(registro);
        return new ResumoDia
        {
            Registro = registro,
            MinutosTrabalhados = trabalhados,
            SaldoMinutos = trabalhados - _minutosJornada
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
