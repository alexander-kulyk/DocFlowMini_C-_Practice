namespace DocFlowMini;

public enum DocumentStatus { Draft, Signed, Sent }
public enum DeliveryChannel { Ptah, Vchasno }
public enum EventKind { Created, PartnerAssigned, Signed, DeliveryFailed, Sent }
public enum Outcome { Sent, Rejected, NotFound, Failed, Cancelled }

public static class StatusExtensions
{
    public static bool CanSend(this DocumentStatus status) => status == DocumentStatus.Signed;
}

public record DocumentEvent(EventKind Kind, DateTimeOffset AtUtc, string Detail);
public record DeliveryReceipt(DeliveryChannel Channel, string Number, DateTimeOffset SentAtUtc);
public record SendRequest(int Id, string Title, int PartnerId, decimal AmountUah);
public record SendResult(int Id, Outcome Outcome, string Detail);

public class RuleException(string message) : Exception(message);
public class DocumentNotFoundException(int id) : Exception($"Такого ID немає ({id})");
public class DeliveryFailedException(string message) : Exception(message);
