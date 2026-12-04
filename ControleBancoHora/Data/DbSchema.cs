using Microsoft.EntityFrameworkCore;

namespace ControleBancoHora.Data;

public static class DbSchema
{
    public static async Task EnsureUpdatedAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        await EnsureColumnAsync(db, "Registros", "AnexoNomeOriginal", "TEXT NULL");
        await EnsureColumnAsync(db, "Registros", "AnexoArquivo", "TEXT NULL");
        await EnsureColumnAsync(db, "Registros", "HomeOffice", "INTEGER NOT NULL DEFAULT 0");
        await EnsureColumnAsync(db, "Registros", "DispensaMedica", "INTEGER NOT NULL DEFAULT 0");
        await EnsureColumnAsync(db, "Registros", "SaidaAntecipadaJustificada", "INTEGER NOT NULL DEFAULT 0");
        await EnsureColumnAsync(db, "Registros", "CompensacaoBancoHoras", "INTEGER NOT NULL DEFAULT 0");
    }

    private static async Task EnsureColumnAsync(AppDbContext db, string table, string column, string sqlType)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        if (command.Connection!.State != System.Data.ConnectionState.Open)
            await command.Connection.OpenAsync();

        command.CommandText = $"PRAGMA table_info({table})";
        var exists = false;
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
                {
                    exists = true;
                    break;
                }
            }
        }

        if (exists)
            return;

        // Nomes controlados pelo código (não são entrada do usuário).
#pragma warning disable EF1002
        await db.Database.ExecuteSqlRawAsync($"ALTER TABLE {table} ADD COLUMN {column} {sqlType}");
#pragma warning restore EF1002
    }
}
