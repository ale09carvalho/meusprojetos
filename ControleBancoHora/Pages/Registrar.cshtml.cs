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

    /// <summary>Último dia do período coberto pelo mesmo atestado (dispensa médica).</summary>
    [BindProperty]
    public DateOnly? AplicarAte { get; set; }

    public const int MaxDiasPeriodo = 90;

    public int OutrosDiasComMesmoAnexo { get; private set; }

    public string? Erro { get; set; }

    public bool Editando => Input.Id.HasValue;

    public bool LancamentoPendente { get; private set; }

    public string? AnexoAtual => Input.AnexoNomeOriginal;

    public bool DiaHomeOffice =>
        !Input.DispensaMedica &&
        !Input.CompensacaoBancoHoras &&
        (calculator.EhHomeOfficeSexta(Input.Data) || Input.HomeOffice);

    public HomeOfficeSextaOptions HomeOfficeSexta => _jornada.HomeOfficeSexta;

    public string ObservacaoDispensaPadrao => _jornada.DispensaMedica.ObservacaoPadrao;

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is null)
        {
            var hoje = DateOnly.FromDateTime(DateTime.Today);
            Input = CriarInputPadrao(hoje);
            LancamentoPendente = false;
            return Page();
        }

        var registro = await db.Registros.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (registro is null)
            return NotFound();

        if (registro.PendenteLancamento)
        {
            Input = CriarInputPadrao(registro.Data);
            Input.Id = registro.Id;
            Input.AnexoNomeOriginal = registro.AnexoNomeOriginal;
            Input.AnexoArquivo = registro.AnexoArquivo;
            LancamentoPendente = true;
        }
        else
        {
            Input = InputModel.FromEntity(registro);
            LancamentoPendente = false;
        }

        if (!string.IsNullOrWhiteSpace(registro.AnexoArquivo))
        {
            OutrosDiasComMesmoAnexo = await db.Registros
                .CountAsync(r => r.AnexoArquivo == registro.AnexoArquivo && r.Id != registro.Id);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (Input.CompensacaoBancoHoras)
            Input.DispensaMedica = false;

        if (Input.DispensaMedica || Input.CompensacaoBancoHoras)
        {
            Input.HomeOffice = false;
            Input.SaidaAntecipadaJustificada = false;
            Input.Entrada = default;
            Input.SaidaAlmoco = default;
            Input.RetornoAlmoco = default;
            Input.Saida = default;
            ModelState.Remove("Input.Entrada");
            ModelState.Remove("Input.SaidaAlmoco");
            ModelState.Remove("Input.RetornoAlmoco");
            ModelState.Remove("Input.Saida");
        }
        else if (calculator.EhHomeOfficeSexta(Input.Data))
        {
            Input.HomeOffice = true;
        }

        if (!ModelState.IsValid)
            return Page();

        var validacaoAnexo = AnexoStorage.Validar(ArquivoAnexo);
        if (validacaoAnexo is not null)
        {
            Erro = validacaoAnexo;
            return Page();
        }

        var registro = Input.ToEntity();
        calculator.AjustarHorariosHomeOffice(registro);
        Input.RetornoAlmoco = registro.RetornoAlmoco;
        Input.Saida = registro.Saida;
        Input.HomeOffice = registro.HomeOffice;

        if (registro.DispensaMedica && string.IsNullOrWhiteSpace(registro.Observacao))
            registro.Observacao = _jornada.DispensaMedica.ObservacaoPadrao;
        else if (registro.HomeOffice && string.IsNullOrWhiteSpace(registro.Observacao))
            registro.Observacao = _jornada.HomeOfficeSexta.ObservacaoPadrao;

        var validacao = calculator.Validar(registro);
        if (validacao is not null)
        {
            Erro = validacao;
            return Page();
        }

        if (registro.DispensaMedica && AplicarAte is { } ate)
        {
            if (ate < registro.Data)
            {
                Erro = "A data final do período deve ser igual ou posterior à data do dia.";
                return Page();
            }

            if (ate.DayNumber - registro.Data.DayNumber > MaxDiasPeriodo)
            {
                Erro = $"O período do atestado pode ter no máximo {MaxDiasPeriodo} dias.";
                return Page();
            }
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
            existente.HomeOffice = registro.HomeOffice;
            existente.DispensaMedica = registro.DispensaMedica;
            existente.SaidaAntecipadaJustificada = registro.SaidaAntecipadaJustificada;
            existente.CompensacaoBancoHoras = registro.CompensacaoBancoHoras;
            existente.Observacao = registro.Observacao;
            salvo = existente;
        }

        var arquivosSubstituidos = new List<string>();

        if (RemoverAnexo && !string.IsNullOrWhiteSpace(salvo.AnexoArquivo))
        {
            arquivosSubstituidos.Add(salvo.AnexoArquivo);
            salvo.AnexoArquivo = null;
            salvo.AnexoNomeOriginal = null;
        }

        if (ArquivoAnexo is not null && ArquivoAnexo.Length > 0)
        {
            if (!string.IsNullOrWhiteSpace(salvo.AnexoArquivo))
                arquivosSubstituidos.Add(salvo.AnexoArquivo);

            var (nomeOriginal, nomeArquivo) = await anexos.SalvarAsync(ArquivoAnexo, salvo.Data);
            salvo.AnexoNomeOriginal = nomeOriginal;
            salvo.AnexoArquivo = nomeArquivo;
        }

        var diasNoPeriodo = 0;
        if (salvo.DispensaMedica && AplicarAte is { } fimPeriodo && fimPeriodo > salvo.Data)
            diasNoPeriodo = await AplicarPeriodoAsync(salvo, fimPeriodo, arquivosSubstituidos);

        await db.SaveChangesAsync();

        foreach (var arquivo in arquivosSubstituidos.Distinct())
        {
            if (!await db.Registros.AnyAsync(r => r.AnexoArquivo == arquivo))
                anexos.Excluir(arquivo);
        }

        var resumo = calculator.CalcularDia(salvo);
        TempData["Mensagem"] = salvo.CompensacaoBancoHoras
            ? $"Compensação de {salvo.Data:dd/MM/yyyy} salva. Descontado: {TempoHelper.FormatarMinutos(resumo.SaldoMinutos)} do banco."
            : salvo.DispensaMedica
            ? $"Dispensa médica de {salvo.Data:dd/MM/yyyy} salva. Situação: {resumo.Status}." +
              (diasNoPeriodo > 0 ? $" Mesmo atestado aplicado a mais {diasNoPeriodo} dia(s) até {AplicarAte:dd/MM/yyyy}." : "")
            : $"Dia {salvo.Data:dd/MM/yyyy} salvo. Trabalhado: {TempoHelper.FormatarDuracao(resumo.MinutosTrabalhados)}. " +
              $"Saldo: {TempoHelper.FormatarMinutos(resumo.SaldoMinutos)} ({resumo.Status}).";

        return RedirectToPage("/Index");
    }

    /// <summary>
    /// Replica a dispensa (justificativa + mesmo arquivo de anexo) nos dias úteis seguintes até <paramref name="fim"/>.
    /// Dias com ponto lançado e feriados não são alterados.
    /// </summary>
    private async Task<int> AplicarPeriodoAsync(RegistroDia origem, DateOnly fim, List<string> arquivosSubstituidos)
    {
        var inicio = origem.Data.AddDays(1);
        var existentes = await db.Registros
            .Where(r => r.Data >= inicio && r.Data <= fim)
            .ToDictionaryAsync(r => r.Data);

        var aplicados = 0;
        for (var data = inicio; data <= fim; data = data.AddDays(1))
        {
            if (data.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday || _jornada.ObterFeriado(data) is not null)
                continue;

            if (!existentes.TryGetValue(data, out var dia))
            {
                dia = new RegistroDia { Data = data };
                db.Registros.Add(dia);
            }
            else if (!dia.DispensaMedica && !dia.PendenteLancamento)
            {
                continue;
            }

            dia.DispensaMedica = true;
            dia.HomeOffice = false;
            dia.Entrada = default;
            dia.SaidaAlmoco = default;
            dia.RetornoAlmoco = default;
            dia.Saida = default;
            dia.Observacao = origem.Observacao;

            if (!string.IsNullOrWhiteSpace(origem.AnexoArquivo))
            {
                if (!string.IsNullOrWhiteSpace(dia.AnexoArquivo) && dia.AnexoArquivo != origem.AnexoArquivo)
                    arquivosSubstituidos.Add(dia.AnexoArquivo);

                dia.AnexoArquivo = origem.AnexoArquivo;
                dia.AnexoNomeOriginal = origem.AnexoNomeOriginal;
            }

            aplicados++;
        }

        return aplicados;
    }

    private InputModel CriarInputPadrao(DateOnly data)
    {
        if (calculator.EhHomeOfficeSexta(data))
        {
            var ho = _jornada.HomeOfficeSexta;
            return new InputModel
            {
                Data = data,
                Entrada = _jornada.EntradaPadrao,
                SaidaAlmoco = _jornada.InicioAlmocoPadrao,
                RetornoAlmoco = ho.Inicio,
                Saida = ho.Fim,
                HomeOffice = true,
                Observacao = ho.ObservacaoPadrao
            };
        }

        return new InputModel
        {
            Data = data,
            Entrada = _jornada.EntradaPadrao,
            SaidaAlmoco = _jornada.InicioAlmocoPadrao,
            RetornoAlmoco = _jornada.FimAlmocoPadrao,
            Saida = _jornada.SaidaPadrao
        };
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

        [Display(Name = "Tarde home office")]
        public bool HomeOffice { get; set; }

        [Display(Name = "Dispensa médica")]
        public bool DispensaMedica { get; set; }

        [Display(Name = "Saída antecipada justificada (saldo devedor não entra no banco)")]
        public bool SaidaAntecipadaJustificada { get; set; }

        [Display(Name = "Compensação de banco de horas")]
        public bool CompensacaoBancoHoras { get; set; }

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
            HomeOffice = HomeOffice,
            DispensaMedica = DispensaMedica && !CompensacaoBancoHoras,
            SaidaAntecipadaJustificada = SaidaAntecipadaJustificada && !DispensaMedica && !CompensacaoBancoHoras,
            CompensacaoBancoHoras = CompensacaoBancoHoras,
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
            HomeOffice = r.HomeOffice,
            DispensaMedica = r.DispensaMedica,
            SaidaAntecipadaJustificada = r.SaidaAntecipadaJustificada,
            CompensacaoBancoHoras = r.CompensacaoBancoHoras,
            Observacao = r.Observacao,
            AnexoNomeOriginal = r.AnexoNomeOriginal,
            AnexoArquivo = r.AnexoArquivo
        };
    }
}
