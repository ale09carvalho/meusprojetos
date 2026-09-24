using ControleBancoHora.Models;
using ControleBancoHora.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ControleBancoHora.Data;

public static class DispensaMedicaSeeder
{
    public static async Task EnsureDatasAsync(AppDbContext db, IOptions<JornadaOptions> jornadaOptions)
    {
        var opts = jornadaOptions.Value.DispensaMedica;
        var jornada = jornadaOptions.Value;
        if (!opts.Ativo)
            return;

        // Datas liberadas para lançar horários (saiem da dispensa).
        foreach (var data in opts.LiberarParaLancamento.Distinct())
        {
            var registro = await db.Registros.FirstOrDefaultAsync(r => r.Data == data);
            if (registro is null)
            {
                db.Registros.Add(new RegistroDia
                {
                    Data = data,
                    HomeOffice = jornada.HomeOfficeSexta.ContemData(data)
                });
                continue;
            }

            if (!registro.DispensaMedica && !registro.PendenteLancamento)
                continue; // já tem ponto lançado — não mexe

            registro.DispensaMedica = false;
            registro.HomeOffice = jornada.HomeOfficeSexta.ContemData(data);
            registro.Entrada = default;
            registro.SaidaAlmoco = default;
            registro.RetornoAlmoco = default;
            registro.Saida = default;
            if (string.Equals(registro.Observacao, opts.ObservacaoPadrao, StringComparison.Ordinal) ||
                (!string.IsNullOrWhiteSpace(registro.Observacao) &&
                 registro.Observacao.Contains("A justificar", StringComparison.OrdinalIgnoreCase)))
            {
                registro.Observacao = null;
            }
        }

        if (opts.Intervalos.Count == 0)
        {
            await db.SaveChangesAsync();
            return;
        }

        var liberadas = opts.LiberarParaLancamento.ToHashSet();
        var hoje = DateOnly.FromDateTime(DateTime.Today);

        foreach (var intervalo in opts.Intervalos)
        {
            var fim = intervalo.Fim > hoje ? hoje : intervalo.Fim;
            if (fim < intervalo.Inicio)
                continue;

            for (var data = intervalo.Inicio; data <= fim; data = data.AddDays(1))
            {
                if (data.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                    continue;

                if (liberadas.Contains(data) || jornada.ObterFeriado(data) is not null)
                    continue;

                var existente = await db.Registros.FirstOrDefaultAsync(r => r.Data == data);
                if (existente is null)
                {
                    db.Registros.Add(CriarRegistro(data, opts));
                    continue;
                }

                if (existente.DispensaMedica)
                    continue;

                if (!EhRegistroVazioOuPadraoDispensa(existente))
                    continue;

                existente.DispensaMedica = true;
                existente.HomeOffice = false;
                existente.Entrada = default;
                existente.SaidaAlmoco = default;
                existente.RetornoAlmoco = default;
                existente.Saida = default;
                if (string.IsNullOrWhiteSpace(existente.Observacao))
                    existente.Observacao = opts.ObservacaoPadrao;
            }
        }

        await db.SaveChangesAsync();
    }

    private static bool EhRegistroVazioOuPadraoDispensa(RegistroDia r)
        => r.Entrada == default && r.SaidaAlmoco == default &&
           r.RetornoAlmoco == default && r.Saida == default;

    private static RegistroDia CriarRegistro(DateOnly data, DispensaMedicaOptions opts) => new()
    {
        Data = data,
        DispensaMedica = true,
        Observacao = opts.ObservacaoPadrao
    };
}
