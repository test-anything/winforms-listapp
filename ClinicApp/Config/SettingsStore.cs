using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClinicApp.Config;

namespace ClinicApp.Data;

/// <summary>Loads/saves application settings (JSON in %AppData%\ClinicApp\settings.json).</summary>
public static class SettingsStore
{
    private const string DpapiPrefix = "dpapi:";
    private const string PlainPrefix = "b64:";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        PropertyNameCaseInsensitive = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static string AppDataDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClinicApp");

    public static string SettingsPath => Path.Combine(AppDataDir, "settings.json");

    public static string DefaultSqlitePath => Path.Combine(AppDataDir, "clinic.db");

    public static AppSettings Load()
    {
        AppSettings? s = null;
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath, Encoding.UTF8);
                s = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            }
        }
        catch
        {
            s = null; // corrupt file -> defaults
        }

        s ??= new AppSettings();
        s.Profiles ??= new List<ConnectionProfile>();

        if (s.Profiles.Count == 0)
        {
            var p = new ConnectionProfile
            {
                Name = "قاعدة بيانات محلية (SQLite)",
                Type = DatabaseType.SQLite,
                FilePath = ""
            };
            s.Profiles.Add(p);
            s.ActiveProfileId = p.Id;
        }
        else if (s.ActiveProfileId == null || s.Profiles.All(x => x.Id != s.ActiveProfileId))
        {
            s.ActiveProfileId = s.Profiles[0].Id;
        }

        return s;
    }

    public static void Save(AppSettings s)
    {
        Directory.CreateDirectory(AppDataDir);
        var json = JsonSerializer.Serialize(s, JsonOptions);
        var tmp = SettingsPath + ".tmp";
        File.WriteAllText(tmp, json, new UTF8Encoding(false));
        File.Move(tmp, SettingsPath, overwrite: true);
    }

    public static string GetPassword(ConnectionProfile p)
    {
        var enc = p.EncryptedPassword;
        if (string.IsNullOrEmpty(enc)) return "";
        try
        {
            if (enc.StartsWith(DpapiPrefix, StringComparison.Ordinal))
            {
                var bytes = Convert.FromBase64String(enc[DpapiPrefix.Length..]);
                return OperatingSystem.IsWindows() ? Unprotect(bytes) : "";
            }
            if (enc.StartsWith(PlainPrefix, StringComparison.Ordinal))
                return Encoding.UTF8.GetString(Convert.FromBase64String(enc[PlainPrefix.Length..]));
            return "";
        }
        catch
        {
            return "";
        }
    }

    public static void SetPassword(ConnectionProfile p, string plain)
    {
        if (string.IsNullOrEmpty(plain))
        {
            p.EncryptedPassword = "";
            return;
        }
        var data = Encoding.UTF8.GetBytes(plain);
        if (OperatingSystem.IsWindows())
            p.EncryptedPassword = DpapiPrefix + Convert.ToBase64String(Protect(data));
        else
            p.EncryptedPassword = PlainPrefix + Convert.ToBase64String(data);
    }

    [SupportedOSPlatform("windows")]
    private static byte[] Protect(byte[] data) =>
        ProtectedData.Protect(data, null, DataProtectionScope.CurrentUser);

    [SupportedOSPlatform("windows")]
    private static string Unprotect(byte[] data) =>
        Encoding.UTF8.GetString(ProtectedData.Unprotect(data, null, DataProtectionScope.CurrentUser));
}
