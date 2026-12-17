using System.Diagnostics;
using static DocFlowMini.Input;
using static DocFlowMini.Display;

namespace DocFlowMini;

internal sealed class Menu(DocumentService service)
{
    private Filter filter = new();

    public async Task RunAsync()
    {
        Console.WriteLine("Після виходу дані скидаються, файли експорту залишаються. / повертає до меню.");
        while (true)
        {
            Console.WriteLine($"""

                1 Реєстр     2 Фільтр      3 Картка й історія    4 Створити
                5 Контрагент 6 Підписати   7 Надіслати           8 Пакет
                9 Звіт      10 Експорт    11 Скинути фільтр     0 Вихід
                Відбір · {filter.Status?.ToString() ?? "усі статуси"} · {filter.PartnerId?.ToString() ?? "усі контрагенти"} · «{filter.Text}»
                """);
            try
            {
                switch (Read("Команда"))
                {
                    case "0": return;
                    case "1": Browse(service.Report(filter).Rows, Header, PrintRow); break;
                    case "2": SetFilter(); break;
                    case "3": Details(); break;
                    case "4": Create(); break;
                    case "5":
                        service.AssignPartner(Id(), Partner(false) ?? throw new RuleException("Потрібен контрагент."));
                        Console.WriteLine("Контрагента підтверджено.");
                        break;
                    case "6": service.Sign(Id()); Console.WriteLine("Підписано."); break;
                    case "7": await SendSingleAsync(); break;
                    case "8": Results(await service.SendBatchAsync(Read("ID через кому"), Channel())); break;
                    case "9": Totals(service.Report(filter)); break;
                    case "10": Console.WriteLine(await Exporter.SaveAsync(service.Report(filter))); break;
                    case "11": filter = new(); break;
                    default: Console.WriteLine("Невідома команда."); continue;
                }
            }
            catch (EndOfStreamException) { return; }
            catch (BackException) { continue; }
            catch (OperationCanceledException) { Console.WriteLine("Скасовано. Стан збережено."); }
            catch (DeliveryFailedException ex) { Console.WriteLine($"{ex.Message}. Можна повторити іншим каналом."); }
            catch (DocumentNotFoundException ex) { Console.WriteLine(ex.Message); }
            catch (RuleException ex) { Console.WriteLine(ex.Message); }
            catch (IOException ex) { Console.WriteLine($"Помилка введення або запису · {ex.Message}"); }
            catch (UnauthorizedAccessException ex) { Console.WriteLine($"Немає доступу · {ex.Message}"); }
        }
    }

    private void SetFilter()
    {
        DocumentStatus? status = Read("1 Draft · 2 Signed · 3 Sent · Enter усі") switch
        {
            "1" => DocumentStatus.Draft, "2" => DocumentStatus.Signed, "3" => DocumentStatus.Sent,
            "" => null, _ => throw new RuleException("Невідомий статус.")
        };
        filter = new(status, Partner(true), Read("Частина назви або Enter"));
        Browse(service.Report(filter).Rows, Header, PrintRow);
    }

    private void Details()
    {
        var doc = service.Find(Id());
        var row = service.Report().Rows.Single(r => r.Id == doc.Id);
        Console.WriteLine(Header);
        PrintRow(row);
        Console.WriteLine($"Створено {doc.CreatedAtUtc:u} · Підписано {doc.SignedAtUtc?.ToString("u") ?? "—"}");
        Console.WriteLine($"Відправлено {doc.Receipt?.SentAtUtc.ToString("u") ?? "—"} · {doc.Receipt?.Channel.ToString() ?? "—"}");
        Browse(doc.History, "Історія UTC", PrintEvent);
    }

    private void Create()
    {
        string title = Read("Назва");
        if (title.Length is < 1 or > 100) throw new RuleException("Допустимо 1–100 символів.");
        int? partner = Partner(true);
        if (!TryAmount(Read("Сума у грн"), out decimal amount))
            throw new RuleException("Введіть 0–1000000 без роздільників тисяч, до двох десяткових знаків.");
        var doc = service.Create(title, partner, amount);
        Console.WriteLine($"Створено №{doc.Id}");
    }

    private async Task SendSingleAsync()
    {
        int id = Id();
        var channel = Channel();
        string limit = Read("Ліміт у мс або Enter без обмеження");
        using var timer = new CancellationTokenSource();
        if (limit != "") timer.CancelAfter(Positive(limit));
        var watch = Stopwatch.StartNew();
        try
        {
            var receipt = await service.SendAsync(id, channel, timer.Token);
            Console.WriteLine($"Надіслано · {receipt.Number}");
        }
        finally
        {
            watch.Stop();
            double ms = watch.Elapsed.TotalMilliseconds;
            Console.WriteLine($"Час {ms:F1} мс");
        }
    }
}
