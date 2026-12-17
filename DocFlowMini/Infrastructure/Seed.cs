namespace DocFlowMini;

internal static class Seed
{
    public static List<Document> Create()
    {
        var start = new DateTimeOffset(2025, 1, 10, 8, 0, 0, TimeSpan.Zero);
        List<Document> documents =
        [
            new(1, "Акт монтажу", 10, 1200.50m, start),
            new(2, "Рахунок №42", 20, 2500m, start),
            new(3, "Акт доставки", 10, 800.25m, start),
            new(4, "Договір оренди", 20, 4000m, start),
            new(5, "Акт звірки", null, 0m, start),
            new(6, "Рахунок №42", 10, 150.75m, start)
        ];
        foreach (var doc in documents.Where(d => d.PartnerId != null && d.Id != 1))
            doc.Sign(start.AddMinutes(10));
        documents.Single(d => d.Id == 4).MarkSent(new(DeliveryChannel.Vchasno, "VC-0004", start.AddHours(1)));
        return documents;
    }
}
