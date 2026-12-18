using System.Text;
using System.Text.Json;

namespace ScriptGPT.Companion;

public sealed class Permissions
{
    public string Profile { get; set; } = "standard";
    public bool ReadOnly { get; set; }
    public bool AllowDangerousTools { get; set; } = true;
    public bool AutoApproveDangerous { get; set; }
    public bool Network { get; set; } = true;
    public bool Ssh { get; set; } = true;
    public bool Browser { get; set; } = true;
    public bool Hardware { get; set; } = true;
    public bool AllowAdmin { get; set; } = true;
    public bool OfflineMode { get; set; }
    public List<string> AllowedTools { get; set; } = new();
    public List<string> DeniedTools { get; set; } = new();
    public List<string> ConfirmTools { get; set; } = new();
    public List<string> AllowedPaths { get; set; } = new();
    public List<string> DeniedPaths { get; set; } = DefaultDeniedPaths();
    public List<string> AllowedSshHosts { get; set; } = new();
    public List<string> DeniedCommandPatterns { get; set; } = DefaultDeniedCommands();

    public static List<string> DefaultDeniedPaths() => new()
    {
        "~/.ssh",
        "~/.aws",
        "~/.gnupg",
        "~/.config/gh",
        "~/.git-credentials",
        "~/.kube",
        "~/.docker",
    };

    public static List<string> DefaultDeniedCommands() => new()
    {
        @"rm\s+-[a-zA-Z]*r[a-zA-Z]*f?\s+/(\s|$)",
        @"\bmkfs(\.\w+)?\b",
        @"\bdd\b[^\n]*\bof=/dev/",
        @":\(\)\s*\{\s*:\|:&\s*\};:",
        @"\bchmod\s+-R\s+000\s+/",
    };

    public string Summary()
    {
        static string OnOff(bool value) => value ? "on" : "off";
        static string List(IEnumerable<string> values) =>
            values.Any() ? string.Join(", ", values) : "(none)";

        var text = new StringBuilder();
        text.AppendLine($"profile:              {Profile}");
        text.AppendLine($"read-only:            {OnOff(ReadOnly)}");
        text.AppendLine($"dangerous tools:      {(AllowDangerousTools ? "allowed" : "blocked")}");
        text.AppendLine($"auto-approve danger:  {OnOff(AutoApproveDangerous)}");
        text.AppendLine($"network:              {OnOff(Network)}");
        text.AppendLine($"ssh:                  {OnOff(Ssh)}");
        text.AppendLine($"browser:              {OnOff(Browser)}");
        text.AppendLine($"hardware:             {OnOff(Hardware)}");
        text.AppendLine($"admin/elevated:       {(AllowAdmin ? "allowed" : "blocked (No Admin)")}");
        text.AppendLine($"offline mode:         {OnOff(OfflineMode)}");
        text.AppendLine($"allowed tools:        {List(AllowedTools)}");
        text.AppendLine($"denied tools:         {List(DeniedTools)}");
        text.AppendLine($"confirm tools:        {List(ConfirmTools)}");
        text.AppendLine($"allowed paths:        {List(AllowedPaths)}");
        text.AppendLine($"denied paths:         {List(DeniedPaths)}");
        text.AppendLine($"allowed ssh hosts:    {List(AllowedSshHosts)}");
        text.AppendLine($"blocked command rules:{DeniedCommandPatterns.Count}");
        return text.ToString().TrimEnd();
    }
}

public static class PermissionsStore
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    public static string ConfigDir
    {
        get
        {
            var overridden = Environment.GetEnvironmentVariable("SCRIPTGPT_CONFIG_DIR")
                             ?? Environment.GetEnvironmentVariable("CODELOOP_CONFIG_DIR");
            if (!string.IsNullOrWhiteSpace(overridden))
                return Path.GetFullPath(overridden);

            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string current;
            string legacy;
            if (OperatingSystem.IsWindows())
            {
                var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                current = Path.Combine(appData, "scriptgpt");
                legacy = Path.Combine(appData, "codeloop");
            }
            else
            {
                current = Path.Combine(home, ".config", "scriptgpt");
                legacy = Path.Combine(home, ".config", "codeloop");
            }

            if (!Directory.Exists(current) && Directory.Exists(legacy))
            {
                try
                {
                    Directory.Move(legacy, current);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    return legacy;
                }
            }
            return current;
        }
    }

    public static string PermissionsPath => Path.Combine(ConfigDir, "permissions.json");
    public static string ConfigPath => Path.Combine(ConfigDir, "config.json");
    public static string AuditPath => Path.Combine(ConfigDir, "audit.jsonl");

    public static Permissions Load()
    {
        try
        {
            if (File.Exists(PermissionsPath))
            {
                return JsonSerializer.Deserialize<Permissions>(
                           File.ReadAllText(PermissionsPath), JsonOptions)
                       ?? Preset("standard");
            }
        }
        catch (Exception)
        {
            // Fall back to defaults.
        }
        return Preset("standard");
    }

    public static void Save(Permissions permissions)
    {
        Directory.CreateDirectory(ConfigDir);
        File.WriteAllText(PermissionsPath, JsonSerializer.Serialize(permissions, JsonOptions));
    }

    public static Permissions Preset(string name)
    {
        var permissions = new Permissions { Profile = name };
        switch (name.Trim().ToLowerInvariant())
        {
            case "readonly":
                permissions.ReadOnly = true;
                permissions.AllowAdmin = false;
                break;
            case "safe":
                permissions.AllowedPaths = new List<string> { "." };
                permissions.AllowAdmin = false;
                permissions.ConfirmTools = new List<string>
                {
                    "run_shell", "ssh_exec", "ssh_send_file", "delete_path", "serial_send",
                };
                break;
            case "full":
                permissions.AutoApproveDangerous = true;
                permissions.AllowAdmin = true;
                permissions.DeniedPaths.Clear();
                permissions.DeniedCommandPatterns.Clear();
                break;
        }
        return permissions;
    }

    public static IEnumerable<string> PresetNames() =>
        new[] { "readonly", "safe", "standard", "full" };
}

public static class PermissionEditing
{
    public static void Apply(Permissions permissions, string assignment)
    {
        var index = assignment.IndexOf('=');
        if (index <= 0)
            throw new ArgumentException("expected key=value");
        var key = assignment[..index].Trim().ToLowerInvariant();
        var value = assignment[(index + 1)..].Trim();

        switch (key)
        {
            case "profile": permissions.Profile = value; break;
            case "readonly": permissions.ReadOnly = ParseBool(value); break;
            case "allowdangeroustools": permissions.AllowDangerousTools = ParseBool(value); break;
            case "autoapprovedangerous": permissions.AutoApproveDangerous = ParseBool(value); break;
            case "network": permissions.Network = ParseBool(value); break;
            case "ssh": permissions.Ssh = ParseBool(value); break;
            case "browser": permissions.Browser = ParseBool(value); break;
            case "hardware": permissions.Hardware = ParseBool(value); break;
            case "allowadmin": permissions.AllowAdmin = ParseBool(value); break;
            case "noadmin": permissions.AllowAdmin = !ParseBool(value); break;
            case "offlinemode": permissions.OfflineMode = ParseBool(value); break;
            case "allowedtools": permissions.AllowedTools = ParseList(value); break;
            case "deniedtools": permissions.DeniedTools = ParseList(value); break;
            case "confirmtools": permissions.ConfirmTools = ParseList(value); break;
            case "allowedpaths": permissions.AllowedPaths = ParseList(value); break;
            case "deniedpaths": permissions.DeniedPaths = ParseList(value); break;
            case "allowedsshhosts": permissions.AllowedSshHosts = ParseList(value); break;
            case "deniedcommandpatterns": permissions.DeniedCommandPatterns = ParseList(value); break;
            default:
                throw new ArgumentException($"unknown permission key: {key}");
        }
    }

    public static bool ParseBool(string value) => value.Trim().ToLowerInvariant() switch
    {
        "true" or "on" or "yes" or "1" => true,
        "false" or "off" or "no" or "0" => false,
        _ => throw new ArgumentException($"expected a boolean, got '{value}'"),
    };

    public static List<string> ParseList(string value) =>
        value.Length == 0
            ? new List<string>()
            : value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .ToList();
}
