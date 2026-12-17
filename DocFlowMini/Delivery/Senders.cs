namespace DocFlowMini;

public interface IDocumentSender
{
    DeliveryChannel Channel { get; }
    Task<DeliveryReceipt> SendAsync(SendRequest request, CancellationToken cancellationToken);
}

public sealed class PtahSender(int delayMs = 400) : IDocumentSender
{
    public DeliveryChannel Channel => DeliveryChannel.Ptah;

    public async Task<DeliveryReceipt> SendAsync(SendRequest request, CancellationToken cancellationToken)
    {
        await Task.Delay(delayMs, cancellationToken);
        if (request.Id == 3) throw new DeliveryFailedException("Тестова відмова провайдера");
        return new(Channel, $"PT-{request.Id:D4}", DateTimeOffset.UtcNow);
    }
}

public sealed class VchasnoSender(int delayMs = 400) : IDocumentSender
{
    public DeliveryChannel Channel => DeliveryChannel.Vchasno;

    public async Task<DeliveryReceipt> SendAsync(SendRequest request, CancellationToken cancellationToken)
    {
        await Task.Delay(delayMs, cancellationToken);
        return new(Channel, $"VC-{request.Id:D4}", DateTimeOffset.UtcNow);
    }
}
