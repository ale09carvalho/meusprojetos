using ControleBancoHora.Data;
using ControleBancoHora.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<JornadaOptions>(builder.Configuration.GetSection("Jornada"));
builder.Services.AddScoped<BancoHorasCalculator>();
builder.Services.AddSingleton<AnexoStorage>();

var dataDir = Path.Combine(builder.Environment.ContentRootPath, "data");
Directory.CreateDirectory(dataDir);
var dbPath = Path.Combine(dataDir, "banco-horas.db");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}"));

builder.Services.AddRazorPages();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbSchema.EnsureUpdatedAsync(db);
    var jornada = scope.ServiceProvider.GetRequiredService<IOptions<JornadaOptions>>();
    await DiasUteisSeeder.EnsureAteHojeAsync(db, jornada);
    await HomeOfficeSeeder.EnsureDatasAsync(db, jornada);
    await DispensaMedicaSeeder.EnsureDatasAsync(db, jornada);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
