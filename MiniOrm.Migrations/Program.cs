using MiniOrm.Migrations.Commands;

string connStr = Environment.GetEnvironmentVariable("MINIORM_CONN")
    ?? throw new InvalidOperationException(
        "MINIORM_CONN environment variable not set.\n" +
        "Example: export MINIORM_CONN=\"Host=localhost;Port=5432;Database=miniorm_db;Username=postgres;Password=yourpassword\"");

if (args.Length < 2 || args[0].ToLower() != "migrations")
{
    PrintUsage();
    return;
}

var runner  = new MigrationRunner(connStr);
string cmd  = args[1].ToLower();

switch (cmd)
{
    case "add":
        if (args.Length < 3)
        {
            Console.WriteLine("Usage: dotnet run -- migrations add <MigrationName>");
            return;
        }
        runner.Add(args[2]);
        break;

    case "apply":
        runner.Apply();
        break;

    case "list":
        runner.List();
        break;

    case "rollback":
        runner.Rollback();
        break;

    default:
        Console.WriteLine($"Unknown command: '{cmd}'");
        PrintUsage();
        break;
}

static void PrintUsage()
{
    Console.WriteLine("MiniOrm.Migrations CLI");
    Console.WriteLine("Usage:");
    Console.WriteLine("  dotnet run -- migrations add <Name>   Generate a new migration file");
    Console.WriteLine("  dotnet run -- migrations apply        Apply all pending migrations");
    Console.WriteLine("  dotnet run -- migrations list         List all migrations with status");
    Console.WriteLine("  dotnet run -- migrations rollback     Revert the last applied migration");
}