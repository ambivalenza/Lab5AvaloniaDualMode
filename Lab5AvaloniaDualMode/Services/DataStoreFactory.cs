using System;

namespace Lab5AvaloniaDualMode.Services;

public static class DataStoreFactory
{
    public static IDataStore CreateOrFallback()
    {
        if (Environment.GetEnvironmentVariable("DB_FORCE_LOCAL") == "1")
            return new LocalJsonDataStore(DataPaths.LocalJsonPath);

        try
        {
            var path = DataPaths.SqlitePath;
            if (SqliteDataStore.CanOpen(path))
                return new SqliteDataStore(path);
        }
        catch { }

        return new LocalJsonDataStore(DataPaths.LocalJsonPath);
    }
}