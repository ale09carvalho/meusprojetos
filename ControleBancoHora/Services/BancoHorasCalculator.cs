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
        if (registro.DispensaMedica || registro.CompensacaoBancoHoras || registro.PendenteLancamento)
            return 0;

        if (UsaRegimeHomeOffice(registro))
        {
            var manha = DiferencaMinutos(registro.Entrada, registro.SaidaAlmoco);
            return manha + MinutosHomeOffice;
        }

        // Expediente integral: o almoço entra sempre como 1h, mesmo se o ponto registrar mais ou menos.
        var presenca = DiferencaMinutos(registro.Entrada, registro.Saida);
        return Math.Max(0, presenca - MinutosAlmoco);
    }

    /// <summary>Almoço fixo do expediente integral (padrão 12:00–13:00).</summary>
    public int MinutosAlmoco
        => DiferencaMinutos(_jornada.InicioAlmocoPadrao, _jornada.FimAlmocoPadrao);

    /// <summary>Tarde de home office da sexta: expediente fixo (ex.: 13:00–17:00), não depende do ponto.</summary>
    public int MinutosHomeOffice
        => DiferencaMinutos(_jornada.HomeOfficeSexta.Inicio, _jornada.HomeOfficeSexta.Fim);

    public ResumoDia CalcularDia(RegistroDia registro)
    {
        var feriado = _jornada.ObterFeriado(registro.Data);
        if (feriado is not null)
        {
            return new ResumoDia
            {
                Registro = registro,
                Feriado = feriado.Descricao,
                PontoFacultativo = feriado.PontoFacultativo
            };
        }

        // Compensação autorizada (Diex etc.): usa a jornada do banco (−8h).
        if (registro.CompensacaoBancoHoras)
        {
            var esperadosComp = MinutosEsperados(registro);
            return new ResumoDia
            {
                Registro = registro,
                MinutosTrabalhados = 0,
                MinutosEsperados = esperadosComp,
                SaldoMinutos = -esperadosComp
            };
        }

        // Pendente / justificado: neutro — não altera o banco de horas.
        if (registro.DispensaMedica || registro.PendenteLancamento)
        {
            return new ResumoDia
            {
                Registro = registro,
                MinutosTrabalhados = 0,
                MinutosEsperados = 0,
                SaldoMinutos = 0
            };
        }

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
            // Soma só dias com ponto; justificados já saem com SaldoMinutos = 0.
            SaldoTotalMinutos = dias.Where(d => !d.NaoContaNoBanco).Sum(d => d.SaldoMinutos)
        };
    }

    public string? Validar(RegistroDia registro)
    {
        if (registro.DispensaMedica)
        {
            if (string.IsNullOrWhiteSpace(registro.Observacao))
                return "Informe a justificativa da dispensa médica.";
            return null;
        }

        if (registro.CompensacaoBancoHoras)
        {
            if (string.IsNullOrWhiteSpace(registro.Observacao))
                return "Informe a justificativa da compensação (ex.: número do Diex).";
            return null;
        }

        if (registro.SaidaAlmoco <= registro.Entrada)
            return "A saída para o almoço deve ser depois da entrada.";

        // Sexta HO: só a manhã presencial tem ponto; a tarde é expediente fixo.
        if (!UsaRegimeHomeOffice(registro))
        {
            if (registro.RetornoAlmoco <= registro.SaidaAlmoco)
                return "O retorno do almoço deve ser depois da saída para o almoço.";

            if (registro.Saida <= registro.RetornoAlmoco)
                return "A saída do expediente deve ser depois do retorno do almoço.";
        }

        return null;
    }

    /// <summary>Na sexta HO, grava a tarde como o expediente fixo de home office.</summary>
    public void AjustarHorariosHomeOffice(RegistroDia registro)
    {
        if (registro.DispensaMedica || registro.CompensacaoBancoHoras || !UsaRegimeHomeOffice(registro))
            return;

        registro.HomeOffice = true;
        registro.RetornoAlmoco = _jornada.HomeOfficeSexta.Inicio;
        registro.Saida = _jornada.HomeOfficeSexta.Fim;
    }

    private static int DiferencaMinutos(TimeOnly inicio, TimeOnly fim)
        => (int)(fim.ToTimeSpan() - inicio.ToTimeSpan()).TotalMinutes;
}
