using ControleBancoHora.Models;
using ControleBancoHora.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ControleBancoHora.Data;

public static class HomeOfficeSeeder
{
    public static async Task EnsureDatasAsync(AppDbContext db, IOptions<JornadaOptions> jornadaOptions)
    {
        var jornada = jornadaOptions.Value;
        var ho = jornada.HomeOfficeSexta;
        if (!ho.Ativo || ho.Datas.Count == 0)
            return;

        foreach (var data in ho.Datas.Distinct())
        {
            var existente = await db.Registros.FirstOrDefaultAsync(r => r.Data == data);
            if (existente is null)
            {
                db.Registros.Add(CriarRegistroSexta(data, jornada));
                continue;
            }

            // Corrige registros antigos (só 13h–17h) para manhã presencial + tarde HO.
            existente.HomeOffice = true;
            existente.Entrada = jornada.EntradaPadrao;
            existente.SaidaAlmoco = jornada.InicioAlmocoPadrao;
            existente.RetornoAlmoco = ho.Inicio;
            existente.Saida = ho.Fim;
            if (string.IsNullOrWhiteSpace(existente.Observacao) ||
                existente.Observacao.Contains("Home office", StringComparison.OrdinalIgnoreCase) ||
                existente.Observacao.Contains("home office", StringComparison.OrdinalIgnoreCase))
            {
                existente.Observacao = ho.ObservacaoPadrao;
            }
        }

        await db.SaveChangesAsync();
    }

    private static RegistroDia CriarRegistroSexta(DateOnly data, JornadaOptions jornada)
    {
        var ho = jornada.HomeOfficeSexta;
        return new RegistroDia
        {
            Data = data,
            Entrada = jornada.EntradaPadrao,
            SaidaAlmoco = jornada.InicioAlmocoPadrao,
            RetornoAlmoco = ho.Inicio,
            Saida = ho.Fim,
            HomeOffice = true,
            Observacao = ho.ObservacaoPadrao
        };
    }
}
