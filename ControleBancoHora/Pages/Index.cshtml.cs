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

    [TempData]
    public string? Mensagem { get; set; }

    public async Task OnGetAsync()
    {
        MinutosJornada = jornadaOptions.Value.MinutosJornada;
        HomeOfficeSexta = jornadaOptions.Value.HomeOfficeSexta;
        var registros = await db.Registros.AsNoTracking().ToListAsync();
        Banco = calculator.CalcularBanco(registros);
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

    public async Task<IActionResult> OnPostExcluirAsync(int id)
    {
        var registro = await db.Registros.FindAsync(id);
        if (registro is not null)
        {
            anexos.Excluir(registro.AnexoArquivo);
            db.Registros.Remove(registro);
            await db.SaveChangesAsync();
            Mensagem = $"Registro de {registro.Data:dd/MM/yyyy} excluído.";
        }

        return RedirectToPage();
    }
}
