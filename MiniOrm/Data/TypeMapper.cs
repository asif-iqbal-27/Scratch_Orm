using System.Reflection;
using MiniOrm.Attributes;

namespace MiniOrm.Data;

public static class TypeMapper
{
    public static string GetPostgresType(Type type, bool isPrimaryKey)
    {
        if (isPrimaryKey) return "SERIAL PRIMARY KEY";

        bool isNullable = false;
        Type coreType = type;

        Type? underlyingNullable = Nullable.GetUnderlyingType(type);
        if (underlyingNullable != null)
        {
            isNullable = true;
            coreType = underlyingNullable;
        }
        else if (!type.IsValueType)
        {
            coreType = type;
            isNullable = false; 
        }

        string pgType = coreType switch
        {
            _ when coreType == typeof(int)      => "INTEGER",
            _ when coreType == typeof(long)     => "BIGINT",
            _ when coreType == typeof(float)    => "REAL",
            _ when coreType == typeof(double)   => "DOUBLE PRECISION",
            _ when coreType == typeof(decimal)  => "NUMERIC",
            _ when coreType == typeof(bool)     => "BOOLEAN",
            _ when coreType == typeof(DateTime) => "TIMESTAMP",
            _ when coreType == typeof(Guid)     => "UUID",
            _ when coreType == typeof(string)   => "TEXT",
            _ => throw new NotSupportedException($"Type '{coreType.Name}' is not supported by TypeMapper.")
        };

        string nullability = isNullable ? "NULL" : "NOT NULL";
        return $"{pgType} {nullability}";
    }

    public static EntityMetadata BuildMetadata<T>()
    {
        return BuildMetadata(typeof(T));
    }

    public static EntityMetadata BuildMetadata(Type entityType)
    {
        var tableAttr = entityType.GetCustomAttribute<TableAttribute>()
            ?? throw new InvalidOperationException($"Type '{entityType.Name}' missing [Table] attribute.");

        var metadata = new EntityMetadata { TableName = tableAttr.Name };

        var nullabilityCtx = new NullabilityInfoContext();

        foreach (var prop in entityType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var pkAttr  = prop.GetCustomAttribute<PrimaryKeyAttribute>();
            var colAttr = prop.GetCustomAttribute<ColumnAttribute>();

            if (pkAttr == null && colAttr == null) continue;

            bool isPK = pkAttr != null;
            string colName = isPK ? "id" : colAttr!.Name;

            bool isNullable;
            Type propType = prop.PropertyType;

            if (Nullable.GetUnderlyingType(propType) != null)
            {
                isNullable = true;
            }
            else if (!propType.IsValueType)
            {
                var nullInfo = nullabilityCtx.Create(prop);
                isNullable = nullInfo.WriteState == NullabilityState.Nullable ||
                             nullInfo.ReadState  == NullabilityState.Nullable;
            }
            else
            {
                isNullable = false;
            }

            string pgType;
            if (isPK)
            {
                pgType = "SERIAL PRIMARY KEY";
            }
            else
            {
                Type coreType = Nullable.GetUnderlyingType(propType) ?? propType;

                string pgBase = coreType switch
                {
                    _ when coreType == typeof(int)      => "INTEGER",
                    _ when coreType == typeof(long)     => "BIGINT",
                    _ when coreType == typeof(float)    => "REAL",
                    _ when coreType == typeof(double)   => "DOUBLE PRECISION",
                    _ when coreType == typeof(decimal)  => "NUMERIC",
                    _ when coreType == typeof(bool)     => "BOOLEAN",
                    _ when coreType == typeof(DateTime) => "TIMESTAMP",
                    _ when coreType == typeof(Guid)     => "UUID",
                    _ when coreType == typeof(string)   => "TEXT",
                    _ => throw new NotSupportedException($"Unsupported type: {coreType.Name}")
                };

                pgType = isNullable ? $"{pgBase} NULL" : $"{pgBase} NOT NULL";
            }

            var col = new ColumnMetadata
            {
                ColumnName   = colName,
                PostgresType = pgType,
                IsNullable   = isNullable,
                IsPrimaryKey = isPK,
                Property     = prop
            };

            if (isPK) metadata.PrimaryKey = col;
            else      metadata.Columns.Add(col);
        }

        if (metadata.PrimaryKey == null)
            throw new InvalidOperationException($"Entity '{entityType.Name}' has no [PrimaryKey] property.");

        return metadata;
    }
}