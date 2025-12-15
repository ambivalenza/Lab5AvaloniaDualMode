using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Lab5AvaloniaDualMode.Models;
using Microsoft.Data.Sqlite;

namespace Lab5AvaloniaDualMode.Services;

public sealed class SqliteDataStore : IDataStore
{
    private readonly string _cs;

    public string ModeName => "БД (SQLite)";

    public SqliteDataStore(string sqlitePath)
    {
        var dir = Path.GetDirectoryName(sqlitePath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        _cs = new SqliteConnectionStringBuilder
        {
            DataSource = sqlitePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared
        }.ToString();

        using var conn = new SqliteConnection(_cs);
        conn.Open();

        using var pragma = conn.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Tariffs(
  Id INTEGER PRIMARY KEY AUTOINCREMENT,
  Name TEXT NOT NULL,
  MonthlyPrice REAL NOT NULL,
  SpeedMbps INTEGER NOT NULL
);
CREATE TABLE IF NOT EXISTS Clients(
  Id INTEGER PRIMARY KEY AUTOINCREMENT,
  FullName TEXT NOT NULL,
  Phone TEXT NOT NULL,
  TariffId INTEGER NOT NULL,
  FOREIGN KEY(TariffId) REFERENCES Tariffs(Id) ON DELETE RESTRICT
);";
        cmd.ExecuteNonQuery();
    }

    private async Task<SqliteConnection> OpenAsync()
    {
        var conn = new SqliteConnection(_cs);
        await conn.OpenAsync();
        await using var pragma = conn.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        await pragma.ExecuteNonQueryAsync();
        return conn;
    }

    public async Task<IReadOnlyList<TariffPlan>> GetTariffsAsync()
    {
        var list = new List<TariffPlan>();
        await using var conn = await OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, MonthlyPrice, SpeedMbps FROM Tariffs ORDER BY Id";
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new TariffPlan
            {
                Id = r.GetInt32(0),
                Name = r.GetString(1),
                MonthlyPrice = Convert.ToDecimal(r.GetDouble(2), CultureInfo.InvariantCulture),
                SpeedMbps = r.GetInt32(3)
            });
        }
        return list;
    }

    public async Task<IReadOnlyList<Client>> GetClientsAsync()
    {
        var list = new List<Client>();
        await using var conn = await OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"SELECT c.Id, c.FullName, c.Phone, c.TariffId, t.Name
FROM Clients c
JOIN Tariffs t ON t.Id = c.TariffId
ORDER BY c.Id";
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new Client
            {
                Id = r.GetInt32(0),
                FullName = r.GetString(1),
                Phone = r.GetString(2),
                TariffId = r.GetInt32(3),
                TariffName = r.GetString(4)
            });
        }
        return list;
    }

    public async Task AddTariffAsync(TariffPlan tariff)
    {
        await using var conn = await OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Tariffs(Name, MonthlyPrice, SpeedMbps) VALUES ($name, $price, $speed)";
        cmd.Parameters.AddWithValue("$name", tariff.Name ?? "");
        cmd.Parameters.AddWithValue("$price", Convert.ToDouble(tariff.MonthlyPrice, CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$speed", tariff.SpeedMbps);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpdateTariffAsync(TariffPlan tariff)
    {
        await using var conn = await OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Tariffs SET Name=$name, MonthlyPrice=$price, SpeedMbps=$speed WHERE Id=$id";
        cmd.Parameters.AddWithValue("$id", tariff.Id);
        cmd.Parameters.AddWithValue("$name", tariff.Name ?? "");
        cmd.Parameters.AddWithValue("$price", Convert.ToDouble(tariff.MonthlyPrice, CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$speed", tariff.SpeedMbps);
        var affected = await cmd.ExecuteNonQueryAsync();
        if (affected == 0) throw new InvalidOperationException("Тариф не найден");
    }

    public async Task DeleteTariffAsync(int tariffId)
    {
        await using var conn = await OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Tariffs WHERE Id=$id";
        cmd.Parameters.AddWithValue("$id", tariffId);
        try
        {
            await cmd.ExecuteNonQueryAsync();
        }
        catch (SqliteException e) when (e.SqliteErrorCode == 19)
        {
            throw new InvalidOperationException("Нельзя удалить тариф: есть клиенты с этим тарифом");
        }
    }

    public async Task AddClientAsync(Client client)
    {
        await using var conn = await OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Clients(FullName, Phone, TariffId) VALUES ($name, $phone, $tariffId)";
        cmd.Parameters.AddWithValue("$name", client.FullName ?? "");
        cmd.Parameters.AddWithValue("$phone", client.Phone ?? "");
        cmd.Parameters.AddWithValue("$tariffId", client.TariffId);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpdateClientAsync(Client client)
    {
        await using var conn = await OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Clients SET FullName=$name, Phone=$phone, TariffId=$tariffId WHERE Id=$id";
        cmd.Parameters.AddWithValue("$id", client.Id);
        cmd.Parameters.AddWithValue("$name", client.FullName ?? "");
        cmd.Parameters.AddWithValue("$phone", client.Phone ?? "");
        cmd.Parameters.AddWithValue("$tariffId", client.TariffId);
        var affected = await cmd.ExecuteNonQueryAsync();
        if (affected == 0) throw new InvalidOperationException("Клиент не найден");
    }

    public async Task DeleteClientAsync(int clientId)
    {
        await using var conn = await OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Clients WHERE Id=$id";
        cmd.Parameters.AddWithValue("$id", clientId);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<AppData> ExportAsync()
    {
        var tariffs = await GetTariffsAsync();
        var clients = await GetClientsAsync();
        return new AppData
        {
            Tariffs = tariffs.ToList(),
            Clients = clients.Select(c => new Client
            {
                Id = c.Id,
                FullName = c.FullName,
                Phone = c.Phone,
                TariffId = c.TariffId,
                TariffName = c.TariffName
            }).ToList()
        };
    }

    public async Task ReplaceAllAsync(AppData data)
    {
        data.Tariffs ??= new();
        data.Clients ??= new();

        await using var conn = await OpenAsync();
        await using var tx = conn.BeginTransaction();

        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM Clients; DELETE FROM Tariffs;";
            await cmd.ExecuteNonQueryAsync();
        }

        var map = new Dictionary<int, int>();

        foreach (var t in data.Tariffs.OrderBy(x => x.Id))
        {
            await using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO Tariffs(Name, MonthlyPrice, SpeedMbps) VALUES ($name, $price, $speed); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$name", t.Name ?? "");
            cmd.Parameters.AddWithValue("$price", Convert.ToDouble(t.MonthlyPrice, CultureInfo.InvariantCulture));
            cmd.Parameters.AddWithValue("$speed", t.SpeedMbps);
            var newId = Convert.ToInt32((long)(await cmd.ExecuteScalarAsync() ?? 0));
            map[t.Id] = newId;
        }

        foreach (var c in data.Clients.OrderBy(x => x.Id))
        {
            if (!map.TryGetValue(c.TariffId, out var newTariffId)) continue;
            await using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO Clients(FullName, Phone, TariffId) VALUES ($name, $phone, $tariffId)";
            cmd.Parameters.AddWithValue("$name", c.FullName ?? "");
            cmd.Parameters.AddWithValue("$phone", c.Phone ?? "");
            cmd.Parameters.AddWithValue("$tariffId", newTariffId);
            await cmd.ExecuteNonQueryAsync();
        }

        tx.Commit();
    }

    public static bool CanOpen(string sqlitePath)
    {
        try { _ = new SqliteDataStore(sqlitePath); return true; }
        catch { return false; }
    }
}
