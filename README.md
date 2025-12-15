# Lab5AvaloniaDualMode

Avalonia (C#, macOS/Windows/Linux) приложение с двумя режимами:

- БД (SQLite) — если удалось открыть БД
- Локальный (JSON) — если открыть БД не получилось

## Запуск

```bash
cd src
(dotnet restore)
dotnet run
```

## Данные

Файлы создаются в папке ApplicationData пользователя:

- SQLite: `app.db`
- Локальный JSON: `local_data.json`

Можно принудительно включить локальный режим:

```bash
DB_FORCE_LOCAL=1 dotnet run
```

## Импорт/Экспорт

Кнопки в верхней панели:
- Импорт из JSON — загружает файл и заменяет данные в хранилище
- Экспорт в JSON — сохраняет текущие данные

## UML

Файл `uml.puml`.
