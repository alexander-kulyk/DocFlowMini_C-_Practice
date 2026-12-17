using System.Globalization;

namespace DocFlowMini;

internal static class Display
{
    public const string Header = " ID │ Назва                │ Контрагент  │     Сума, грн │ Статус │ Квитанція";
    public static string Money(decimal amount) => amount.ToString("F2", CultureInfo.GetCultureInfo("uk-UA")) + " грн";
    public static void PrintRow(Row r) =>
        Console.WriteLine($"{r.Id,3} │ {r.Title,-20} │ {r.Partner ?? "Не вказано",-11} │ {Money(r.AmountUah),13} │ {r.Status,-6} │ {r.Receipt?.Number ?? "—"}");

    public static void PrintEvent(DocumentEvent e) => Console.WriteLine($"{e.AtUtc:u} {e.Kind} · {e.Detail}");

    public static void Totals(Report report)
    {
        foreach (var (status, group) in report.Groups)
            Console.WriteLine($"{status} · {group.Count} · {Money(group.AmountUah)}");
        Console.WriteLine($"Разом · {report.Total.Count} · {Money(report.Total.AmountUah)}");
    }

    public static void Results(IEnumerable<SendResult> results)
    {
        foreach (var r in results) Console.WriteLine($"{r.Id} · {r.Outcome} · {r.Detail}");
    }

    public static void Browse<T>(IReadOnlyList<T> source, string header, Action<T> print)
    {
        if (source.Count == 0)
        {
            Console.WriteLine("Документів не знайдено");
            return;
        }
        int number = 1;
        while (true)
        {
            var page = DocumentQueries.GetPage(source, number);
            Console.WriteLine(header);
            foreach (var item in page.Items) print(item);
            switch (Input.Read($"{number}/{page.Pages} · + вперед · - назад · Enter до меню"))
            {
                case "+" when number < page.Pages: number++; break;
                case "-" when number > 1: number--; break;
                case "": return;
                default: Console.WriteLine("Перехід недоступний."); break;
            }
        }
    }
}
