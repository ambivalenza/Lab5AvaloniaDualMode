using System.Collections.Generic;
using System.Threading.Tasks;
using Lab5AvaloniaDualMode.Models;

namespace Lab5AvaloniaDualMode.Services;

public interface IDataStore
{
    string ModeName { get; }

    Task<IReadOnlyList<TariffPlan>> GetTariffsAsync();
    Task<IReadOnlyList<Client>> GetClientsAsync();

    Task AddTariffAsync(TariffPlan tariff);
    Task UpdateTariffAsync(TariffPlan tariff);
    Task DeleteTariffAsync(int tariffId);

    Task AddClientAsync(Client client);
    Task UpdateClientAsync(Client client);
    Task DeleteClientAsync(int clientId);

    Task<AppData> ExportAsync();
    Task ReplaceAllAsync(AppData data);
}