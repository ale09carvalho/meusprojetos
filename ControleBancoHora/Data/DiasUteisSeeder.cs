using ControleBancoHora.Models;
using ControleBancoHora.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ControleBancoHora.Data;

public static class DiasUteisSeeder
{
    public static async Task EnsureAteHojeAsync(AppDbContext db, IOptions<JornadaOptions> jornadaOptions)
    {
        var opts = jornadaOptions.Value.DiasUteis;
        if (!opts.Ativo)
            return;

        var hoje = DateOnly.FromDateTime(DateTime.Today);
        if (hoje < opts.DataInicio)
            return;

        var existentes = await db.Registros
            .Where(r => r.Data >= opts.DataInicio && r.Data <= hoje)
            .Select(r => r.Data)
            .ToListAsync();
        var set = existentes.ToHashSet();

        for (var data = opts.DataInicio; data <= hoje; data = data.AddDays(1))
        {
            if (data.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                continue;

            if (set.Contains(data) || jornadaOptions.Value.ObterFeriado(data) is not null)
                continue;

            var homeOffice = jornadaOptions.Value.HomeOfficeSexta.ContemData(data);
            db.Registros.Add(new RegistroDia
            {
                Data = data,
                // Horários vazios = pendente de lançamento (não conta no banco).
                HomeOffice = homeOffice,
                Observacao = homeOffice ? jornadaOptions.Value.HomeOfficeSexta.ObservacaoPadrao : null
            });
        }

        await db.SaveChangesAsync();
    }
}
