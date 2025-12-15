using System.Collections.Generic;

namespace Lab5AvaloniaDualMode.Models;

public sealed class AppData
{
    public List<TariffPlan>? Tariffs { get; set; }
    public List<Client>? Clients { get; set; }
}