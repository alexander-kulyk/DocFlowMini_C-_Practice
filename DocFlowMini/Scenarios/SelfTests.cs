using System.Collections.Concurrent;
using static DocFlowMini.Demo;
using static DocFlowMini.DocumentStatus;
using static DocFlowMini.DeliveryChannel;

namespace DocFlowMini;

internal sealed class SpySender(IDocumentSender inner) : IDocumentSender
{
    public DeliveryChannel Channel => inner.Channel;
    public ConcurrentQueue<(int Id, CancellationToken Token)> Calls { get; } = new();

    public Task<DeliveryReceipt> SendAsync(SendRequest request, CancellationToken cancellationToken)
    {
        Calls.Enqueue((request.Id, cancellationToken));
        return inner.SendAsync(request, cancellationToken);
    }
}

internal static class SelfTests
{
    private static void Reject(Action action)
    {
        try { action(); }
        catch (RuleException) { return; }
        throw new InvalidOperationException("Очікувалася заборона операції");
    }

    private static async Task ThrowsAsync<T>(Func<Task> action) where T : Exception
    {
        try { await action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"Очікувався виняток {typeof(T).Name}");
    }

    public static async Task<int> RunAsync()
    {
        int failed = 0, count = 0;
        async Task Test(string name, Func<DocumentService, SpySender, Task> check)
        {
            count++;
            try
            {
                var spy = new SpySender(new PtahSender(0));
                var service = new DocumentService(Seed.Create(), [spy, new VchasnoSender(0)]);
                await check(service, spy);
                Console.WriteLine($"PASS {count:D2} · {name}");
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine($"FAIL {count:D2} · {name} · {ex}");
            }
        }

        await Test("Початковий стан", (s, _) =>
        {
            var r = s.Report();
            Equal(new Total(6, 8651.50m), r.Total);
            Equal((2, 3, 1), (r.Groups[Draft].Count, r.Groups[Signed].Count, r.Groups[Sent].Count));
            return Task.CompletedTask;
        });

        await Test("Створення", (s, _) =>
        {
            var d = s.Create("  Акт  ", null, 0);
            Equal(7, d.Id);
            Equal("Акт", d.Title);
            Equal(true, d.CreatedAtUtc != default);
            Equal(null, d.Receipt);
            Equal("Created", Events(d));
            return Task.CompletedTask;
        });

        await Test("Невалідні реквізити", (s, _) =>
        {
            Reject(() => s.Create(" ", null, 0));
            Reject(() => s.Create(new string('a', 101), null, 0));
            Reject(() => s.Create("А", null, -1));
            Reject(() => s.Create("А", 0, 1));
            Reject(() => s.Create("А", 99, 1));
            Reject(() => s.Create("А", null, 1.001m));
            Reject(() => s.Create("А", null, 1000001));
            Equal(6, s.Report().Total.Count);
            Equal(7, s.Create(new string('a', 100), 10, 1000000).Id);
            return Task.CompletedTask;
        });

        await Test("Формат чисел", (s, spy) =>
        {
            foreach (string value in new[] { "1200,50", "1200.50", "0" })
            {
                Equal(true, Input.TryAmount(value, out var amount));
                Equal(value == "0" ? 0m : 1200.50m, amount);
            }
            foreach (string value in new[] { "1,200.50", "abc", "1.001", "-1", "1000001" })
                Equal(false, Input.TryAmount(value, out _));
            return Task.CompletedTask;
        });

        await Test("Зміна контрагента", (s, _) =>
        {
            var d = s.Find(5);
            Reject(() => s.Sign(5));
            Equal("Created", Events(d));
            s.AssignPartner(5, 10);
            s.AssignPartner(5, 10);
            s.Sign(5);
            Reject(() => s.AssignPartner(5, 20));
            Equal(Signed, d.Status);
            Equal(10, d.PartnerId);
            Equal("Created,PartnerAssigned,Signed", Events(d));
            return Task.CompletedTask;
        });

        await Test("Захист переходів", async (s, spy) =>
        {
            Reject(() => s.Sign(2));
            await ThrowsAsync<RuleException>(() => s.SendAsync(1, Ptah));
            await ThrowsAsync<RuleException>(() => s.SendAsync(4, Ptah));
            await ThrowsAsync<RuleException>(() => s.SendAsync(2, (DeliveryChannel)99));
            Equal(0, spy.Calls.Count);
            Equal("Created", Events(s.Find(1)));
            Equal("Created,Signed", Events(s.Find(2)));
            Equal("Created,Signed,Sent", Events(s.Find(4)));
        });

        await Test("Успішна доставка", async (s, spy) =>
        {
            using var source = new CancellationTokenSource();
            var before = s.Report();
            var receipt = await s.SendAsync(2, Ptah, source.Token);
            Equal((2, source.Token), spy.Calls.Single());
            Equal("PT-0002", receipt.Number);
            Equal(receipt, s.Find(2).Receipt);
            Equal(Sent, s.Find(2).Status);
            Equal("Created,Signed,Sent", Events(s.Find(2)));
            Equal(Signed, before.Rows[1].Status);
        });

        await Test("Відмова та повтор", async (s, _) =>
        {
            var d = s.Find(3);
            await ThrowsAsync<DeliveryFailedException>(() => s.SendAsync(3, Ptah));
            Equal(Signed, d.Status);
            Equal(null, d.Receipt);
            Equal("Ptah · Тестова відмова провайдера", d.History.Last().Detail);
            await s.SendAsync(3, Vchasno);
            Equal(Sent, d.Status);
            Equal("VC-0003", d.Receipt?.Number);
            Equal("Created,Signed,DeliveryFailed,Sent", Events(d));
        });

        await Test("Скасування", async (s, spy) =>
        {
            var token = new CancellationToken(true);
            await ThrowsAsync<OperationCanceledException>(() => s.SendAsync(6, Ptah, token));
            Equal((6, token), spy.Calls.Single());
            Equal(Signed, s.Find(6).Status);
            Equal(null, s.Find(6).Receipt);
            Equal("Created,Signed", Events(s.Find(6)));
        });

        await Test("Пакет", async (s, spy) =>
        {
            await Demo.RunAsync(s, export: false);
            Equal("2,3,7", string.Join(",", spy.Calls.Select(c => c.Id)));
        });

        await Test("Некоректний пакет", async (s, spy) =>
        {
            foreach (string input in new[] { "2,abc,3", "2,,3", "1,2,3,4,5,6,7,8,9,10,11", "", "2,0" })
                await ThrowsAsync<RuleException>(() => s.SendBatchAsync(input, Ptah));
            Equal(0, spy.Calls.Count);
        });

        await Test("Фільтри", (s, _) =>
        {
            var filter = new Filter(Signed, Text: "РАХУНОК");
            Equal("2,6", Ids(s.Report(filter)));
            Equal(2650.75m, s.Report(filter).Total.AmountUah);
            Equal("6", Ids(s.Report(filter with { PartnerId = 10 })));
            return Task.CompletedTask;
        });

        await Test("Порожній результат", async (s, _) =>
        {
            await ThrowsAsync<DocumentNotFoundException>(() => s.SendAsync(99, Ptah));
            var r = s.Report(new(Text: "немає"));
            Equal(0, r.Rows.Count);
            Equal(new Total(0, 0), r.Total);
            foreach (var group in r.Groups.Values) Equal(new Total(0, 0), group);
        });

        await Test("Узагальнені сторінки", async (s, _) =>
        {
            s.Create("А", null, 0);
            Equal(7, DocumentQueries.GetPage(s.Report().Rows, 3).Items.Single().Id);
            await ThrowsAsync<DeliveryFailedException>(() => s.SendAsync(3, Ptah));
            await s.SendAsync(3, Vchasno);
            Equal(EventKind.Sent, DocumentQueries.GetPage(s.Find(3).History, 2).Items.Single().Kind);
        });

        await Test("Експорт", async (s, _) =>
        {
            var report = s.Report(new(PartnerId: 10));
            Equal("1,3,6", Ids(report));
            var directory = Directory.CreateTempSubdirectory();
            try
            {
                string path = await Exporter.SaveAsync(report, directory.FullName);
                try { await VerifyFileAsync(path, report); }
                finally { File.Delete(path); }
            }
            finally { directory.Delete(); }
        });

        Console.WriteLine($"Пройдено {count - failed}/{count} · помилок {failed}");
        return failed == 0 ? 0 : 1;
    }
}
