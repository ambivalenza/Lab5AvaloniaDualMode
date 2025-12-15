using System;
using System.IO;

namespace Lab5AvaloniaDualMode.Services;

public static class DataPaths
{
    public static string AppDir
    {
        get
        {
            var baseDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(baseDir, "Lab5AvaloniaDualMode");
        }
    }

    public static string SqlitePath => Path.Combine(AppDir, "app.sqlite");
    public static string LocalJsonPath => Path.Combine(AppDir, "local.json");
}