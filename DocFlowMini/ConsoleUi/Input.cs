using System.Globalization;
using System.Text.RegularExpressions;

namespace DocFlowMini;

internal class BackException : Exception;

internal static class Input
{
    public static string Read(string prompt)
    {
        Console.Write(prompt + " > ");
        string value = Console.ReadLine()?.Trim() ?? throw new EndOfStreamException();
        if (value == "/") throw new BackException();
        return value;
    }

    public static bool TryAmount(string text, out decimal amount)
    {
        amount = 0;
        return Regex.IsMatch(text, @"\A[0-9]+([.,][0-9]{1,2})?\z") &&
            decimal.TryParse(text.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out amount) && amount <= 1_000_000;
    }

    public static int Positive(string text) => int.TryParse(text, out int n) && n > 0
        ? n : throw new RuleException("Введіть додатне ціле число.");

    public static int Id() => Positive(Read("ID документа"));

    public static int? Partner(bool optional)
    {
        string text = Read("Контрагент (10 Орбіта, 20 Вектор)" + (optional ? " або Enter" : ""));
        if (optional && text == "") return null;
        int id = Positive(text);
        return id is 10 or 20 ? id : throw new RuleException("Невідомий контрагент.");
    }

    public static DeliveryChannel Channel() => Read("1 Ptah · 2 Vchasno") switch
    {
        "1" => DeliveryChannel.Ptah,
        "2" => DeliveryChannel.Vchasno,
        _ => throw new RuleException("Невідомий канал.")
    };
}
