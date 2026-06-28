# Scratch ORM (MiniOrm)

A hand-rolled mini ORM for PostgreSQL, written in C# on .NET 10. Built from scratch to demonstrate how the attribute-reflection-SQL pipeline at the heart of a real ORM (like Entity Framework Core) actually works.

---

## Features

- Attribute-based mapping (`[Table]`, `[Column]`, `[PrimaryKey]`)
- Full CRUD via a generic `DbSet<T>` — Insert, FindById, GetAll, Update, Delete
- Auto-wired `DbContext` using reflection (no manual `DbSet` instantiation)
- C# → PostgreSQL type mapping (`int`, `decimal`, `bool`, `DateTime`, `Guid`, `string`, nullable variants)
- Migration CLI: generate, apply, list, and rollback SQL migration files
- Transactions on all migration operations

---

## Project Structure

```
Scratch_Orm-main/
├── MiniOrmSolution.slnx
├── MiniOrm/                        # ORM library + demo app
│   ├── Attributes/
│   │   ├── TableAttribute.cs       # [Table("table_name")]
│   │   ├── ColumnAttribute.cs      # [Column("col_name")]
│   │   ├── PrimaryKeyAttribute.cs  # [PrimaryKey]
│   │   └── EntityMetadata.cs       # Internal schema description types
│   ├── Data/
│   │   ├── TypeMapper.cs           # Reflection engine: builds metadata + type mapping
│   │   ├── DbContext.cs            # Base context, auto-wires DbSet properties
│   │   └── DbSet.cs                # Generic CRUD engine
│   ├── Models/
│   │   ├── Product.cs              # Example entity
│   │   └── Order.cs                # Example entity
│   ├── AppDbContext.cs             # Your app's concrete DbContext
│   └── Program.cs                  # CRUD demo
└── MiniOrm.Migrations/             # Migration CLI
    ├── Commands/
    │   └── MigrationRunner.cs      # add / apply / list / rollback logic
    └── Program.cs                  # CLI entry point
```

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- A running PostgreSQL instance

---

## Getting Started

### 1. Clone the repo

```bash
git clone https://github.com/your-username/Scratch_Orm.git
cd Scratch_Orm-main
```

### 2. Set up the database

Create a PostgreSQL database:

```sql
CREATE DATABASE miniorm_db;
```

### 3. Set the connection string (Migrations project)

The migrations CLI reads from an environment variable:

```bash
export MINIORM_CONN="Host=localhost;Port=5432;Database=miniorm_db;Username=postgres;Password=yourpassword"
```

### 4. Generate and apply migrations

```bash
cd MiniOrm.Migrations

# Generate a migration file (creates SQL with CREATE TABLE statements)
dotnet run -- migrations add InitialCreate

# Apply all pending migrations to the database
dotnet run -- migrations apply
```

### 5. Run the demo app

The demo app has its connection string hardcoded in `MiniOrm/Program.cs` — update it to match yours, then:

```bash
cd ../MiniOrm
dotnet run
```

Expected output:

```
MiniORM Demo

Step 1: Entities defined with [Table], [Column], [PrimaryKey] attributes ✓
Step 2: Creating AppDbContext... Connected to PostgreSQL ✓
Step 4: Inserting products...
        Inserted Product Id=1, Name=Keyboard, Discount=NULL ✓
        Inserted Product Id=2, Name=Mouse, Discount=5.00 ✓
        Inserted Product Id=3, Name=Monitor, InStock=false ✓
Step 5: CRUD operations...
        FindById(1) → Name=Keyboard, Price=89.99, Discount=NULL ✓
        Updated  (1) → Price=79.99, Discount=10.00 ✓
        GetAll() → 3 product(s): ...
        Deleted all inserted products. Remaining: 0 ✓

=== Demo complete ✓ ===
```

---

## Migration CLI Reference

```bash
dotnet run -- migrations add <Name>    # Generate a new timestamped .sql migration file
dotnet run -- migrations apply         # Apply all pending migrations
dotnet run -- migrations list          # Show all migrations with [applied] / [pending] status
dotnet run -- migrations rollback      # Revert the last applied migration
```

Migration files are stored in `Migrations/` next to the built binary. Each file has two sections:

```sql
-- up
CREATE TABLE IF NOT EXISTS products ( ... );

-- down
DROP TABLE IF EXISTS products;
```

Applied migrations are tracked in a `__migrations` table created automatically in your database.

---

## Defining Your Own Entities

Decorate a class with `[Table]`, mark your primary key with `[PrimaryKey]`, and annotate each mapped property with `[Column]`:

```csharp
[Table("customers")]
public class Customer
{
    [PrimaryKey] public int Id { get; set; }
    [Column("name")]       public string Name      { get; set; } = "";
    [Column("email")]      public string Email     { get; set; } = "";
    [Column("balance")]    public decimal Balance  { get; set; }
    [Column("joined_at")] public DateTime JoinedAt { get; set; }
    [Column("notes")]     public string? Notes     { get; set; }  // nullable
}
```

Then add a `DbSet` property to `AppDbContext`:

```csharp
public class AppDbContext : DbContext
{
    public DbSet<Product>  Products  { get; set; } = null!;
    public DbSet<Order>    Orders    { get; set; } = null!;
    public DbSet<Customer> Customers { get; set; } = null!;  // new

    public AppDbContext(string connStr) : base(connStr) { }
}
```

And register the type in `MigrationRunner.cs` so migrations pick it up:

```csharp
private static readonly Type[] EntityTypes = {
    typeof(Product),
    typeof(Order),
    typeof(Customer),  // new
};
```

---

## Supported Type Mappings

| C# Type      | PostgreSQL Type    |
|--------------|--------------------|
| `int`        | `INTEGER`          |
| `long`       | `BIGINT`           |
| `float`      | `REAL`             |
| `double`     | `DOUBLE PRECISION` |
| `decimal`    | `NUMERIC`          |
| `bool`       | `BOOLEAN`          |
| `DateTime`   | `TIMESTAMP`        |
| `Guid`       | `UUID`             |
| `string`     | `TEXT`             |
| `T?` / `T?` | `... NULL`         |

---

## Limitations

This is a scratch/learning project — not production-ready. Missing features compared to a full ORM:

- No relationships or navigation properties (foreign keys, joins)
- No LINQ query provider
- No lazy or eager loading
- No change tracking (you manually call `Update`)
- No connection pooling configuration
- PostgreSQL only
- Primary key is always assumed to be an `int` column named `id`

---

## License

MIT
