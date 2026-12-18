using System.Globalization;
using System.Text;

namespace SIMS.Application.Common;

/// <summary>
/// Provides RFC 4180 compliant CSV serialization with UTF-8 BOM and formula-injection protection.
/// </summary>
public static class CsvExportHelper
{
    private static readonly char[] FormulaTriggerChars = ['=', '+', '-', '@', '\t', '\r'];

    /// <summary>
    /// Serializes a sequence of items into a UTF-8 (with BOM) CSV byte array.
    /// </summary>
    public static byte[] BuildCsv<T>(
        IEnumerable<T> items,
        IReadOnlyList<(string Header, Func<T, object?> ValueSelector)> columns)
    {
        var sb = new StringBuilder();

        sb.AppendLine(string.Join(",", columns.Select(c => EscapeCell(c.Header))));

        foreach (var item in items)
        {
            var row = columns.Select(c => EscapeCell(c.ValueSelector(item)));
            sb.AppendLine(string.Join(",", row));
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var content = Encoding.UTF8.GetBytes(sb.ToString());
        var result = new byte[preamble.Length + content.Length];
        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(content, 0, result, preamble.Length, content.Length);
        return result;
    }

    /// <summary>
    /// Escapes a single cell value according to RFC 4180 and neutralizes leading spreadsheet formula characters.
    /// </summary>
    public static string EscapeCell(object? value)
    {
        if (value is null)
        {
            return string.Empty;
        }

        var text = value switch
        {
            DateTime dt => dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTimeOffset dto => dto.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture) ?? string.Empty,
            _ => value.ToString() ?? string.Empty
        };

        if (text.Length > 0 && FormulaTriggerChars.Contains(text[0]))
        {
            text = "'" + text;
        }

        var requiresQuotes = text.IndexOfAny([',', '"', '\r', '\n']) >= 0;
        if (!requiresQuotes)
        {
            return text;
        }

        return $"\"{text.Replace("\"", "\"\"")}\"";
    }
}
