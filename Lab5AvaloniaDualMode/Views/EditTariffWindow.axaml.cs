using System;
using System.Globalization;
using Avalonia.Controls;
using Lab5AvaloniaDualMode.Models;

namespace Lab5AvaloniaDualMode.Views;

public partial class EditTariffWindow : Window
{
    private readonly bool _isEdit;
    private readonly TariffPlan _model;

    public EditTariffWindow() : this(new TariffPlan(), false) { }

    public EditTariffWindow(TariffPlan existing) : this(new TariffPlan
    {
        Id = existing.Id,
        Name = existing.Name,
        MonthlyPrice = existing.MonthlyPrice,
        SpeedMbps = existing.SpeedMbps
    }, true) { }

    private EditTariffWindow(TariffPlan model, bool isEdit)
    {
        InitializeComponent();

        _model = model;
        _isEdit = isEdit;

        HeaderText.Text = _isEdit ? "Изменение тарифа" : "Добавление тарифа";
        Title = _isEdit ? "Изменить тариф" : "Добавить тариф";
        OkBtn.Content = _isEdit ? "Сохранить" : "Добавить";
        ErrorText.Text = "";

        NameBox.Text = _model.Name ?? "";
        PriceBox.Text = _model.MonthlyPrice.ToString(CultureInfo.InvariantCulture);
        SpeedBox.Text = _model.SpeedMbps.ToString(CultureInfo.InvariantCulture);

        OkBtn.Click += (_, __) => OnOk();
        CancelBtn.Click += (_, __) => Close(null);
    }

    private async void OnOk()
    {
        ErrorText.Text = "";

        var name = (NameBox.Text ?? "").Trim();
        if (name.Length == 0)
        {
            ErrorText.Text = "Введите название тарифа";
            return;
        }

        if (!decimal.TryParse((PriceBox.Text ?? "").Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var price) || price < 0)
        {
            ErrorText.Text = "Цена должна быть числом (пример: 1999.99) и не меньше 0";
            return;
        }

        if (!int.TryParse((SpeedBox.Text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var speed) || speed <= 0)
        {
            ErrorText.Text = "Скорость должна быть целым числом > 0";
            return;
        }

        _model.Name = name;
        _model.MonthlyPrice = price;
        _model.SpeedMbps = speed;

        var err = _model.Validate();
        if (err.Length > 0)
        {
            ErrorText.Text = err;
            return;
        }

        Close(_model);
        await System.Threading.Tasks.Task.CompletedTask;
    }
}
