namespace ScriptGPT.Companion;

public static class ConsoleUi
{
    public static bool Color { get; } =
        !Console.IsOutputRedirected && Environment.GetEnvironmentVariable("NO_COLOR") is null;

    public static bool Unicode { get; } =
        Environment.GetEnvironmentVariable("SCRIPTGPT_ASCII") != "1" &&
        (!OperatingSystem.IsWindows() || Console.OutputEncoding.CodePage == 65001);

    public static string Glyph(string unicode, string ascii) => Unicode ? unicode : ascii;

    public static void Write(string text, ConsoleColor? color = null)
    {
        if (!Color || color is null)
        {
            Console.Write(text);
            return;
        }
        var previous = Console.ForegroundColor;
        Console.ForegroundColor = color.Value;
        Console.Write(text);
        Console.ForegroundColor = previous;
    }

    public static void Line(string text = "", ConsoleColor? color = null) =>
        Write(text + Environment.NewLine, color);

    public static void Box(string title, IEnumerable<string> lines, ConsoleColor accent = ConsoleColor.Cyan)
    {
        var list = lines.ToList();
        var width = Math.Clamp(
            Math.Max(title.Length + 4, list.DefaultIfEmpty("").Max(line => line.Length) + 4),
            34,
            78);
        var horizontal = Glyph("─", "-");
        var vertical = Glyph("│", "|");

        Line(
            $"{Glyph("╭", "+")}{horizontal} {title} " +
            $"{new string(horizontal[0], Math.Max(0, width - title.Length - 5))}{Glyph("╮", "+")}",
            accent);
        foreach (var line in list)
        {
            var text = line.Length > width - 4 ? line[..(width - 4)] : line;
            Line($"{vertical} {text.PadRight(width - 4)} {vertical}");
        }
        Line($"{Glyph("╰", "+")}{new string(horizontal[0], width - 2)}{Glyph("╯", "+")}", accent);
    }

    public static void Section(string title)
    {
        Console.WriteLine();
        Line(title.ToUpperInvariant(), ConsoleColor.DarkGray);
    }

    public static void Row(
        string key,
        string label,
        string value,
        ConsoleColor? valueColor = null,
        bool selected = false)
    {
        const int labelWidth = 28;
        var dots = new string('.', Math.Max(2, labelWidth - label.Length));
        Write(selected ? "❯ " : "  ", selected ? ConsoleColor.Cyan : ConsoleColor.DarkGray);
        Write($"{key,2}  ", selected ? ConsoleColor.Cyan : ConsoleColor.White);
        Write(label + " ");
        Write(dots + " ", ConsoleColor.DarkGray);
        Line(value, selected ? ConsoleColor.Cyan : valueColor);
    }

    public static string OnOff(bool value) => value ? "on" : "off";

    public static ConsoleColor OnOffColor(bool value) =>
        value ? ConsoleColor.Green : ConsoleColor.DarkGray;
}
