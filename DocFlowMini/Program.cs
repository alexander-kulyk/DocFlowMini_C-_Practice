using DocFlowMini;

try
{
    if (args is ["--self-test"]) return await SelfTests.RunAsync();
    var service = new DocumentService(Seed.Create(), [new PtahSender(), new VchasnoSender()]);
    if (args is ["--demo"]) await Demo.RunAsync(service);
    else if (args.Length == 0) await new Menu(service).RunAsync();
    else
    {
        Console.Error.WriteLine("Доступні параметри --demo або --self-test");
        return 2;
    }
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Помилка · {ex}");
    return 1;
}
