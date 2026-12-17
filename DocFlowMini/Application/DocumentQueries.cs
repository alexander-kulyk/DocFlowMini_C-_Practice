namespace DocFlowMini;

public record Filter(DocumentStatus? Status = null, int? PartnerId = null, string Text = "");
public record Row(int Id, string Title, int? PartnerId, string? Partner, decimal AmountUah,
    DocumentStatus Status, DeliveryReceipt? Receipt, DateTimeOffset CreatedAtUtc, DateTimeOffset? SignedAtUtc);
public record Total(int Count, decimal AmountUah);
public record Report(IReadOnlyList<Row> Rows, Dictionary<DocumentStatus, Total> Groups, Total Total);
public record Page<T>(List<T> Items, int Number, int Pages);

public static class DocumentQueries
{
    public static Report Build(IEnumerable<Document> documents, Filter filter, Func<int, string> partnerName)
    {
        var query = documents.Where(d => filter.Status == null || d.Status == filter.Status)
            .Where(d => filter.PartnerId == null || d.PartnerId == filter.PartnerId)
            .Where(d => d.Title.Contains(filter.Text.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(d => d.Id);
        var rows = query.Select(d => new Row(d.Id, d.Title, d.PartnerId,
            d.PartnerId is int id ? partnerName(id) : null, d.AmountUah,
            d.Status, d.Receipt, d.CreatedAtUtc, d.SignedAtUtc)).ToList();
        var groups = Enum.GetValues<DocumentStatus>().ToDictionary(status => status,
            status => Summarize(rows.Where(r => r.Status == status)));
        return new(rows, groups, Summarize(rows));
    }

    private static Total Summarize(IEnumerable<Row> rows) => new(rows.Count(), rows.Sum(r => r.AmountUah));

    public static Page<T> GetPage<T>(IReadOnlyList<T> source, int number)
    {
        const int size = 3;
        int pages = (source.Count + size - 1) / size;
        if (number < 1 || number > Math.Max(1, pages)) throw new ArgumentOutOfRangeException(nameof(number));
        return new(source.Skip((number - 1) * size).Take(size).ToList(), number, pages);
    }
}
