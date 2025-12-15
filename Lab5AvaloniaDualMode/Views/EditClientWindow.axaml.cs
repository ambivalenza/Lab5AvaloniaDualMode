using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Lab5AvaloniaDualMode.Models;

namespace Lab5AvaloniaDualMode.Views;

public partial class EditClientWindow : Window
{
    private readonly bool _isEdit;
    private readonly Client _model;
    private readonly List<TariffPlan> _tariffs;

    public EditClientWindow() : this(new Client(), new List<TariffPlan>(), false) { }

    public EditClientWindow(IReadOnlyList<TariffPlan> tariffs) : this(new Client(), tariffs.ToList(), false) { }

    public EditClientWindow(Client existing, IReadOnlyList<TariffPlan> tariffs) : this(new Client
    {
        Id = existing.Id,
        FullName = existing.FullName,
        Phone = existing.Phone,
        TariffId = existing.TariffId,
        TariffName = existing.TariffName
    }, tariffs.ToList(), true) { }

    private EditClientWindow(Client model, List<TariffPlan> tariffs, bool isEdit)
    {
        InitializeComponent();

        _model = model;
        _tariffs = tariffs;
        _isEdit = isEdit;

        HeaderText.Text = _isEdit ? "Изменение клиента" : "Добавление клиента";
        Title = _isEdit ? "Изменить клиента" : "Добавить клиента";
        OkBtn.Content = _isEdit ? "Сохранить" : "Добавить";
        ErrorText.Text = "";

        TariffCombo.ItemsSource = _tariffs;

        FullNameBox.Text = _model.FullName ?? "";
        PhoneBox.Text = _model.Phone ?? "";

        var selected = _tariffs.FirstOrDefault(t => t.Id == _model.TariffId);
        TariffCombo.SelectedItem = selected;

        OkBtn.Click += (_, __) => OnOk();
        CancelBtn.Click += (_, __) => Close(null);
    }

    private async void OnOk()
    {
        ErrorText.Text = "";

        var fio = (FullNameBox.Text ?? "").Trim();
        if (fio.Length == 0)
        {
            ErrorText.Text = "Введите ФИО";
            return;
        }

        if (TariffCombo.SelectedItem is not TariffPlan t)
        {
            ErrorText.Text = "Выберите тариф";
            return;
        }

        _model.FullName = fio;
        _model.Phone = (PhoneBox.Text ?? "").Trim();
        _model.TariffId = t.Id;
        _model.TariffName = t.Name ?? "";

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
