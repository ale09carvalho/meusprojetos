using System.ComponentModel.DataAnnotations;
using ControleBancoHora.Data;
using ControleBancoHora.Models;
using ControleBancoHora.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ControleBancoHora.Pages;

public class RegistrarModel(
    AppDbContext db,
    BancoHorasCalculator calculator,
    AnexoStorage anexos,
    IOptions<JornadaOptions> jornadaOptions) : PageModel
{
    private readonly JornadaOptions _jornada = jornadaOptions.Value;

    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty]
    public IFormFile? ArquivoAnexo { get; set; }

    [BindProperty]
    public bool RemoverAnexo { get; set; }

    public string? Erro { get; set; }

    public bool Editando => Input.Id.HasValue;

    public string? AnexoAtual => Input.AnexoNomeOriginal;

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is null)
        {
            Input = new InputModel
            {
                Data = DateOnly.FromDateTime(DateTime.Today),
                Entrada = _jornada.EntradaPadrao,
                SaidaAlmoco = _jornada.InicioAlmocoPadrao,
                RetornoAlmoco = _jornada.FimAlmocoPadrao,
                Saida = _jornada.SaidaPadrao
            };
            return Page();
        }

        var registro = await db.Registros.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (registro is null)
            return NotFound();

        Input = InputModel.FromEntity(registro);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var validacaoAnexo = AnexoStorage.Validar(ArquivoAnexo);
        if (validacaoAnexo is not null)
        {
            Erro = validacaoAnexo;
            return Page();
        }

        var registro = Input.ToEntity();
        var validacao = calculator.Validar(registro);
        if (validacao is not null)
        {
            Erro = validacao;
            return Page();
        }

        var duplicado = await db.Registros
            .AnyAsync(r => r.Data == registro.Data && r.Id != Input.Id);

        if (duplicado)
        {
            Erro = "Já existe um registro para esta data. Edite o dia existente.";
            return Page();
        }

        RegistroDia salvo;
        if (Input.Id is null)
        {
            db.Registros.Add(registro);
            salvo = registro;
        }
        else
        {
            var existente = await db.Registros.FindAsync(Input.Id.Value);
            if (existente is null)
                return NotFound();

            existente.Data = registro.Data;
            existente.Entrada = registro.Entrada;
            existente.SaidaAlmoco = registro.SaidaAlmoco;
            existente.RetornoAlmoco = registro.RetornoAlmoco;
            existente.Saida = registro.Saida;
            existente.Observacao = registro.Observacao;
            salvo = existente;
        }

        if (RemoverAnexo && !string.IsNullOrWhiteSpace(salvo.AnexoArquivo))
        {
            anexos.Excluir(salvo.AnexoArquivo);
            salvo.AnexoArquivo = null;
            salvo.AnexoNomeOriginal = null;
        }

        if (ArquivoAnexo is not null && ArquivoAnexo.Length > 0)
        {
            if (!string.IsNullOrWhiteSpace(salvo.AnexoArquivo))
                anexos.Excluir(salvo.AnexoArquivo);

            var (nomeOriginal, nomeArquivo) = await anexos.SalvarAsync(ArquivoAnexo, salvo.Data);
            salvo.AnexoNomeOriginal = nomeOriginal;
            salvo.AnexoArquivo = nomeArquivo;
        }

        await db.SaveChangesAsync();

        var resumo = calculator.CalcularDia(salvo);
        TempData["Mensagem"] =
            $"Dia {salvo.Data:dd/MM/yyyy} salvo. Trabalhado: {TempoHelper.FormatarDuracao(resumo.MinutosTrabalhados)}. " +
            $"Saldo: {TempoHelper.FormatarMinutos(resumo.SaldoMinutos)} ({resumo.Status}).";

        return RedirectToPage("/Index");
    }

    public class InputModel
    {
        public int? Id { get; set; }

        [Required(ErrorMessage = "Informe a data.")]
        [Display(Name = "Data")]
        [DataType(DataType.Date)]
        public DateOnly Data { get; set; }

        [Required(ErrorMessage = "Informe a entrada.")]
        [Display(Name = "Entrada")]
        [DataType(DataType.Time)]
        public TimeOnly Entrada { get; set; }

        [Required(ErrorMessage = "Informe a saída para o almoço.")]
        [Display(Name = "Saída almoço")]
        [DataType(DataType.Time)]
        public TimeOnly SaidaAlmoco { get; set; }

        [Required(ErrorMessage = "Informe o retorno do almoço.")]
        [Display(Name = "Retorno almoço")]
        [DataType(DataType.Time)]
        public TimeOnly RetornoAlmoco { get; set; }

        [Required(ErrorMessage = "Informe a saída.")]
        [Display(Name = "Saída")]
        [DataType(DataType.Time)]
        public TimeOnly Saida { get; set; }

        [Display(Name = "Observação / justificativa")]
        [StringLength(500)]
        public string? Observacao { get; set; }

        public string? AnexoNomeOriginal { get; set; }

        public string? AnexoArquivo { get; set; }

        public RegistroDia ToEntity() => new()
        {
            Id = Id ?? 0,
            Data = Data,
            Entrada = Entrada,
            SaidaAlmoco = SaidaAlmoco,
            RetornoAlmoco = RetornoAlmoco,
            Saida = Saida,
            Observacao = Observacao,
            AnexoNomeOriginal = AnexoNomeOriginal,
            AnexoArquivo = AnexoArquivo
        };

        public static InputModel FromEntity(RegistroDia r) => new()
        {
            Id = r.Id,
            Data = r.Data,
            Entrada = r.Entrada,
            SaidaAlmoco = r.SaidaAlmoco,
            RetornoAlmoco = r.RetornoAlmoco,
            Saida = r.Saida,
            Observacao = r.Observacao,
            AnexoNomeOriginal = r.AnexoNomeOriginal,
            AnexoArquivo = r.AnexoArquivo
        };
    }
}
