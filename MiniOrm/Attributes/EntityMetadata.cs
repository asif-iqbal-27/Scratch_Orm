using System.Reflection;

namespace MiniOrm.Data;

public class ColumnMetadata
{
    public string ColumnName { get; set; } = "";
    public string PostgresType { get; set; } = "";
    public bool IsNullable { get; set; }
    public bool IsPrimaryKey { get; set; }
    public PropertyInfo Property { get; set; } = null!;
}

public class EntityMetadata
{
    public string TableName { get; set; } = "";
    public ColumnMetadata PrimaryKey { get; set; } = null!;
    public List<ColumnMetadata> Columns { get; set; } = new();
    public List<ColumnMetadata> AllColumns => new[] { PrimaryKey }.Concat(Columns).ToList();
}