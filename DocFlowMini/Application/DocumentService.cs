namespace DocFlowMini;

public sealed class DocumentService
{
    private readonly Dictionary<int, string> partners = new() { [10] = "Орбіта", [20] = "Вектор" };
    private readonly Dictionary<DeliveryChannel, IDocumentSender> senders = [];
    private readonly List<Document> documents;

    public DocumentService(IEnumerable<Document> initial, IEnumerable<IDocumentSender> providers)
    {
        documents = initial.ToList();
        foreach (var sender in providers)
            if (!senders.TryAdd(sender.Channel, sender))
                throw new ArgumentException($"Два відправники для каналу {sender.Channel}.");
    }

    public string PartnerName(int id) => partners.TryGetValue(id, out var name)
        ? name : throw new RuleException($"Контрагента №{id} немає.");

    public Document Find(int id) => documents.FirstOrDefault(d => d.Id == id)
        ?? throw new DocumentNotFoundException(id);

    public Report Report(Filter? filter = null) =>
        DocumentQueries.Build(documents, filter ?? new Filter(), PartnerName);

    public Document Create(string title, int? partnerId, decimal amount)
    {
        if (partnerId is int partner) PartnerName(partner);
        int id = documents.Count == 0 ? 1 : checked(documents.Max(d => d.Id) + 1);
        var doc = new Document(id, title, partnerId, amount, DateTimeOffset.UtcNow);
        documents.Add(doc);
        return doc;
    }

    public void AssignPartner(int id, int partnerId)
    {
        PartnerName(partnerId);
        Find(id).AssignPartner(partnerId);
    }

    public void Sign(int id) => Find(id).Sign(DateTimeOffset.UtcNow);

    public async Task<DeliveryReceipt> SendAsync(int id, DeliveryChannel channel, CancellationToken token = default)
    {
        var doc = Find(id);
        if (!senders.TryGetValue(channel, out var sender))
            throw new RuleException("Непідтримуваний канал.");
        var request = doc.PrepareSend();
        try
        {
            var receipt = await sender.SendAsync(request, token);
            doc.MarkSent(receipt);
            return receipt;
        }
        catch (DeliveryFailedException ex)
        {
            doc.RecordFailure(channel, ex.Message);
            throw;
        }
    }

    public async Task<SendResult[]> SendBatchAsync(string input, DeliveryChannel channel, CancellationToken token = default)
    {
        var ids = new List<int>();
        foreach (var part in input.Split(','))
        {
            if (!int.TryParse(part.Trim(), System.Globalization.NumberStyles.None, null, out int id) || id <= 0)
                throw new RuleException("Потрібні додатні ID через кому без порожніх елементів.");
            if (!ids.Contains(id)) ids.Add(id);
            if (ids.Count > 10) throw new RuleException("Дозволено до 10 різних ID.");
        }
        return await Task.WhenAll(ids.Select(id => SendOneAsync(id, channel, token)));
    }

    private async Task<SendResult> SendOneAsync(int id, DeliveryChannel channel, CancellationToken token)
    {
        try
        {
            var receipt = await SendAsync(id, channel, token);
            return new(id, Outcome.Sent, receipt.Number);
        }
        catch (DocumentNotFoundException ex) { return new(id, Outcome.NotFound, ex.Message); }
        catch (RuleException ex) { return new(id, Outcome.Rejected, ex.Message); }
        catch (DeliveryFailedException ex) { return new(id, Outcome.Failed, $"{ex.Message}, стан {Find(id).Status}"); }
        catch (OperationCanceledException) { return new(id, Outcome.Cancelled, "Скасовано"); }
    }
}
