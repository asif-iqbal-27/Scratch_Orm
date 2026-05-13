using MiniOrm.Attributes;
using MiniOrm.Data;
using MiniOrm.Models;


var connStr = "Host=localhost;Port=5432;Database=miniorm_db;Username=postgres;Password=1234";

Console.WriteLine("MiniORM Demo\n");

Console.WriteLine("Step 1: Entities defined with [Table], [Column], [PrimaryKey] attributes ✓");

Console.WriteLine("Step 2: Creating AppDbContext...");
var db = new AppDbContext(connStr);

if (!db.CanConnect())
{
    Console.WriteLine("ERROR: Cannot connect to PostgreSQL. Check MINIORM_CONN.");
    return;
}
Console.WriteLine("       Connected to PostgreSQL ✓\n");

Console.WriteLine("Step 3: (Run 'dotnet run -- migrations apply' in MiniOrm.Migrations first)");
Console.WriteLine("        Assuming tables already exist...\n");

Console.WriteLine("Step 4: Inserting products...");

var keyboard = new Product { Name = "Keyboard", Price = 89.99m, Discount = null, InStock = true };
int keyboardId = db.Products.Insert(keyboard);
Console.WriteLine($"        Inserted Product Id={keyboardId}, Name=Keyboard, Discount=NULL ✓");

var mouse = new Product { Name = "Mouse", Price = 49.99m, Discount = 5.00m, InStock = true };
int mouseId = db.Products.Insert(mouse);
Console.WriteLine($"        Inserted Product Id={mouseId}, Name=Mouse, Discount=5.00 ✓");

var monitor = new Product { Name = "Monitor", Price = 299.99m, Discount = null, InStock = false };
int monitorId = db.Products.Insert(monitor);
Console.WriteLine($"        Inserted Product Id={monitorId}, Name=Monitor, InStock=false ✓\n");

Console.WriteLine("Step 5: CRUD operations...");

var found = db.Products.FindById(keyboardId);
if (found != null)
    Console.WriteLine($"        FindById({keyboardId}) → Name={found.Name}, Price={found.Price}, Discount={found.Discount?.ToString() ?? "NULL"} ✓");

found!.Price = 79.99m;
found.Discount = 10.00m;
db.Products.Update(found);
var updated = db.Products.FindById(keyboardId);
Console.WriteLine($"        Updated  ({keyboardId}) → Price={updated!.Price}, Discount={updated.Discount} ✓");

var all = db.Products.GetAll().ToList();
Console.WriteLine($"\n        GetAll() → {all.Count} product(s):");
foreach (var p in all)
    Console.WriteLine($"          [{p.Id}] {p.Name,-10} ${p.Price,7} | Discount={p.Discount?.ToString() ?? "NULL",-6} | InStock={p.InStock}");

db.Products.Delete(keyboardId);
db.Products.Delete(mouseId);
db.Products.Delete(monitorId);
var remaining = db.Products.GetAll().ToList();
Console.WriteLine($"\n        Deleted all inserted products. Remaining: {remaining.Count} ✓");

Console.WriteLine("\n=== Demo complete ✓ ===");