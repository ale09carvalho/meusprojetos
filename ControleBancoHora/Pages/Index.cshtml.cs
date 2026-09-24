using ControleBancoHora.Data;
using ControleBancoHora.Models;
using ControleBancoHora.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ControleBancoHora.Pages;

public class IndexModel(
    AppDbContext db,
    BancoHorasCalculator calculator,
    AnexoStorage anexos,
    IOptions<JornadaOptions> jornadaOptions) : PageModel
{
    public ResumoBancoHoras Banco { get; private set; } = new();

    public int MinutosJornada { get; private set; }

    public HomeOfficeSextaOptions HomeOfficeSexta { get; private set; } = new();

    /// <summary>Primeiro dia de cada arquivo de anexo compartilhado por um período.</summary>
    public Dictionary<string, DateOnly> InicioPorAnexo { get; private set; } = [];

    public Dictionary<string, int> DiasPorAnexo { get; private set; } = [];

    [TempData]
    public string? Mensagem { get; set; }

    public async Task OnGetAsync()
    {
        MinutosJornada = jornadaOptions.Value.MinutosJornada;
        HomeOfficeSexta = jornadaOptions.Value.HomeOfficeSexta;

        // Garante que cada dia útil até hoje já apareça para lançar as horas.
        await DiasUteisSeeder.EnsureAteHojeAsync(db, jornadaOptions);
        await DispensaMedicaSeeder.EnsureDatasAsync(db, jornadaOptions);

        var registros = await db.Registros.AsNoTracking().ToListAsync();
        Banco = calculator.CalcularBanco(registros);

        var porAnexo = registros
            .Where(r => !string.IsNullOrWhiteSpace(r.AnexoArquivo))
            .GroupBy(r => r.AnexoArquivo!)
            .ToList();
        InicioPorAnexo = porAnexo.ToDictionary(g => g.Key, g => g.Min(r => r.Data));
        DiasPorAnexo = porAnexo.ToDictionary(g => g.Key, g => g.Count());
    }

    public async Task<IActionResult> OnGetAnexoAsync(int id)
    {
        var registro = await db.Registros.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (registro is null || string.IsNullOrWhiteSpace(registro.AnexoArquivo))
            return NotFound();

        var caminho = anexos.ObterCaminho(registro.AnexoArquivo);
        if (caminho is null)
            return NotFound();

        var contentType = Path.GetExtension(caminho).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => "application/octet-stream"
        };

        var nomeDownload = registro.AnexoNomeOriginal ?? registro.AnexoArquivo;
        return PhysicalFile(caminho, contentType, nomeDownload);
    }

    public async Task<IActionResult> OnPostExcluirAnexoAsync(int id)
    {
        var registro = await db.Registros.FindAsync(id);
        if (registro is null || string.IsNullOrWhiteSpace(registro.AnexoArquivo))
            return RedirectToPage();

        var arquivo = registro.AnexoArquivo;
        var vinculados = await db.Registros.Where(r => r.AnexoArquivo == arquivo).ToListAsync();
        foreach (var r in vinculados)
        {
            r.AnexoArquivo = null;
            r.AnexoNomeOriginal = null;
        }
        await db.SaveChangesAsync();
        anexos.Excluir(arquivo);

        Mensagem = vinculados.Count > 1
            ? $"Anexo excluído de {vinculados.Count} dias do período ({vinculados.Min(r => r.Data):dd/MM/yyyy} a {vinculados.Max(r => r.Data):dd/MM/yyyy})."
            : $"Anexo de {registro.Data:dd/MM/yyyy} excluído.";
        return RedirectToPage();
    }
}
