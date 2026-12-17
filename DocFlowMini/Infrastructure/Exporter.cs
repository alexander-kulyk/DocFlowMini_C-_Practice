using System.Text.Json;
using System.Text.Json.Serialization;

namespace DocFlowMini;

internal static class Exporter
{
    public static async Task<string> SaveAsync(Report report, string directory = "exports")
    {
        var folder = Directory.CreateDirectory(directory);
        string path = Path.Combine(folder.FullName, $"registry-{Guid.NewGuid():N}.json");
        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, true);
        await JsonSerializer.SerializeAsync(file, report, new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        });
        return path;
    }
}
