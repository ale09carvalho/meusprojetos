using ControleBancoHora.Models;
using Microsoft.EntityFrameworkCore;

namespace ControleBancoHora.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<RegistroDia> Registros => Set<RegistroDia>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RegistroDia>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Data).IsUnique();
            entity.Property(e => e.Observacao).HasMaxLength(500);
            entity.Property(e => e.AnexoNomeOriginal).HasMaxLength(260);
            entity.Property(e => e.AnexoArquivo).HasMaxLength(260);
        });
    }
}
