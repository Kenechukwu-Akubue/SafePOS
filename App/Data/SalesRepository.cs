using System.Text.Json;
using SafePOS.Domain;

namespace SafePOS.Data;

public sealed class SalesRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _filePath;

    public SalesRepository(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("A sales file path is required.", nameof(filePath));
        }

        _filePath = filePath;
    }

    public void Save(Sale sale)
    {
        ArgumentNullException.ThrowIfNull(sale);
        var records = LoadAll().Select(SaleRecord.FromSale).ToList();
        if (records.Any(record => record.SaleId == sale.SaleId))
        {
            throw new InvalidDataException($"Sale ID {sale.SaleId} already exists.");
        }

        records.Add(SaleRecord.FromSale(sale));
        Write(records);
    }

    public IReadOnlyList<Sale> LoadAll()
    {
        if (!File.Exists(_filePath))
        {
            return [];
        }

        List<SaleRecord>? records;
        try
        {
            records = JsonSerializer.Deserialize<List<SaleRecord>>(File.ReadAllText(_filePath), JsonOptions);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("The sales history file is not valid JSON.", exception);
        }

        if (records is null || records.Any(record => record is null))
        {
            throw new InvalidDataException("The sales history file has an invalid format.");
        }

        try
        {
            return records.Select(record => record.ToSale()).ToArray();
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException("The sales history contains invalid sale data.", exception);
        }
    }

    private void Write(List<SaleRecord> records)
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temporaryPath = $"{_filePath}.tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(records, JsonOptions));
        File.Move(temporaryPath, _filePath, overwrite: true);
    }

    private sealed class SaleRecord
    {
        public string SaleId { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public List<SaleLineRecord> Lines { get; set; } = [];
        public decimal Total { get; set; }
        public decimal AmountPaid { get; set; }
        public decimal Change { get; set; }
        public string Currency { get; set; } = "NGN";

        public static SaleRecord FromSale(Sale sale) => new()
        {
            SaleId = sale.SaleId,
            CreatedAt = sale.CreatedAt,
            Lines = sale.Lines.Select(SaleLineRecord.FromLine).ToList(),
            Total = sale.Total,
            AmountPaid = sale.AmountPaid,
            Change = sale.Change,
            Currency = sale.Currency
        };

        public Sale ToSale()
        {
            var sale = new Sale(SaleId, CreatedAt, Lines.Select(line => line.ToLine()), AmountPaid);
            if (sale.Total != Total || sale.Change != Change || sale.Currency != Currency)
            {
                throw new InvalidDataException($"Sale {SaleId} has inconsistent totals or currency.");
            }

            return sale;
        }
    }

    private sealed class SaleLineRecord
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public decimal LineTotal { get; set; }

        public static SaleLineRecord FromLine(SaleLine line) => new()
        {
            ProductId = line.ProductId,
            ProductName = line.ProductName,
            UnitPrice = line.UnitPrice,
            Quantity = line.Quantity,
            LineTotal = line.LineTotal
        };

        public SaleLine ToLine()
        {
            var line = new SaleLine(ProductId, ProductName, UnitPrice, Quantity);
            if (line.LineTotal != LineTotal)
            {
                throw new InvalidDataException($"Sale line for product {ProductId} has an inconsistent total.");
            }

            return line;
        }
    }
}
