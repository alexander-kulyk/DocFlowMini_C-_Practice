using System.Text.Json;
using static DocFlowMini.DocumentStatus;
using static DocFlowMini.DeliveryChannel;
using static DocFlowMini.Display;

namespace DocFlowMini;

internal static class Demo
{
    public static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"Очікувалося «{expected}», отримано «{actual}»");
    }

    public static string Ids(Report report) => string.Join(",", report.Rows.Select(r => r.Id));
    public static string Events(Document doc) => string.Join(",", doc.History.Select(e => e.Kind));

    public static async Task VerifyFileAsync(string path, Report report)
    {
        using var file = JsonDocument.Parse(await File.ReadAllBytesAsync(path));
        var root = file.RootElement;
        var rows = root.GetProperty("Rows");
        Equal(report.Rows.Count, rows.GetArrayLength());
        int i = 0;
        foreach (var row in report.Rows)
        {
            var actual = rows[i++];
            Equal(row.Id, actual.GetProperty("Id").GetInt32());
            Equal(row.Title, actual.GetProperty("Title").GetString());
            Equal(row.Status.ToString(), actual.GetProperty("Status").GetString());
            Equal(row.AmountUah, actual.GetProperty("AmountUah").GetDecimal());
            if (row.Receipt != null)
                Equal(row.Receipt.Number, actual.GetProperty("Receipt").GetProperty("Number").GetString());
        }
        foreach (var (status, total) in report.Groups)
            CheckTotal(total, root.GetProperty("Groups").GetProperty(status.ToString()));
        CheckTotal(report.Total, root.GetProperty("Total"));

        static void CheckTotal(Total expected, JsonElement actual)
        {
            Equal(expected.Count, actual.GetProperty("Count").GetInt32());
            Equal(expected.AmountUah, actual.GetProperty("AmountUah").GetDecimal());
        }
    }

    public static async Task RunAsync(DocumentService service, bool export = true)
    {
        Console.WriteLine("1. Початковий реєстр");
        var initial = service.Report();
        Console.WriteLine(Header);
        foreach (var row in initial.Rows) PrintRow(row);
        Totals(initial);
        Equal(new Total(6, 8651.50m), initial.Total);
        Console.WriteLine("Відбір Signed · рахунок");
        var selected = service.Report(new(Signed, Text: "рахунок"));
        foreach (var row in selected.Rows) PrintRow(row);
        Totals(selected);
        Equal("2,6", Ids(selected));
        Equal(selected.Rows[0].Title, selected.Rows[1].Title);
        Equal(new Total(2, 2650.75m), selected.Total);

        Console.WriteLine("2. Спроба підписати №5");
        try
        {
            service.Sign(5);
            throw new InvalidOperationException("Підпис без контрагента");
        }
        catch (RuleException ex) { Console.WriteLine($"{ex.Message} Стан {service.Find(5).Status}"); }
        Equal(Draft, service.Find(5).Status);

        var doc = service.Create("Акт приймання", 10, 348.50m);
        Console.WriteLine($"3. Створено №{doc.Id} · {doc.Title} · {Money(doc.AmountUah)} · {doc.Status}");
        Equal(7, doc.Id);
        Equal(Draft, doc.Status);
        service.Sign(doc.Id);
        Console.WriteLine($"Після підписання · {doc.Status}");
        Equal(Signed, doc.Status);

        const string input = "2,3,2,1,99,4,7";
        Console.WriteLine($"4. Пакет Ptah · {input}");
        var previous = service.Find(4).Receipt;
        var results = await service.SendBatchAsync(input, Ptah);
        Results(results);
        Equal(6, results.Length);
        Equal("2/Sent,3/Failed,1/Rejected,99/NotFound,4/Rejected,7/Sent",
            string.Join(",", results.Select(r => $"{r.Id}/{r.Outcome}")));
        Equal("PT-0002", results[0].Detail);
        Equal("Тестова відмова провайдера, стан Signed", results[1].Detail);
        Equal("Чернетку ще не підписано", results[2].Detail);
        Equal("Такого ID немає (99)", results[3].Detail);
        Equal("Вже відправлено, стару квитанцію збережено", results[4].Detail);
        Equal("PT-0007", results[5].Detail);
        Equal("VC-0004", previous?.Number);
        Equal(previous, service.Find(4).Receipt);
        var third = service.Find(3);
        Equal(Signed, third.Status);
        Equal(null, third.Receipt);

        var receipt = await service.SendAsync(third.Id, Vchasno);
        Console.WriteLine($"5. Повтор №{third.Id} · {receipt.Channel} · {receipt.Number}");
        foreach (var e in third.History) PrintEvent(e);
        Equal("VC-0003", receipt.Number);
        Equal("Created,Signed,DeliveryFailed,Sent", Events(third));

        Console.WriteLine("6. Усі документи без фільтрів");
        var report = service.Report();
        Totals(report);
        Equal("1,2,3,4,5,6,7", Ids(report));
        Equal("1,5", Ids(service.Report(new(Draft))));
        Equal("6", Ids(service.Report(new(Signed))));
        Equal("2,3,4,7", Ids(service.Report(new(Sent))));
        Equal(new Total(2, 1200.50m), report.Groups[Draft]);
        Equal(new Total(1, 150.75m), report.Groups[Signed]);
        Equal(new Total(4, 7648.75m), report.Groups[Sent]);
        Equal(new Total(7, 9000m), report.Total);
        if (export)
        {
            string path = await Exporter.SaveAsync(report);
            await VerifyFileAsync(path, report);
            Console.WriteLine($"JSON перевірено · {path}");
        }
    }
}
