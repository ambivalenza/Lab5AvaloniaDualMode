using System;

namespace Lab5AvaloniaDualMode.Models;

public sealed class TariffPlan
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public decimal MonthlyPrice { get; set; }
    public int SpeedMbps { get; set; }

    public string Validate()
    {
        if (string.IsNullOrWhiteSpace(Name)) return "Название тарифа обязательно";
        if (MonthlyPrice < 0) return "Цена не может быть отрицательной";
        if (SpeedMbps <= 0) return "Скорость должна быть > 0";
        return "";
    }
}