namespace Lab5AvaloniaDualMode.Models;

public sealed class Client
{
    public int Id { get; set; }
    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public int TariffId { get; set; }
    public string? TariffName { get; set; }

    public string Validate()
    {
        if (string.IsNullOrWhiteSpace(FullName)) return "ФИО обязательно";
        if (TariffId <= 0) return "Тариф обязателен";
        return "";
    }
}