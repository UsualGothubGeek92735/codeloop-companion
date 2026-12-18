using System.Text.Json;
using System.Text.Json.Nodes;

namespace ScriptGPT.Companion;

public sealed record ChatSummary(string Id, string Title, string UpdatedAt, int MessageCount);

/// <summary>Reads and edits the chat history saved by the ScriptGPT desktop app.</summary>
public static class ChatManager
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string ChatsDir => Path.Combine(PermissionsStore.ConfigDir, "chats");

    public static IReadOnlyList<ChatSummary> List()
    {
        if (!Directory.Exists(ChatsDir))
            return Array.Empty<ChatSummary>();

        var chats = new List<ChatSummary>();
        foreach (var file in Directory.GetFiles(ChatsDir, "*.json"))
        {
            try
            {
                var root = JsonNode.Parse(File.ReadAllText(file)) as JsonObject;
                if (root is null)
                    continue;
                var id = root["id"]?.GetValue<string>() ?? Path.GetFileNameWithoutExtension(file);
                var title = root["title"]?.GetValue<string>() ?? "New chat";
                var updated = root["updatedAt"]?.GetValue<string>() ?? "";
                var count = root["messages"] is JsonArray messages ? messages.Count : 0;
                chats.Add(new ChatSummary(id, title, updated, count));
            }
            catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException)
            {
                // Skip a broken chat file.
            }
        }
        return chats.OrderByDescending(chat => chat.UpdatedAt, StringComparer.Ordinal).ToList();
    }

    public static bool Rename(string id, string title)
    {
        var path = PathFor(id);
        var root = Load(path);
        if (root is null)
            return false;
        root["title"] = title;
        root["updatedAt"] = DateTimeOffset.Now.ToString("o");
        File.WriteAllText(path, root.ToJsonString(JsonOptions));
        return true;
    }

    public static bool Delete(string id)
    {
        var path = PathFor(id);
        if (!File.Exists(path))
            return false;
        File.Delete(path);
        return true;
    }

    private static string PathFor(string id)
    {
        if (id.Length == 0 || !id.All(character => char.IsLetterOrDigit(character) || character == '-'))
            throw new ArgumentException("invalid chat id");
        return Path.Combine(ChatsDir, id + ".json");
    }

    private static JsonObject? Load(string path)
    {
        try
        {
            return File.Exists(path) ? JsonNode.Parse(File.ReadAllText(path)) as JsonObject : null;
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            return null;
        }
    }
}
