using System.Reflection;
using Npgsql;

namespace MiniOrm.Data;

public abstract class DbContext
{
    protected readonly string ConnectionString;

    protected DbContext(string connectionString)
    {
        ConnectionString = connectionString;
        InitializeDbSets();
    }

    private void InitializeDbSets()
    {
        var props = GetType()
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType.IsGenericType &&
                        p.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>));

        foreach (var prop in props)
        {
            Type entityType = prop.PropertyType.GetGenericArguments()[0];
            Type dbSetType  = typeof(DbSet<>).MakeGenericType(entityType);
            object dbSet    = Activator.CreateInstance(dbSetType, ConnectionString)!;
            prop.SetValue(this, dbSet);
        }
    }

    public bool CanConnect()
    {
        try
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            return true;
        }
        catch { return false; }
    }
}