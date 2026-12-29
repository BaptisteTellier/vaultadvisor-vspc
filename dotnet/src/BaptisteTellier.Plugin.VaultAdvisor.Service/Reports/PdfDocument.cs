using System.Globalization;
using System.Text;

namespace BaptisteTellier.Plugin.VaultAdvisor.Reports;

public readonly record struct PdfColor(byte R, byte G, byte B)
{
    public static readonly PdfColor Text = new(0x22, 0x2B, 0x33);
    public static readonly PdfColor Muted = new(0x5F, 0x6B, 0x76);
    public static readonly PdfColor Accent = new(0x00, 0x7A, 0x4D);
    public static readonly PdfColor Band = new(0xEE, 0xF3, 0xF1);
    public static readonly PdfColor Line = new(0xD4, 0xDB, 0xDF);
}

/// <summary>
/// A small writer for text and tables on A4 pages, with the Helvetica that every PDF reader has. So the plugin needs no PDF
/// library. The characters are those of Windows-1252: another one becomes a question mark.
/// </summary>
public sealed class PdfDocument
{
    public const double Width = 595;
    public const double Height = 842;
    public const double Margin = 50;
    private const double Bottom = 70;

    // The widths of the characters 32 to 126 in thousandths of the size, from the metrics of Helvetica.
    private static readonly int[] Widths =
    [
        278, 278, 355, 556, 556, 889, 667, 191, 333, 333, 389, 584, 278, 333, 278, 278, 556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 278, 278, 584, 584, 584, 556,
        1015, 667, 667, 722, 722, 667, 611, 778, 722, 278, 500, 667, 556, 833, 722, 778, 667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 278, 278, 278, 469, 556,
        333, 556, 556, 500, 556, 556, 278, 556, 556, 222, 222, 500, 222, 833, 556, 556, 556, 556, 333, 500, 278, 556, 500, 722, 500, 500, 500, 334, 260, 334, 584,
    ];

    private readonly List<StringBuilder> _pages = [new()];

    /// <summary>The distance from the top of the page to the next line.</summary>
    public double Y { get; private set; } = Margin;

    public void Space(double points) => Y += points;

    /// <summary>Starts a page when less than this is left on the current one.</summary>
    public void Need(double points)
    {
        if (Y + points <= Height - Bottom)
            return;
        _pages.Add(new StringBuilder());
        Y = Margin;
    }

    public void Paragraph(string text, double size = 10, bool bold = false, PdfColor? color = null)
    {
        foreach (var line in Wrap(text, Width - 2 * Margin, size, bold))
        {
            Need(size * 1.4);
            Draw(line, Margin, Y + size, size, bold, color ?? PdfColor.Text);
            Y += size * 1.4;
        }
    }

    /// <summary>A table. The first column takes the space that the others leave, and a text that is too long for its cell is cut.</summary>
    public void Table(IReadOnlyList<string> header, IReadOnlyList<IReadOnlyList<string>> rows, IReadOnlyList<double> otherWidths)
    {
        const double height = 18;
        void Row(IReadOnlyList<string> cells, bool bold)
        {
            var x = Margin;
            var first = Width - 2 * Margin - otherWidths.Sum();
            for (var column = 0; column < cells.Count; column++)
            {
                var width = column == 0 ? first : otherWidths[column - 1];
                var text = Cut(cells[column], width - 10, 9, bold);
                Draw(text, column == 0 ? x + 5 : x + width - 5 - Measure(text, 9, bold), Y + 12, 9, bold, PdfColor.Text);
                x += width;
            }

            Fill(Margin, Y + height, Width - 2 * Margin, 0.5, PdfColor.Line);
            Y += height;
        }

        void Header()
        {
            Fill(Margin, Y, Width - 2 * Margin, height, PdfColor.Band);
            Row(header, bold: true);
        }

        Need(height * 2);
        Header();
        foreach (var row in rows)
        {
            var pages = _pages.Count;
            Need(height);
            if (_pages.Count != pages)
                Header();
            Row(row, bold: false);
        }
    }

    public void Rule(PdfColor color)
    {
        Fill(Margin, Y, Width - 2 * Margin, 2, color);
        Y += 2;
    }

    /// <summary>The file, with the footer and the number on each page.</summary>
    public byte[] Save(string title, string footer)
    {
        List<byte[]> objects =
        [
            Ascii("<< /Type /Catalog /Pages 2 0 R >>"),
            Ascii($"<< /Type /Pages /Count {_pages.Count} /Kids [{string.Join(' ', _pages.Select((_, index) => $"{6 + index * 2} 0 R"))}] >>"),
            Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"),
            Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"),
            [.. Ascii("<< /Title ("), .. Escaped(title), .. Ascii(") /Producer (Vault Advisor) >>")],
        ];
        for (var index = 0; index < _pages.Count; index++)
        {
            var content = _pages[index];
            var number = $"{index + 1} / {_pages.Count}";
            Append(content, Cut(footer, Width - 2 * Margin - 60, 8, false), Margin, Height - 35, 8, false, PdfColor.Muted);
            Append(content, number, Width - Margin - Measure(number, 8, false), Height - 35, 8, false, PdfColor.Muted);
            var stream = Encoding.Latin1.GetBytes(content.ToString());
            objects.Add(Ascii($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {Width} {Height}] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {7 + index * 2} 0 R >>"));
            objects.Add([.. Ascii($"<< /Length {stream.Length} >>\nstream\n"), .. stream, .. Ascii("\nendstream")]);
        }

        using var file = new MemoryStream();
        file.Write(Ascii("%PDF-1.4\n"));
        var offsets = new List<long>();
        for (var index = 0; index < objects.Count; index++)
        {
            offsets.Add(file.Position);
            file.Write(Ascii($"{index + 1} 0 obj\n"));
            file.Write(objects[index]);
            file.Write(Ascii("\nendobj\n"));
        }

        var start = file.Position;
        file.Write(Ascii($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n"));
        foreach (var offset in offsets)
            file.Write(Ascii($"{offset:D10} 00000 n \n"));
        file.Write(Ascii($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R /Info 5 0 R >>\nstartxref\n{start}\n%%EOF\n"));
        return file.ToArray();
    }

    private void Draw(string text, double x, double baseline, double size, bool bold, PdfColor color) => Append(_pages[^1], text, x, baseline, size, bold, color);

    private static void Append(StringBuilder page, string text, double x, double baseline, double size, bool bold, PdfColor color) =>
        page.Append("BT ").Append(Fill(color)).Append(bold ? " /F2 " : " /F1 ").Append(Number(size)).Append(" Tf ").Append(Number(x)).Append(' ').Append(Number(Height - baseline)).Append(" Td (")
            .Append(Encoding.Latin1.GetString(Escaped(text))).Append(") Tj ET\n");

    private void Fill(double x, double top, double width, double height, PdfColor color) =>
        _pages[^1].Append(Fill(color)).Append(' ').Append(Number(x)).Append(' ').Append(Number(Height - top - height)).Append(' ').Append(Number(width)).Append(' ').Append(Number(height)).Append(" re f\n");

    private static string Fill(PdfColor color) => $"{Number(color.R / 255d)} {Number(color.G / 255d)} {Number(color.B / 255d)} rg";

    private static string Number(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private static double Measure(string text, double size, bool bold) =>
        text.Sum(character => character is >= ' ' and <= '~' ? Widths[character - ' '] : character is '\u00A0' or '\u202F' ? Widths[0] : 556) * size / 1000 * (bold ? 1.07 : 1);

    private static string Cut(string text, double width, double size, bool bold)
    {
        if (Measure(text, size, bold) <= width)
            return text;
        while (text.Length > 0 && Measure(text + "...", size, bold) > width)
            text = text[..^1];
        return text + "...";
    }

    private static IEnumerable<string> Wrap(string text, double width, double size, bool bold)
    {
        var line = "";
        foreach (var word in text.Split(' '))
        {
            var longer = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length > 0 && Measure(longer, size, bold) > width)
            {
                yield return line;
                line = word;
            }
            else
            {
                line = longer;
            }
        }

        yield return Cut(line, width, size, bold);
    }

    private static byte[] Ascii(string text) => Encoding.ASCII.GetBytes(text);

    /// <summary>The text as Windows-1252 bytes, with what ends or nests a string in a PDF made harmless.</summary>
    private static byte[] Escaped(string text)
    {
        var bytes = new List<byte>(text.Length);
        foreach (var character in text)
        {
            var code = character switch
            {
                '€' => 0x80, '…' => 0x85, 'Œ' => 0x8C, '‘' => 0x91, '’' => 0x92, '“' => 0x93, '”' => 0x94, '–' => 0x96, '—' => 0x97, 'œ' => 0x9C,
                '\u202F' => 0xA0,
                < ' ' => ' ',
                <= '~' => character,
                >= '\u00A0' and <= '\u00FF' => character,
                _ => '?',
            };
            if (code is '(' or ')' or '\\')
                bytes.Add(0x5C);
            bytes.Add(Convert.ToByte(code));
        }

        return [.. bytes];
    }
}
