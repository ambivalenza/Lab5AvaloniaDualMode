using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Lab5AvaloniaDualMode.Models;
using Lab5AvaloniaDualMode.Services;

namespace Lab5AvaloniaDualMode.Views;

public partial class MainWindow : Window
{
    private readonly IDataStore _store;
    private readonly ObservableCollection<TariffPlan> _tariffs = new();
    private readonly ObservableCollection<Client> _clients = new();

    public MainWindow() : this(DataStoreFactory.CreateOrFallback()) { }

    public MainWindow(IDataStore store)
    {
        InitializeComponent();

        _store = store ?? throw new ArgumentNullException(nameof(store));

        ModeText.Text = _store.ModeName;
        TariffsGrid.ItemsSource = _tariffs;
        ClientsGrid.ItemsSource = _clients;

        RefreshBtn.Click += async (_, __) => await RefreshAllAsync();
        ImportBtn.Click += async (_, __) => await ImportAsync();
        ExportBtn.Click += async (_, __) => await ExportAsync();

        AddTariffBtn.Click += async (_, __) => await AddTariffAsync();
        EditTariffBtn.Click += async (_, __) => await EditTariffAsync();
        DelTariffBtn.Click += async (_, __) => await DeleteTariffAsync();

        AddClientBtn.Click += async (_, __) => await AddClientAsync();
        EditClientBtn.Click += async (_, __) => await EditClientAsync();
        DelClientBtn.Click += async (_, __) => await DeleteClientAsync();

        Opened += async (_, __) => await RefreshAllAsync();
    }

    private async Task RefreshAllAsync()
    {
        try
        {
            StatusText.Text = "";

            var tariffs = await _store.GetTariffsAsync();
            var clients = await _store.GetClientsAsync();

            _tariffs.Clear();
            foreach (var t in tariffs) _tariffs.Add(t);

            _clients.Clear();
            foreach (var c in clients) _clients.Add(c);

            if (_tariffs.Count == 0 && _clients.Count == 0)
                StatusText.Text = "Данных пока нет — нажмите «Добавить»";
        }
        catch (Exception e)
        {
            await ShowErrorAsync(e.Message);
        }
    }

    private TariffPlan? SelectedTariff => TariffsGrid.SelectedItem as TariffPlan;
    private Client? SelectedClient => ClientsGrid.SelectedItem as Client;

    private async Task AddTariffAsync()
    {
        var wnd = new EditTariffWindow();
        var res = await wnd.ShowDialog<TariffPlan?>(this);
        if (res == null) return;

        var err = res.Validate();
        if (err.Length > 0) { await ShowErrorAsync(err); return; }

        try { await _store.AddTariffAsync(res); await RefreshAllAsync(); }
        catch (Exception e) { await ShowErrorAsync(e.Message); }
    }

    private async Task EditTariffAsync()
    {
        var sel = SelectedTariff;
        if (sel == null) { await ShowErrorAsync("Выберите тариф в таблице."); return; }

        var wnd = new EditTariffWindow(sel);
        var res = await wnd.ShowDialog<TariffPlan?>(this);
        if (res == null) return;

        var err = res.Validate();
        if (err.Length > 0) { await ShowErrorAsync(err); return; }

        try { await _store.UpdateTariffAsync(res); await RefreshAllAsync(); }
        catch (Exception e) { await ShowErrorAsync(e.Message); }
    }

    private async Task DeleteTariffAsync()
    {
        var sel = SelectedTariff;
        if (sel == null) { await ShowErrorAsync("Выберите тариф в таблице."); return; }

        if (!await ConfirmAsync($"Удалить тариф #{sel.Id} \"{sel.Name}\"?")) return;

        try { await _store.DeleteTariffAsync(sel.Id); await RefreshAllAsync(); }
        catch (Exception e) { await ShowErrorAsync(e.Message); }
    }

    private async Task AddClientAsync()
    {
        var tariffs = _tariffs.ToList();
        if (tariffs.Count == 0) { await ShowErrorAsync("Сначала добавьте хотя бы один тариф"); return; }

        var wnd = new EditClientWindow(tariffs);
        var res = await wnd.ShowDialog<Client?>(this);
        if (res == null) return;

        var err = res.Validate();
        if (err.Length > 0) { await ShowErrorAsync(err); return; }

        try { await _store.AddClientAsync(res); await RefreshAllAsync(); }
        catch (Exception e) { await ShowErrorAsync(e.Message); }
    }

    private async Task EditClientAsync()
    {
        var sel = SelectedClient;
        if (sel == null) { await ShowErrorAsync("Выберите клиента в таблице."); return; }

        var tariffs = _tariffs.ToList();
        var wnd = new EditClientWindow(sel, tariffs);
        var res = await wnd.ShowDialog<Client?>(this);
        if (res == null) return;

        var err = res.Validate();
        if (err.Length > 0) { await ShowErrorAsync(err); return; }

        try { await _store.UpdateClientAsync(res); await RefreshAllAsync(); }
        catch (Exception e) { await ShowErrorAsync(e.Message); }
    }

    private async Task DeleteClientAsync()
    {
        var sel = SelectedClient;
        if (sel == null) { await ShowErrorAsync("Выберите клиента в таблице."); return; }

        if (!await ConfirmAsync($"Удалить клиента #{sel.Id} \"{sel.FullName}\"?")) return;

        try { await _store.DeleteClientAsync(sel.Id); await RefreshAllAsync(); }
        catch (Exception e) { await ShowErrorAsync(e.Message); }
    }

    private async Task ImportAsync()
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Импорт из JSON",
                AllowMultiple = false,
                FileTypeFilter = new[] { new FilePickerFileType("JSON") { Patterns = new[] { "*.json" } } }
            });

            var f = files.FirstOrDefault();
            if (f == null) return;

            var path = f.Path.LocalPath;
            var data = await JsonFile.LoadAsync(path);
            await _store.ReplaceAllAsync(data);

            StatusText.Text = $"Импортировано: {System.IO.Path.GetFileName(path)}";
            await RefreshAllAsync();
        }
        catch (Exception e) { await ShowErrorAsync(e.Message); }
    }

    private async Task ExportAsync()
    {
        try
        {
            var f = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Экспорт в JSON",
                DefaultExtension = "json",
                SuggestedFileName = "data.json",
                FileTypeChoices = new[] { new FilePickerFileType("JSON") { Patterns = new[] { "*.json" } } }
            });

            if (f == null) return;

            var path = f.Path.LocalPath;
            var data = await _store.ExportAsync();
            await JsonFile.SaveAsync(path, data);

            StatusText.Text = $"Экспортировано: {System.IO.Path.GetFileName(path)}";
        }
        catch (Exception e) { await ShowErrorAsync(e.Message); }
    }

    private async Task ShowErrorAsync(string message)
    {
        StatusText.Text = "Ошибка";

        var ok = new Button { Content = "ОК", HorizontalAlignment = HorizontalAlignment.Right, Width = 80 };
        var dlg = new Window
        {
            Width = 520,
            Height = 200,
            CanResize = false,
            Title = "Сообщение",
            Content = new StackPanel
            {
                Margin = new Avalonia.Thickness(16),
                Spacing = 12,
                Children =
                {
                    new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                    ok
                }
            }
        };

        ok.Click += (_, __) => dlg.Close();
        await dlg.ShowDialog(this);
    }

    private async Task<bool> ConfirmAsync(string text)
    {
        var tcs = new TaskCompletionSource<bool>();
        var yes = new Button { Content = "Да", Width = 90 };
        var no = new Button { Content = "Нет", Width = 90 };

        var dlg = new Window
        {
            Width = 540,
            Height = 210,
            CanResize = false,
            Title = "Подтверждение",
            Content = new StackPanel
            {
                Margin = new Avalonia.Thickness(16),
                Spacing = 14,
                Children =
                {
                    new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap },
                    new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Spacing = 8,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        Children = { yes, no }
                    }
                }
            }
        };

        yes.Click += (_, __) => { tcs.TrySetResult(true); dlg.Close(); };
        no.Click += (_, __) => { tcs.TrySetResult(false); dlg.Close(); };

        await dlg.ShowDialog(this);
        return await tcs.Task;
    }
}
