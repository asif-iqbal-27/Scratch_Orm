using System.Text;
using MiniOrm.Data;
using MiniOrm.Models;
using Npgsql;

namespace MiniOrm.Migrations.Commands;

public class MigrationRunner
{
    private readonly string _connStr;
    private readonly string _migrationsDir;

    // All entity types managed by the ORM — add new ones here
    private static readonly Type[] EntityTypes = { typeof(Product), typeof(Order) };

    public MigrationRunner(string connStr)
    {
        _connStr       = connStr;
        _migrationsDir = Path.Combine(AppContext.BaseDirectory, "Migrations");
        Directory.CreateDirectory(_migrationsDir);
    }

    public void Add(string name)
    {
        string timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        string fileName  = $"{timestamp}_{name}.sql";
        string filePath  = Path.Combine(_migrationsDir, fileName);

        var sb = new StringBuilder();
        sb.AppendLine("-- up");

        foreach (var type in EntityTypes)
        {
            var meta = TypeMapper.BuildMetadata(type);
            sb.AppendLine(GenerateCreateTable(meta));
        }

        sb.AppendLine();
        sb.AppendLine("-- down");

        foreach (var type in EntityTypes)
        {
            var meta = TypeMapper.BuildMetadata(type);
            sb.AppendLine($"DROP TABLE IF EXISTS {meta.TableName};");
        }

        File.WriteAllText(filePath, sb.ToString());
        Console.WriteLine($"Created migration: {fileName}");
        Console.WriteLine($"Location: {filePath}");
    }

    public void Apply()
    {
        EnsureMigrationsTable();

        var applied = GetAppliedMigrations();
        var files   = GetMigrationFiles();
        var pending = files.Where(f => !applied.Contains(Path.GetFileName(f))).OrderBy(f => f).ToList();

        if (!pending.Any())
        {
            Console.WriteLine("No pending migrations.");
            return;
        }

        foreach (var file in pending)
        {
            string fileName = Path.GetFileName(file);
            Console.WriteLine($"Applying: {fileName}");

            string content = File.ReadAllText(file);
            string upSql   = ExtractSection(content, "up", "down");

            using var conn = new NpgsqlConnection(_connStr);
            conn.Open();
            using var tx = conn.BeginTransaction();

            try
            {
                using var cmd = new NpgsqlCommand(upSql, conn, tx);
                cmd.ExecuteNonQuery();

                using var record = new NpgsqlCommand(
                    "INSERT INTO __migrations (name, applied_at) VALUES (@n, @t)", conn, tx);
                record.Parameters.AddWithValue("@n", fileName);
                record.Parameters.AddWithValue("@t", DateTime.UtcNow);
                record.ExecuteNonQuery();

                tx.Commit();
                Console.WriteLine($"  ✓ Applied: {fileName}");
            }
            catch (Exception ex)
            {
                tx.Rollback();
                Console.WriteLine($"  ✗ Failed: {ex.Message}");
                break;
            }
        }
    }

    public void List()
    {
        EnsureMigrationsTable();

        var applied = GetAppliedMigrations();
        var files   = GetMigrationFiles().OrderBy(f => f).ToList();

        if (!files.Any())
        {
            Console.WriteLine("No migration files found.");
            return;
        }

        Console.WriteLine("Migrations:");
        foreach (var file in files)
        {
            string name   = Path.GetFileName(file);
            string status = applied.Contains(name) ? "[applied]" : "[pending]";
            Console.WriteLine($"  {status}  {name}");
        }
    }

    public void Rollback()
    {
        EnsureMigrationsTable();

        string? last = GetLastAppliedMigration();
        if (last == null)
        {
            Console.WriteLine("Nothing to roll back.");
            return;
        }

        string filePath = Path.Combine(_migrationsDir, last);
        if (!File.Exists(filePath))
        {
            Console.WriteLine($"Migration file not found: {last}");
            return;
        }

        Console.WriteLine($"Rolling back: {last}");

        string content = File.ReadAllText(filePath);
        string downSql = ExtractSection(content, "down", null);

        using var conn = new NpgsqlConnection(_connStr);
        conn.Open();
        using var tx = conn.BeginTransaction();

        try
        {
            using var cmd = new NpgsqlCommand(downSql, conn, tx);
            cmd.ExecuteNonQuery();

            using var del = new NpgsqlCommand(
                "DELETE FROM __migrations WHERE name = @n", conn, tx);
            del.Parameters.AddWithValue("@n", last);
            del.ExecuteNonQuery();

            tx.Commit();
            Console.WriteLine($"  ✓ Rolled back: {last}");
        }
        catch (Exception ex)
        {
            tx.Rollback();
            Console.WriteLine($"  ✗ Failed: {ex.Message}");
        }
    }


    private string GenerateCreateTable(EntityMetadata meta)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"CREATE TABLE IF NOT EXISTS {meta.TableName} (");

        var allCols = meta.AllColumns;
        for (int i = 0; i < allCols.Count; i++)
        {
            var col   = allCols[i];
            string sep = i < allCols.Count - 1 ? "," : "";
            sb.AppendLine($"  {col.ColumnName} {col.PostgresType}{sep}");
        }

        sb.AppendLine(");");
        return sb.ToString();
    }

    private void EnsureMigrationsTable()
    {
        using var conn = new NpgsqlConnection(_connStr);
        conn.Open();
        using var cmd = new NpgsqlCommand(@"
            CREATE TABLE IF NOT EXISTS __migrations (
                id         SERIAL PRIMARY KEY,
                name       TEXT NOT NULL,
                applied_at TIMESTAMP NOT NULL
            );", conn);
        cmd.ExecuteNonQuery();
    }

    private HashSet<string> GetAppliedMigrations()
    {
        var set = new HashSet<string>();
        using var conn = new NpgsqlConnection(_connStr);
        conn.Open();
        using var cmd    = new NpgsqlCommand("SELECT name FROM __migrations", conn);
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) set.Add(reader.GetString(0));
        return set;
    }

    private string? GetLastAppliedMigration()
    {
        using var conn = new NpgsqlConnection(_connStr);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            "SELECT name FROM __migrations ORDER BY applied_at DESC LIMIT 1", conn);
        var result = cmd.ExecuteScalar();
        return result as string;
    }

    private List<string> GetMigrationFiles() =>
        Directory.GetFiles(_migrationsDir, "*.sql").ToList();

    private static string ExtractSection(string content, string startMarker, string? endMarker)
    {
        string start = $"-- {startMarker}";
        int startIdx = content.IndexOf(start, StringComparison.OrdinalIgnoreCase);
        if (startIdx < 0) return "";

        startIdx += start.Length;

        if (endMarker != null)
        {
            string end    = $"-- {endMarker}";
            int endIdx    = content.IndexOf(end, startIdx, StringComparison.OrdinalIgnoreCase);
            return endIdx >= 0
                ? content[startIdx..endIdx].Trim()
                : content[startIdx..].Trim();
        }

        return content[startIdx..].Trim();
    }
}