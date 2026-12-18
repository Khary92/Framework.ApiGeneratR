using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ApiGeneratR.Code.Builder;

public class MarkdownBuilder
{
    private const int IndentSize = 4;
    private readonly StringBuilder _sb = new();

    public void AddHeader(string text, int level = 1)
    {
        level = Math.Max(1, Math.Min(level, 6));
        _sb.AppendLine($"{new string('#', level)} {text}");
        _sb.AppendLine();
    }

    public void AddLine(string line = "", int indentLevel = 3)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            _sb.AppendLine();
            return;
        }

        _sb.Append(' ', indentLevel * IndentSize);
        _sb.AppendLine(line);
    }

    public void AddRawLine(string line)
    {
        _sb.AppendLine(line);
    }

    public void AddParagraph(string text)
    {
        _sb.AppendLine(text);
        _sb.AppendLine();
    }

    public void StartCodeBlock(string language = "csharp")
    {
        _sb.AppendLine($"```{language}");
    }

    public void EndCodeBlock()
    {
        _sb.AppendLine("```");
        _sb.AppendLine();
    }

    public void AddTable(IEnumerable<string> headers, IEnumerable<IEnumerable<string>> rows)
    {
        var headerList = headers.ToList();
        _sb.AppendLine($"| {string.Join(" | ", headerList.Select(EscapeTableCell))} |");
        _sb.AppendLine($"| {string.Join(" | ", headerList.Select(_ => "---"))} |");

        foreach (var row in rows)
        {
            var cells = row
                .Take(headerList.Count)
                .Select(EscapeTableCell)
                .ToList();

            while (cells.Count < headerList.Count)
                cells.Add(string.Empty);

            _sb.AppendLine($"| {string.Join(" | ", cells)} |");
        }

        _sb.AppendLine();
    }

    private static string EscapeTableCell(string? value)
    {
        return (value ?? string.Empty)
            .Replace("\\", "\\\\")
            .Replace("|", "\\|")
            .Replace("\r", " ")
            .Replace("\n", " ");
    }

    public void AddHorizontalRule()
    {
        _sb.AppendLine("---");
        _sb.AppendLine();
    }

    public override string ToString()
    {
        return _sb.ToString();
    }
}