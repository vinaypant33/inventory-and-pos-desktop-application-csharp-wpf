using System.Text.Json;
using System.Text.Json.Serialization;
using Pos.Core.Models;

namespace Pos.Core.Data;

/// <summary>
/// File-backed store in a folder:
/// <c>products.json</c> (rewritten on change), and <c>movements.jsonl</c> and
/// <c>sales.jsonl</c> (append-only, one JSON object per line). Appending means a
/// crash can at worst lose the last line, never rewrite history, and the
/// journals double as an audit trail.
/// </summary>
public sealed class JournalStore : InMemoryStore
{
    private static readonly JsonSerializerOptions Json = new()
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly JsonSerializerOptions Pretty = new(Json) { WriteIndented = true };

    private readonly string _dir;
    private bool _loading;

    public JournalStore(string directory)
    {
        _dir = directory;
        Directory.CreateDirectory(directory);
        Load();
    }

    public string Folder => _dir;
    private string ProductsFile => Path.Combine(_dir, "products.json");
    private string MovementsFile => Path.Combine(_dir, "movements.jsonl");
    private string SalesFile => Path.Combine(_dir, "sales.jsonl");

    public override void Save(Product product)
    {
        base.Save(product);
        if (_loading) return;
        var tmp = ProductsFile + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(All(), Pretty));
        File.Move(tmp, ProductsFile, overwrite: true);
    }

    public override void Append(IEnumerable<StockMovement> movements)
    {
        var list = movements.ToList();
        base.Append(list);
        if (!_loading) AppendLines(MovementsFile, list);
    }

    public override void Add(Sale sale)
    {
        base.Add(sale);
        if (!_loading) AppendLines(SalesFile, new[] { sale });
    }

    private static void AppendLines<T>(string path, IEnumerable<T> items)
    {
        using var w = new StreamWriter(path, append: true);
        foreach (var item in items) w.WriteLine(JsonSerializer.Serialize(item, Json));
    }

    private void Load()
    {
        _loading = true;
        try
        {
            if (File.Exists(ProductsFile))
                foreach (var p in JsonSerializer.Deserialize<List<Product>>(File.ReadAllText(ProductsFile), Json) ?? new())
                    Save(p);
            Append(ReadLines<StockMovement>(MovementsFile));
            foreach (var s in ReadLines<Sale>(SalesFile)) Add(s);
        }
        finally
        {
            _loading = false;
        }
    }

    private static IEnumerable<T> ReadLines<T>(string path)
    {
        if (!File.Exists(path)) yield break;
        foreach (var line in File.ReadLines(path))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            T? item;
            try { item = JsonSerializer.Deserialize<T>(line, Json); }
            catch (JsonException) { continue; } // a torn last line after a crash
            if (item is not null) yield return item;
        }
    }
}
