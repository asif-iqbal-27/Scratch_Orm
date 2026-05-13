using Npgsql;

namespace MiniOrm.Data;

public class DbSet<T> where T : new()
{
    private readonly string _connectionString;
    private readonly EntityMetadata _meta;

    public DbSet(string connectionString)
    {
        _connectionString = connectionString;
        _meta = TypeMapper.BuildMetadata<T>();
    }

    public int Insert(T entity)
    {
        var cols   = _meta.Columns; // non-PK columns
        var names  = string.Join(", ", cols.Select(c => c.ColumnName));
        var params_ = string.Join(", ", cols.Select((c, i) => $"@p{i}"));

        string sql = $"INSERT INTO {_meta.TableName} ({names}) VALUES ({params_}) RETURNING id";

        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(sql, conn);

        for (int i = 0; i < cols.Count; i++)
        {
            object? value = cols[i].Property.GetValue(entity);
            cmd.Parameters.AddWithValue($"@p{i}", value ?? DBNull.Value);
        }

        var result = cmd.ExecuteScalar();
        return Convert.ToInt32(result);
    }

    public T? FindById(int id)
    {
        string sql = $"SELECT * FROM {_meta.TableName} WHERE id = @id";

        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", id);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return default;

        return MapRow(reader);
    }

    public IEnumerable<T> GetAll()
    {
        string sql = $"SELECT * FROM {_meta.TableName}";
        var results = new List<T>();

        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd    = new NpgsqlCommand(sql, conn);
        using var reader = cmd.ExecuteReader();

        while (reader.Read())
            results.Add(MapRow(reader));

        return results;
    }

    public void Update(T entity)
    {
        var cols     = _meta.Columns;
        var setClauses = string.Join(", ", cols.Select((c, i) => $"{c.ColumnName} = @p{i}"));
        string sql   = $"UPDATE {_meta.TableName} SET {setClauses} WHERE id = @pkVal";

        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(sql, conn);

        for (int i = 0; i < cols.Count; i++)
        {
            object? value = cols[i].Property.GetValue(entity);
            cmd.Parameters.AddWithValue($"@p{i}", value ?? DBNull.Value);
        }

        object? pkValue = _meta.PrimaryKey.Property.GetValue(entity);
        cmd.Parameters.AddWithValue("@pkVal", pkValue ?? DBNull.Value);

        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        string sql = $"DELETE FROM {_meta.TableName} WHERE id = @id";

        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    private T MapRow(NpgsqlDataReader reader)
    {
        var obj = new T();

        foreach (var col in _meta.AllColumns)
        {
            int ordinal;
            try { ordinal = reader.GetOrdinal(col.ColumnName); }
            catch { continue; }

            if (reader.IsDBNull(ordinal))
            {
                col.Property.SetValue(obj, null);
            }
            else
            {
                object rawVal = reader.GetValue(ordinal);
                // Convert to the declared property type (handles boxing mismatches)
                Type targetType = Nullable.GetUnderlyingType(col.Property.PropertyType)
                                  ?? col.Property.PropertyType;
                object converted = Convert.ChangeType(rawVal, targetType);
                col.Property.SetValue(obj, converted);
            }
        }

        return obj;
    }
}