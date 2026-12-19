using System.Text.Json;
using ScriptGPT.Companion;

var tests = new List<(string Name, Action Body)>
{
    ("profile presets", () =>
    {
        var safe = PermissionsStore.Preset("safe");
        Assert(safe.AllowedPaths.Contains("."), "safe limits file access to the working directory");
        Assert(safe.ConfirmTools.Contains("run_shell"), "safe confirms shell commands");
        var full = PermissionsStore.Preset("full");
        Assert(full.AutoApproveDangerous, "full auto-approves dangerous tools");
        Assert(full.DeniedPaths.Count == 0, "full clears denied paths");
        var readOnly = PermissionsStore.Preset("readonly");
        Assert(readOnly.ReadOnly, "readonly profile");
    }),
    ("boolean and list parsing", () =>
    {
        Assert(PermissionEditing.ParseBool("on"), "on is true");
        Assert(!PermissionEditing.ParseBool("off"), "off is false");
        Assert(PermissionEditing.ParseList("a, b,,c").SequenceEqual(new[] { "a", "b", "c" }), "list parsing");
        Assert(PermissionEditing.ParseList("").Count == 0, "blank clears a list");
    }),
    ("apply key=value settings", () =>
    {
        var permissions = new Permissions();
        PermissionEditing.Apply(permissions, "network=false");
        PermissionEditing.Apply(permissions, "readOnly=yes");
        PermissionEditing.Apply(permissions, "allowedSshHosts=box,*.example.com");
        Assert(!permissions.Network, "network toggled");
        Assert(permissions.ReadOnly, "read-only toggled");
        Assert(permissions.AllowedSshHosts.Count == 2, "ssh hosts parsed");
    }),
    ("No Admin toggle", () =>
    {
        var permissions = new Permissions();
        PermissionEditing.Apply(permissions, "noAdmin=true");
        Assert(!permissions.AllowAdmin, "No Admin turns off elevated rights");
        PermissionEditing.Apply(permissions, "allowAdmin=true");
        Assert(permissions.AllowAdmin, "allowAdmin restores them");
        Assert(!PermissionsStore.Preset("safe").AllowAdmin, "safe profile uses No Admin");
    }),
    ("Offline mode toggle", () =>
    {
        var permissions = new Permissions();
        PermissionEditing.Apply(permissions, "offlineMode=true");
        Assert(permissions.OfflineMode, "offline mode enabled");
        PermissionEditing.Apply(permissions, "offlineMode=false");
        Assert(!permissions.OfflineMode, "offline mode disabled");
    }),
    ("permissions round-trip through disk", () =>
    {
        var directory = Path.Combine(Path.GetTempPath(), "companion-test-" + Guid.NewGuid().ToString("N"));
        var previous = Environment.GetEnvironmentVariable("SCRIPTGPT_CONFIG_DIR");
        Environment.SetEnvironmentVariable("SCRIPTGPT_CONFIG_DIR", directory);
        try
        {
            var permissions = PermissionsStore.Preset("safe");
            permissions.DeniedTools.Add("run_shell");
            PermissionsStore.Save(permissions);
            Assert(File.Exists(PermissionsStore.PermissionsPath), "file written");
            var loaded = PermissionsStore.Load();
            Assert(loaded.Profile == "safe", "profile persisted");
            Assert(loaded.DeniedTools.Contains("run_shell"), "denied tools persisted");
            Assert(loaded.AllowedPaths.Contains("."), "allowed paths persisted");
        }
        finally
        {
            Environment.SetEnvironmentVariable("SCRIPTGPT_CONFIG_DIR", previous);
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }),
    ("audit tail", () =>
    {
        var path = Path.Combine(Path.GetTempPath(), "companion-audit-" + Guid.NewGuid().ToString("N") + ".jsonl");
        try
        {
            File.WriteAllLines(path, new[]
            {
                JsonSerializer.Serialize(new AuditEntry("t1", "read_file", "Allow", null, "{}", "one")),
                JsonSerializer.Serialize(new AuditEntry("t2", "run_shell", "Confirmed", "dangerous", "{}", "two")),
                JsonSerializer.Serialize(new AuditEntry("t3", "write_file", "Allow", null, "{}", "three")),
            });
            var entries = AuditReader.Tail(2, path);
            Assert(entries.Count == 2, "only the last two");
            Assert(entries[1].Tool == "write_file", "newest last");
            Assert(AuditReader.Count(path) == 3, "count");
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }),
    ("chat manager lists, renames and deletes", () =>
    {
        var directory = Path.Combine(Path.GetTempPath(), "companion-chats-" + Guid.NewGuid().ToString("N"));
        var previous = Environment.GetEnvironmentVariable("SCRIPTGPT_CONFIG_DIR");
        Environment.SetEnvironmentVariable("SCRIPTGPT_CONFIG_DIR", directory);
        try
        {
            Directory.CreateDirectory(Path.Combine(directory, "chats"));
            File.WriteAllText(
                Path.Combine(directory, "chats", "abc-123.json"),
                """{"id":"abc-123","title":"Old","updatedAt":"2026-01-01T00:00:00Z","messages":[{"role":"user","text":"hi"}]}""");
            var chats = ChatManager.List();
            Assert(chats.Count == 1 && chats[0].Title == "Old", "chat listed");
            Assert(ChatManager.Rename("abc-123", "New"), "rename succeeded");
            Assert(ChatManager.List()[0].Title == "New", "title updated");
            Assert(ChatManager.Delete("abc-123"), "delete succeeded");
            Assert(ChatManager.List().Count == 0, "chat removed");
        }
        finally
        {
            Environment.SetEnvironmentVariable("SCRIPTGPT_CONFIG_DIR", previous);
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }),
    ("updater version and asset selection", () =>
    {
        Assert(Updater.ParseVersion("v1.2.3") == new Version(1, 2, 3), "version parsed");
        Assert(Updater.AssetNameFor("linux", "arm64") == "scriptgpt-companion-linux-arm64", "linux asset");
        Assert(Updater.AssetNameFor("windows", "x64") == "scriptgpt-companion-windows-x86_64.exe", "windows asset");
    }),
};

var failed = 0;
foreach (var (name, body) in tests)
{
    try
    {
        body();
        Console.WriteLine($"ok   {name}");
    }
    catch (Exception ex)
    {
        failed++;
        Console.WriteLine($"FAIL {name}: {ex.Message}");
    }
}
Console.WriteLine($"{tests.Count - failed}/{tests.Count} tests passed");
return failed == 0 ? 0 : 1;

static void Assert(bool condition, string message)
{
    if (!condition)
        throw new Exception(message);
}
