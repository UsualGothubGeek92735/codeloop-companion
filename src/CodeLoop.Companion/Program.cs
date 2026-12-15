using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CodeLoop.Companion;

public static class Program
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(1.5) };

    public static int Main(string[] args)
    {
        try
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
        }
        catch (Exception)
        {
            // Redirected consoles may refuse the change.
        }
        try
        {
            Console.Title = "CodeLoop Companion";
        }
        catch (Exception)
        {
            // Not supported on every platform.
        }

        try
        {
            return Run(args);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("error: " + ex.Message);
            return 1;
        }
    }

    private static int Run(string[] args)
    {
        var options = new Options();
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--show":
                    options.Show = true;
                    break;
                case "--path":
                    options.ShowPath = true;
                    break;
                case "--reset":
                    options.Reset = true;
                    break;
                case "--profile":
                    options.Profile = Value(args, ref i, "--profile");
                    break;
                case "--set":
                    options.SetValues.Add(Value(args, ref i, "--set"));
                    break;
                case "--audit":
                    options.Audit = 20;
                    if (i + 1 < args.Length && int.TryParse(args[i + 1], out var auditCount))
                    {
                        options.Audit = Math.Clamp(auditCount, 1, 500);
                        i++;
                    }
                    break;
                case "--help":
                case "-h":
                    PrintHelp();
                    return 0;
                default:
                    throw new ArgumentException($"unknown option: {args[i]}");
            }
        }

        if (options.ShowPath)
        {
            Console.WriteLine(PermissionsStore.PermissionsPath);
            return 0;
        }

        var permissions = PermissionsStore.Load();
        if (options.Reset)
            permissions = PermissionsStore.Preset("standard");
        if (options.Profile is { } profile)
        {
            if (!PermissionsStore.PresetNames().Contains(profile, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException(
                    $"unknown profile '{profile}'. Choose: {string.Join(", ", PermissionsStore.PresetNames())}");
            permissions = PermissionsStore.Preset(profile);
        }
        foreach (var assignment in options.SetValues)
            PermissionEditing.Apply(permissions, assignment);

        if (options.Show)
        {
            Console.WriteLine(JsonSerializer.Serialize(permissions, PermissionsStore.JsonOptions));
            return 0;
        }
        if (options.Audit is int count)
        {
            ShowAudit(count);
            return 0;
        }
        if (options.Reset || options.Profile is not null || options.SetValues.Count > 0)
        {
            PermissionsStore.Save(permissions);
            Console.WriteLine($"Saved {PermissionsStore.PermissionsPath}");
            Console.WriteLine(permissions.Summary());
            return 0;
        }

        return Menu(permissions);
    }

    private static int Menu(Permissions permissions)
    {
        var model = ReadConfigValue("model") ?? "unknown";
        var ollamaUrl = ReadConfigValue("ollamaUrl") ?? "http://localhost:11434";
        var ollamaUp = CheckOllama(ollamaUrl);
        var dirty = false;

        while (true)
        {
            if (!Console.IsOutputRedirected)
                Console.Clear();
            DrawHeader(permissions, model, ollamaUrl, ollamaUp, dirty);
            DrawMenu(permissions);

            ConsoleUi.Write("choice ", ConsoleColor.Cyan);
            ConsoleUi.Write(ConsoleUi.Glyph("❯ ", "> "), ConsoleColor.DarkGray);
            var input = Console.ReadLine()?.Trim().ToLowerInvariant();
            if (input is null)
                return 1;

            switch (input)
            {
                case "0":
                    PermissionsStore.Save(permissions);
                    Console.WriteLine($"Saved {PermissionsStore.PermissionsPath}");
                    return 0;
                case "x":
                    if (!dirty || Confirm("Discard unsaved changes?"))
                        return 0;
                    break;
                case "1": permissions.ReadOnly = !permissions.ReadOnly; dirty = true; break;
                case "2": permissions.AllowDangerousTools = !permissions.AllowDangerousTools; dirty = true; break;
                case "3": permissions.AutoApproveDangerous = !permissions.AutoApproveDangerous; dirty = true; break;
                case "4": permissions.AllowAdmin = !permissions.AllowAdmin; dirty = true; break;
                case "5": permissions.OfflineMode = !permissions.OfflineMode; dirty = true; break;
                case "6": permissions.Network = !permissions.Network; dirty = true; break;
                case "7": permissions.Ssh = !permissions.Ssh; dirty = true; break;
                case "8": permissions.Browser = !permissions.Browser; dirty = true; break;
                case "9": permissions.Hardware = !permissions.Hardware; dirty = true; break;
                case "10": permissions.AllowedTools = EditList("Allowed tools", permissions.AllowedTools); dirty = true; break;
                case "11": permissions.DeniedTools = EditList("Denied tools", permissions.DeniedTools); dirty = true; break;
                case "12": permissions.ConfirmTools = EditList("Confirm tools", permissions.ConfirmTools); dirty = true; break;
                case "13": permissions.AllowedPaths = EditList("Allowed paths", permissions.AllowedPaths); dirty = true; break;
                case "14": permissions.DeniedPaths = EditList("Denied paths", permissions.DeniedPaths); dirty = true; break;
                case "15": permissions.AllowedSshHosts = EditList("Allowed SSH hosts", permissions.AllowedSshHosts); dirty = true; break;
                case "16": permissions.DeniedCommandPatterns = EditList("Blocked command rules (regex)", permissions.DeniedCommandPatterns); dirty = true; break;
                case "17":
                    ApplyProfile(ref permissions, ref dirty);
                    break;
                case "18":
                    ShowAudit(20);
                    Pause();
                    break;
                case "19":
                    Launch(permissions, ref dirty);
                    break;
                case "20":
                    Console.WriteLine(JsonSerializer.Serialize(permissions, PermissionsStore.JsonOptions));
                    Pause();
                    break;
                case "21":
                {
                    var current = ReadConfigValue("wakeWord") ?? "CodeLoop";
                    Console.Write($"New wake word [{current}]: ");
                    var entered = Console.ReadLine()?.Trim();
                    if (!string.IsNullOrEmpty(entered))
                    {
                        SetConfigValue("wakeWord", entered);
                        Console.WriteLine($"Wake word saved: {entered}");
                    }
                    Pause();
                    break;
                }
                case "22":
                {
                    var enabled = ReadConfigBool("voiceEnabled", true);
                    SetConfigBool("voiceEnabled", !enabled);
                    Console.WriteLine($"Voice chat {(!enabled ? "turned on" : "turned off")}.");
                    Pause();
                    break;
                }
                case "23":
                {
                    var currentVoice = ReadConfigValue("voiceName") ?? "";
                    var codeloop = FindOnPath("codeloop");
                    if (codeloop is not null)
                    {
                        var list = Exec.Capture(codeloop, new[] { "voices" }, timeoutMs: 20_000);
                        Console.WriteLine(list.Stdout.Trim());
                        if (list.Stderr.Trim().Length > 0)
                            Console.WriteLine(list.Stderr.Trim());
                    }
                    else
                    {
                        Console.WriteLine("codeloop was not found; you can still save a voice name for later.");
                    }

                    Console.Write($"Voice name [{(currentVoice.Length > 0 ? currentVoice : "default")}]: ");
                    var entered = Console.ReadLine()?.Trim();
                    if (!string.IsNullOrEmpty(entered))
                    {
                        SetConfigValue("voiceName", entered);
                        Console.WriteLine($"Voice saved: {entered}");
                    }

                    if (codeloop is not null)
                    {
                        Console.WriteLine("Playing an example...");
                        var preview = Exec.Interactive(codeloop, new[]
                        {
                            "voice-preview",
                            "Hi, I'm CodeLoop. This is how my voice sounds.",
                        });
                        if (preview != 0)
                            Console.WriteLine("Preview failed - is a text-to-speech engine installed? Run `codeloop voice-setup`.");
                    }
                    Pause();
                    break;
                }
                default:
                    Console.WriteLine("Unknown choice.");
                    Pause();
                    break;
            }
        }
    }

    private static void DrawHeader(
        Permissions permissions,
        string model,
        string ollamaUrl,
        bool ollamaUp,
        bool dirty)
    {
        var saved = File.Exists(PermissionsStore.PermissionsPath) ? "" : "  (defaults, not saved yet)";
        ConsoleUi.Box("CodeLoop Companion", new[]
        {
            "Manage what the CodeLoop AI is allowed to do.",
            "",
            $"permissions  {PrettyPath(PermissionsStore.PermissionsPath)}{saved}",
            $"model        {model}",
            $"ollama       {ConsoleUi.Glyph("●", "*")} {(ollamaUp ? "running" : "offline")}  {ollamaUrl}",
            $"profile      {permissions.Profile}{(dirty ? "   [unsaved changes]" : "")}",
        });
    }

    private static void DrawMenu(Permissions permissions)
    {
        ConsoleUi.Section("Capabilities");
        ConsoleUi.Row("1", "Read-only mode", ConsoleUi.OnOff(permissions.ReadOnly), ConsoleUi.OnOffColor(permissions.ReadOnly));
        ConsoleUi.Row("2", "Allow dangerous tools", ConsoleUi.OnOff(permissions.AllowDangerousTools), ConsoleUi.OnOffColor(permissions.AllowDangerousTools));
        ConsoleUi.Row("3", "Auto-approve dangerous", ConsoleUi.OnOff(permissions.AutoApproveDangerous), ConsoleUi.OnOffColor(permissions.AutoApproveDangerous));
        ConsoleUi.Row("4", "No Admin mode", ConsoleUi.OnOff(!permissions.AllowAdmin), ConsoleUi.OnOffColor(!permissions.AllowAdmin));
        ConsoleUi.Row("5", "Offline mode", ConsoleUi.OnOff(permissions.OfflineMode), ConsoleUi.OnOffColor(permissions.OfflineMode));
        ConsoleUi.Row("6", "Network access", ConsoleUi.OnOff(permissions.Network), ConsoleUi.OnOffColor(permissions.Network));
        ConsoleUi.Row("7", "SSH tools", ConsoleUi.OnOff(permissions.Ssh), ConsoleUi.OnOffColor(permissions.Ssh));
        ConsoleUi.Row("8", "Browser tools", ConsoleUi.OnOff(permissions.Browser), ConsoleUi.OnOffColor(permissions.Browser));
        ConsoleUi.Row("9", "Hardware tools", ConsoleUi.OnOff(permissions.Hardware), ConsoleUi.OnOffColor(permissions.Hardware));

        ConsoleUi.Section("Tool access");
        ConsoleUi.Row("10", "Allowed tools", ShortList(permissions.AllowedTools, "all"));
        ConsoleUi.Row("11", "Denied tools", ShortList(permissions.DeniedTools));
        ConsoleUi.Row("12", "Confirm tools", ShortList(permissions.ConfirmTools));

        ConsoleUi.Section("Paths & hosts");
        ConsoleUi.Row("13", "Allowed paths", ShortList(permissions.AllowedPaths, "any"));
        ConsoleUi.Row("14", "Denied paths", ShortList(permissions.DeniedPaths));
        ConsoleUi.Row("15", "Allowed SSH hosts", ShortList(permissions.AllowedSshHosts, "any"));
        ConsoleUi.Row("16", "Blocked command rules", permissions.DeniedCommandPatterns.Count.ToString());

        ConsoleUi.Section("Actions");
        ConsoleUi.Row("17", "Apply profile", $"current: {permissions.Profile}");
        ConsoleUi.Row("18", "View audit log", $"{AuditReader.Count()} entries");
        ConsoleUi.Row("19", "Launch CodeLoop", "");
        ConsoleUi.Row("20", "Show effective JSON", "");

        ConsoleUi.Section("Voice");
        ConsoleUi.Row("21", "Wake word", ReadConfigValue("wakeWord") ?? "CodeLoop");
        var voiceEnabled = ReadConfigBool("voiceEnabled", true);
        ConsoleUi.Row("22", "Voice chat", ConsoleUi.OnOff(voiceEnabled), ConsoleUi.OnOffColor(voiceEnabled));
        ConsoleUi.Row("23", "Voice", ReadConfigValue("voiceName") is { Length: > 0 } name ? name : "default");

        ConsoleUi.Section("Exit");
        ConsoleUi.Row("0", "Save & exit", "");
        ConsoleUi.Row("x", "Exit without saving", "");
        Console.WriteLine();
    }

    private static void ApplyProfile(ref Permissions permissions, ref bool dirty)
    {
        Console.WriteLine("Profiles: " + string.Join(", ", PermissionsStore.PresetNames()));
        Console.Write("profile> ");
        var name = Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(name))
            return;
        if (!PermissionsStore.PresetNames().Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            Console.WriteLine($"Unknown profile '{name}'.");
            Pause();
            return;
        }
        permissions = PermissionsStore.Preset(name);
        dirty = true;
    }

    private static void Launch(Permissions permissions, ref bool dirty)
    {
        if (dirty && Confirm("Save changes before launching?"))
        {
            PermissionsStore.Save(permissions);
            dirty = false;
        }

        var executable = FindOnPath("codeloop");
        if (executable is null)
        {
            Console.WriteLine("codeloop was not found on PATH. Install it from the CodeLoop repository first.");
            Pause();
            return;
        }

        Console.WriteLine($"Starting {executable} ...");
        var psi = new ProcessStartInfo(executable) { UseShellExecute = false };
        using var process = Process.Start(psi);
        process?.WaitForExit();
        Pause();
    }

    private static void ShowAudit(int count)
    {
        var entries = AuditReader.Tail(count);
        if (entries.Count == 0)
        {
            Console.WriteLine("No audit entries yet. Run CodeLoop first.");
            return;
        }
        Console.WriteLine($"Last {entries.Count} audit entries from {PermissionsStore.AuditPath}:");
        foreach (var entry in entries)
        {
            ConsoleUi.Line($"{entry.Timestamp}  {entry.Decision,-12} {entry.Tool}", ConsoleColor.Gray);
            var result = entry.Result.Replace("\r", " ").Replace("\n", " ");
            if (result.Length > 140)
                result = result[..140] + "...";
            Console.WriteLine("    " + result);
        }
    }

    private static List<string> EditList(string label, List<string> current)
    {
        Console.WriteLine($"{label} - comma separated, blank clears, '!' cancels");
        Console.WriteLine("current: " + (current.Count == 0 ? "(empty)" : string.Join(", ", current)));
        Console.Write("new> ");
        var line = Console.ReadLine();
        if (line is null || line.Trim() == "!")
            return current;
        return PermissionEditing.ParseList(line);
    }

    private static string ShortList(List<string> items, string empty = "(none)")
    {
        if (items.Count == 0)
            return empty;
        var text = string.Join(", ", items);
        return text.Length <= 46 ? text : text[..46] + "...";
    }

    private static string PrettyPath(string path)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return path.StartsWith(home, StringComparison.Ordinal) ? "~" + path[home.Length..] : path;
    }

    private static string? ReadConfigValue(string property)
    {
        try
        {
            if (!File.Exists(PermissionsStore.ConfigPath))
                return null;
            using var document = JsonDocument.Parse(File.ReadAllText(PermissionsStore.ConfigPath));
            foreach (var item in document.RootElement.EnumerateObject())
            {
                if (item.Name.Equals(property, StringComparison.OrdinalIgnoreCase) &&
                    item.Value.ValueKind == JsonValueKind.String)
                    return item.Value.GetString();
            }
        }
        catch (JsonException)
        {
            // ignore a broken config
        }
        return null;
    }

    private static void SetConfigValue(string key, string value) =>
        SetConfigNode(key, JsonValue.Create(value));

    private static void SetConfigBool(string key, bool value) =>
        SetConfigNode(key, JsonValue.Create(value));

    private static void SetConfigNode(string key, JsonNode? value)
    {
        Directory.CreateDirectory(PermissionsStore.ConfigDir);
        JsonObject root;
        if (File.Exists(PermissionsStore.ConfigPath))
        {
            try
            {
                root = JsonNode.Parse(File.ReadAllText(PermissionsStore.ConfigPath)) as JsonObject
                       ?? new JsonObject();
            }
            catch (JsonException)
            {
                root = new JsonObject();
            }
        }
        else
        {
            root = new JsonObject();
        }
        root[key] = value;
        File.WriteAllText(
            PermissionsStore.ConfigPath,
            root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }

    private static bool ReadConfigBool(string property, bool fallback)
    {
        try
        {
            if (!File.Exists(PermissionsStore.ConfigPath))
                return fallback;
            using var document = JsonDocument.Parse(File.ReadAllText(PermissionsStore.ConfigPath));
            foreach (var item in document.RootElement.EnumerateObject())
            {
                if (item.Name.Equals(property, StringComparison.OrdinalIgnoreCase) &&
                    (item.Value.ValueKind == JsonValueKind.True || item.Value.ValueKind == JsonValueKind.False))
                    return item.Value.GetBoolean();
            }
        }
        catch (JsonException)
        {
            // ignore a broken config
        }
        return fallback;
    }

    private static bool CheckOllama(string url)
    {
        try
        {
            using var response = Http.GetAsync(url.TrimEnd('/') + "/api/tags").GetAwaiter().GetResult();
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    private static string? FindOnPath(string name)
    {
        var path = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var directory in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = Path.Combine(directory, name);
            if (File.Exists(candidate))
                return candidate;
            if (OperatingSystem.IsWindows() && File.Exists(candidate + ".exe"))
                return candidate + ".exe";
        }

        if (name == "codeloop")
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var fallback = OperatingSystem.IsWindows()
                ? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "CodeLoop", "bin", "codeloop.cmd")
                : Path.Combine(home, ".local", "bin", "codeloop");
            if (File.Exists(fallback))
                return fallback;
        }
        return null;
    }

    private static bool Confirm(string question)
    {
        ConsoleUi.Write($"{ConsoleUi.Glyph("?", "?")} {question} ", ConsoleColor.Yellow);
        ConsoleUi.Write("[y/N] ", ConsoleColor.DarkGray);
        return Console.ReadLine()?.Trim().ToLowerInvariant() is "y" or "yes";
    }

    private static void Pause()
    {
        ConsoleUi.Write("press enter to continue...", ConsoleColor.DarkGray);
        Console.ReadLine();
    }

    private static string Value(string[] args, ref int index, string option)
    {
        if (index + 1 >= args.Length)
            throw new ArgumentException($"{option} needs a value");
        return args[++index];
    }

    private static void PrintHelp()
    {
        Console.WriteLine("""
CodeLoop Companion - manage CodeLoop's permissions and capabilities.

Usage:
  codeloop-companion                     interactive permission manager
  codeloop-companion --show              print the effective permissions JSON
  codeloop-companion --path              print the permissions file path
  codeloop-companion --profile <name>     apply a profile and save (readonly, safe, standard, full)
  codeloop-companion --set key=value      change one setting and save (repeatable)
  codeloop-companion --reset             reset to the standard profile and save
  codeloop-companion --audit [count]      show recent CodeLoop tool calls
  codeloop-companion --help              show this help

Examples:
  codeloop-companion --profile safe
  codeloop-companion --set network=false --set allowedSshHosts=myserver,*.example.com
  codeloop-companion --set deniedPaths="~/.ssh,~/secrets"
  codeloop-companion --audit 50
""");
    }

    private sealed class Options
    {
        public bool Show { get; set; }
        public bool ShowPath { get; set; }
        public bool Reset { get; set; }
        public string? Profile { get; set; }
        public List<string> SetValues { get; } = new();
        public int? Audit { get; set; }
    }
}
