namespace ControleBancoHora.Services;

public class AnexoStorage
{
    private static readonly HashSet<string> ExtensoesPermitidas =
        new(StringComparer.OrdinalIgnoreCase) { ".pdf", ".jpg", ".jpeg", ".png" };

    public const long TamanhoMaximoBytes = 5 * 1024 * 1024; // 5 MB

    private readonly string _pasta;

    public AnexoStorage(IWebHostEnvironment env)
    {
        _pasta = Path.Combine(env.ContentRootPath, "data", "anexos");
        Directory.CreateDirectory(_pasta);
    }

    public string Pasta => _pasta;

    public static string? Validar(IFormFile? arquivo)
    {
        if (arquivo is null || arquivo.Length == 0)
            return null;

        if (arquivo.Length > TamanhoMaximoBytes)
            return "O anexo deve ter no máximo 5 MB.";

        var ext = Path.GetExtension(arquivo.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !ExtensoesPermitidas.Contains(ext))
            return "Anexo permitido: PDF, JPG ou PNG.";

        return null;
    }

    public async Task<(string NomeOriginal, string NomeArquivo)> SalvarAsync(IFormFile arquivo, DateOnly data)
    {
        var ext = Path.GetExtension(arquivo.FileName).ToLowerInvariant();
        var nomeArquivo = $"{data:yyyyMMdd}_{Guid.NewGuid():N}{ext}";
        var caminho = Path.Combine(_pasta, nomeArquivo);

        await using var stream = File.Create(caminho);
        await arquivo.CopyToAsync(stream);

        return (Path.GetFileName(arquivo.FileName), nomeArquivo);
    }

    public void Excluir(string? nomeArquivo)
    {
        if (string.IsNullOrWhiteSpace(nomeArquivo))
            return;

        var caminho = Path.Combine(_pasta, Path.GetFileName(nomeArquivo));
        if (File.Exists(caminho))
            File.Delete(caminho);
    }

    public string? ObterCaminho(string? nomeArquivo)
    {
        if (string.IsNullOrWhiteSpace(nomeArquivo))
            return null;

        var caminho = Path.Combine(_pasta, Path.GetFileName(nomeArquivo));
        return File.Exists(caminho) ? caminho : null;
    }
}
