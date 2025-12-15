using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Lab5AvaloniaDualMode.Models;

namespace Lab5AvaloniaDualMode.Services;

public sealed class LocalJsonDataStore : IDataStore
{
    private readonly string _path;

    public string ModeName => "Локально (JSON)";

    public LocalJsonDataStore(string path)
    {
        _path = path;
        var dir = Path.GetDirectoryName(_path);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
        if (!File.Exists(_path))
            JsonFile.SaveAsync(_path, new AppData { Tariffs = new(), Clients = new() }).GetAwaiter().GetResult();
    }

    private async Task<AppData> ReadAsync()
    {
        if (!File.Exists(_path))
            return new AppData { Tariffs = new(), Clients = new() };
        var d = await JsonFile.LoadAsync(_path);
        d.Tariffs ??= new();
        d.Clients ??= new();
        return d;
    }

    private Task WriteAsync(AppData data) => JsonFile.SaveAsync(_path, data);

    public async Task<IReadOnlyList<TariffPlan>> GetTariffsAsync()
    {
        var d = await ReadAsync();
        return d.Tariffs!.OrderBy(x => x.Id).ToList();
    }

    public async Task<IReadOnlyList<Client>> GetClientsAsync()
    {
        var d = await ReadAsync();
        var tariffs = d.Tariffs!.ToDictionary(t => t.Id, t => t.Name ?? "");
        foreach (var c in d.Clients!)
            c.TariffName = tariffs.TryGetValue(c.TariffId, out var n) ? n : "";
        return d.Clients!.OrderBy(x => x.Id).ToList();
    }

    public async Task AddTariffAsync(TariffPlan tariff)
    {
        var d = await ReadAsync();
        var nextId = d.Tariffs!.Count == 0 ? 1 : d.Tariffs.Max(x => x.Id) + 1;
        tariff.Id = nextId;
        d.Tariffs.Add(tariff);
        await WriteAsync(d);
    }

    public async Task UpdateTariffAsync(TariffPlan tariff)
    {
        var d = await ReadAsync();
        var t = d.Tariffs!.FirstOrDefault(x => x.Id == tariff.Id);
        if (t == null) throw new System.InvalidOperationException("Тариф не найден");
        t.Name = tariff.Name;
        t.MonthlyPrice = tariff.MonthlyPrice;
        t.SpeedMbps = tariff.SpeedMbps;
        await WriteAsync(d);
    }

    public async Task DeleteTariffAsync(int tariffId)
    {
        var d = await ReadAsync();
        if (d.Clients!.Any(c => c.TariffId == tariffId))
            throw new System.InvalidOperationException("Нельзя удалить тариф: есть клиенты с этим тарифом");
        d.Tariffs!.RemoveAll(t => t.Id == tariffId);
        await WriteAsync(d);
    }

    public async Task AddClientAsync(Client client)
    {
        var d = await ReadAsync();
        var nextId = d.Clients!.Count == 0 ? 1 : d.Clients.Max(x => x.Id) + 1;
        client.Id = nextId;
        d.Clients.Add(client);
        await WriteAsync(d);
    }

    public async Task UpdateClientAsync(Client client)
    {
        var d = await ReadAsync();
        var c = d.Clients!.FirstOrDefault(x => x.Id == client.Id);
        if (c == null) throw new System.InvalidOperationException("Клиент не найден");
        c.FullName = client.FullName;
        c.Phone = client.Phone;
        c.TariffId = client.TariffId;
        await WriteAsync(d);
    }

    public async Task DeleteClientAsync(int clientId)
    {
        var d = await ReadAsync();
        d.Clients!.RemoveAll(c => c.Id == clientId);
        await WriteAsync(d);
    }

    public async Task<AppData> ExportAsync() => await ReadAsync();

    public async Task ReplaceAllAsync(AppData data)
    {
        data.Tariffs ??= new();
        data.Clients ??= new();
        await WriteAsync(data);
    }
}
