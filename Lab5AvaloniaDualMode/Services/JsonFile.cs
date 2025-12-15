using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Lab5AvaloniaDualMode.Models;

namespace Lab5AvaloniaDualMode.Services;

public static class JsonFile
{
    private static readonly JsonSerializerOptions Opts = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static async Task<AppData> LoadAsync(string path)
    {
        await using var fs = File.OpenRead(path);
        var data = await JsonSerializer.DeserializeAsync<AppData>(fs, Opts);
        return data ?? new AppData();
    }

    public static async Task SaveAsync(string path, AppData data)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
        await using var fs = File.Create(path);
        await JsonSerializer.SerializeAsync(fs, data, Opts);
    }
}