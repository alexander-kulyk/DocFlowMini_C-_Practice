namespace DocFlowMini;

public sealed class Document
{
    private readonly List<DocumentEvent> history = [];
    public IReadOnlyList<DocumentEvent> History => history.AsReadOnly();
    public int Id { get; }
    public string Title { get; }
    public int? PartnerId { get; private set; }
    public decimal AmountUah { get; }
    public DocumentStatus Status { get; private set; } = DocumentStatus.Draft;
    public DateTimeOffset CreatedAtUtc { get; }
    public DateTimeOffset? SignedAtUtc { get; private set; }
    public DeliveryReceipt? Receipt { get; private set; }

    internal Document(int id, string title, int? partnerId, decimal amount, DateTimeOffset now)
    {
        Title = title.Trim();
        if (Title.Length is < 1 or > 100)
            throw new RuleException("Назва має містити від 1 до 100 символів.");
        if (amount is < 0 or > 1_000_000 || decimal.Round(amount, 2) != amount)
            throw new RuleException("Сума від 0 до 1 000 000 грн, до двох десяткових знаків.");
        if (id <= 0) throw new RuleException("ID має бути додатним.");
        Id = id;
        PartnerId = partnerId;
        AmountUah = amount;
        CreatedAtUtc = now;
        history.Add(new(EventKind.Created, now, Title));
    }

    private void RequireDraft()
    {
        if (Status != DocumentStatus.Draft)
            throw new RuleException("Ця дія доступна лише для чернетки.");
    }

    internal void AssignPartner(int partnerId)
    {
        RequireDraft();
        if (PartnerId == partnerId) return;
        PartnerId = partnerId;
        history.Add(new(EventKind.PartnerAssigned, DateTimeOffset.UtcNow, $"Контрагент №{partnerId}"));
    }

    internal void Sign(DateTimeOffset now)
    {
        RequireDraft();
        if (PartnerId is null) throw new RuleException("Спочатку призначте контрагента.");
        Status = DocumentStatus.Signed;
        SignedAtUtc = now;
        history.Add(new(EventKind.Signed, now, "Підписано"));
    }

    private void RequireSendable()
    {
        if (!Status.CanSend())
            throw new RuleException(Status == DocumentStatus.Draft
                ? "Чернетку ще не підписано" : "Вже відправлено, стару квитанцію збережено");
    }

    internal SendRequest PrepareSend()
    {
        RequireSendable();
        return new(Id, Title, PartnerId ?? throw new RuleException("Немає контрагента"), AmountUah);
    }

    internal void MarkSent(DeliveryReceipt receipt)
    {
        RequireSendable();
        Receipt = receipt;
        Status = DocumentStatus.Sent;
        history.Add(new(EventKind.Sent, receipt.SentAtUtc, $"{receipt.Channel} · {receipt.Number}"));
    }

    internal void RecordFailure(DeliveryChannel channel, string reason)
    {
        RequireSendable();
        history.Add(new(EventKind.DeliveryFailed, DateTimeOffset.UtcNow, $"{channel} · {reason}"));
    }
}
