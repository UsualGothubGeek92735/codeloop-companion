using System.Text.Json;

namespace ScriptGPT.Companion;

public sealed record AuditEntry(
    string Timestamp,
    string Tool,
    string Decision,
    string? Reason,
    string Args,
    string Result);

public static class AuditReader
{
    public static IReadOnlyList<AuditEntry> Tail(int count, string? path = null)
    {
        path ??= PermissionsStore.AuditPath;
        if (!File.Exists(path))
            return Array.Empty<AuditEntry>();

        var entries = new List<AuditEntry>();
        foreach (var line in File.ReadLines(path).TakeLast(Math.Max(1, count)))
        {
            try
            {
                var entry = JsonSerializer.Deserialize<AuditEntry>(line);
                if (entry is not null)
                    entries.Add(entry);
            }
            catch (JsonException)
            {
                // Skip malformed lines.
            }
        }
        return entries;
    }

    public static int Count(string? path = null)
    {
        path ??= PermissionsStore.AuditPath;
        return File.Exists(path) ? File.ReadLines(path).Count() : 0;
    }
}
