using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace EnterpriseTaskManagement.Application.Common.Services;

public sealed record TabularReadResult(
    bool IsSuccess,
    IReadOnlyList<IReadOnlyList<string>> Rows,
    string? ErrorCode = null,
    string? ErrorMessage = null);

/// <summary>
/// Bộ đọc tệp bảng biểu dùng chung cho Import CSV và Excel (.xlsx) mà không phụ thuộc thư viện ngoài.
/// Từ chối định dạng nhị phân .xls cũ với thông báo hướng dẫn rõ ràng.
/// </summary>
public static class TabularImportReader
{
    public static async Task<TabularReadResult> ReadRowsAsync(
        Stream sourceStream,
        string? fileName = null,
        CancellationToken cancellationToken = default)
    {
        if (sourceStream is null)
        {
            return new TabularReadResult(
                false,
                Array.Empty<IReadOnlyList<string>>(),
                "BulkImport.EmptyFile",
                "Không đọc được nội dung tệp tải lên.");
        }

        using var buffer = new MemoryStream();
        if (sourceStream.CanSeek)
        {
            sourceStream.Position = 0;
        }
        await sourceStream.CopyToAsync(buffer, cancellationToken);

        var bytes = buffer.ToArray();
        if (bytes.Length == 0)
        {
            return new TabularReadResult(
                false,
                Array.Empty<IReadOnlyList<string>>(),
                "BulkImport.EmptyFile",
                "Tệp rỗng hoặc không chứa dữ liệu.");
        }

        var ext = string.IsNullOrWhiteSpace(fileName)
            ? string.Empty
            : Path.GetExtension(fileName).Trim().ToLowerInvariant();

        // Nhận diện file Excel nhị phân cũ (.xls / OLE2 Compound File: D0 CF 11 E0)
        var isOleCompoundBinary =
            bytes.Length >= 4 &&
            bytes[0] == 0xD0 &&
            bytes[1] == 0xCF &&
            bytes[2] == 0x11 &&
            bytes[3] == 0xE0;

        if (ext == ".xls" || isOleCompoundBinary)
        {
            return new TabularReadResult(
                false,
                Array.Empty<IReadOnlyList<string>>(),
                "BulkImport.UnsupportedLegacyXls",
                "Định dạng Excel cũ (.xls) chưa được hỗ trợ. Vui lòng mở tệp bằng Excel rồi lưu lại dưới dạng .xlsx hoặc .csv và tải lên lại.");
        }

        // Nhận diện tệp ZIP / OpenXML (.xlsx: PK\x03\x04)
        var isZipSignature =
            bytes.Length >= 4 &&
            bytes[0] == 0x50 &&
            bytes[1] == 0x4B &&
            bytes[2] == 0x03 &&
            bytes[3] == 0x04;

        if (ext == ".xlsx" || isZipSignature)
        {
            return ReadXlsxRows(bytes);
        }

        return ReadCsvRows(bytes);
    }

    private static TabularReadResult ReadXlsxRows(byte[] bytes)
    {
        try
        {
            using var ms = new MemoryStream(bytes, writable: false);
            using var archive = new ZipArchive(ms, ZipArchiveMode.Read, leaveOpen: false);

            var sharedStrings = ReadSharedStrings(archive);
            var sheetEntry = ResolveFirstWorksheetEntry(archive);
            if (sheetEntry is null)
            {
                return new TabularReadResult(
                    false,
                    Array.Empty<IReadOnlyList<string>>(),
                    "BulkImport.InvalidXlsx",
                    "Không tìm thấy trang tính dữ liệu (worksheet) hợp lệ trong tệp .xlsx.");
            }

            using var sheetStream = sheetEntry.Open();
            var sheetDoc = XDocument.Load(sheetStream);
            var ns = sheetDoc.Root?.Name.Namespace ?? XNamespace.None;

            var rows = new List<IReadOnlyList<string>>();
            foreach (var rowEl in sheetDoc.Descendants(ns + "row"))
            {
                var rowValues = new List<string>();
                int fallbackColIndex = 0;

                foreach (var cellEl in rowEl.Elements(ns + "c"))
                {
                    var cellRef = cellEl.Attribute("r")?.Value;
                    var colIndex = !string.IsNullOrWhiteSpace(cellRef)
                        ? ParseColumnIndex(cellRef)
                        : fallbackColIndex;

                    if (colIndex < 0)
                        colIndex = fallbackColIndex;

                    while (rowValues.Count <= colIndex)
                    {
                        rowValues.Add(string.Empty);
                    }

                    var value = ExtractCellValue(cellEl, ns, sharedStrings);
                    rowValues[colIndex] = value.Trim();
                    fallbackColIndex = colIndex + 1;
                }

                if (rowValues.Any(v => !string.IsNullOrWhiteSpace(v)))
                {
                    rows.Add(rowValues);
                }
            }

            return new TabularReadResult(true, rows);
        }
        catch (InvalidDataException)
        {
            return new TabularReadResult(
                false,
                Array.Empty<IReadOnlyList<string>>(),
                "BulkImport.InvalidXlsx",
                "Tệp .xlsx không hợp lệ hoặc đã bị hỏng. Vui lòng kiểm tra hoặc xuất lại tệp mới.");
        }
        catch (Exception)
        {
            return new TabularReadResult(
                false,
                Array.Empty<IReadOnlyList<string>>(),
                "BulkImport.InvalidXlsx",
                "Không thể đọc tệp Excel (.xlsx). Vui lòng thử lưu lại thành .xlsx hoặc .csv chuẩn UTF-8.");
        }
    }

    private static List<string> ReadSharedStrings(ZipArchive archive)
    {
        var list = new List<string>();
        var entry = archive.GetEntry("xl/sharedStrings.xml");
        if (entry is null) return list;

        using var stream = entry.Open();
        var doc = XDocument.Load(stream);
        var ns = doc.Root?.Name.Namespace ?? XNamespace.None;

        foreach (var si in doc.Descendants(ns + "si"))
        {
            var sb = new StringBuilder();
            foreach (var t in si.Descendants(ns + "t"))
            {
                sb.Append(t.Value);
            }
            list.Add(sb.ToString());
        }

        return list;
    }

    private static ZipArchiveEntry? ResolveFirstWorksheetEntry(ZipArchive archive)
    {
        var workbookEntry = archive.GetEntry("xl/workbook.xml");
        var relsEntry = archive.GetEntry("xl/_rels/workbook.xml.rels");

        if (workbookEntry is not null && relsEntry is not null)
        {
            using var wbStream = workbookEntry.Open();
            var wbDoc = XDocument.Load(wbStream);
            var wbNs = wbDoc.Root?.Name.Namespace ?? XNamespace.None;
            XNamespace relNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

            var firstSheet = wbDoc.Descendants(wbNs + "sheet").FirstOrDefault();
            var relId = firstSheet?.Attribute(relNs + "id")?.Value;

            if (!string.IsNullOrWhiteSpace(relId))
            {
                using var relsStream = relsEntry.Open();
                var relsDoc = XDocument.Load(relsStream);
                var relRootNs = relsDoc.Root?.Name.Namespace ?? XNamespace.None;

                var target = relsDoc.Descendants(relRootNs + "Relationship")
                    .FirstOrDefault(r => string.Equals(r.Attribute("Id")?.Value, relId, StringComparison.Ordinal))
                    ?.Attribute("Target")?.Value;

                if (!string.IsNullOrWhiteSpace(target))
                {
                    var normalized = target.TrimStart('/');
                    if (!normalized.StartsWith("xl/", StringComparison.OrdinalIgnoreCase))
                    {
                        normalized = $"xl/{normalized}";
                    }
                    var matched = archive.GetEntry(normalized);
                    if (matched is not null) return matched;
                }
            }
        }

        return archive.Entries
            .Where(e => e.FullName.StartsWith("xl/worksheets/sheet", StringComparison.OrdinalIgnoreCase) &&
                        e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            .OrderBy(e => e.FullName, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
    }

    private static string ExtractCellValue(
        XElement cellEl,
        XNamespace ns,
        IReadOnlyList<string> sharedStrings)
    {
        var cellType = cellEl.Attribute("t")?.Value ?? string.Empty;

        if (string.Equals(cellType, "inlineStr", StringComparison.Ordinal))
        {
            var isEl = cellEl.Element(ns + "is");
            if (isEl is null) return string.Empty;
            var sb = new StringBuilder();
            foreach (var t in isEl.Descendants(ns + "t"))
            {
                sb.Append(t.Value);
            }
            return sb.ToString();
        }

        var vText = cellEl.Element(ns + "v")?.Value ?? string.Empty;
        if (string.Equals(cellType, "s", StringComparison.Ordinal))
        {
            if (int.TryParse(vText, out var idx) && idx >= 0 && idx < sharedStrings.Count)
            {
                return sharedStrings[idx];
            }
            return string.Empty;
        }

        return vText;
    }

    private static int ParseColumnIndex(string cellRef)
    {
        int col = 0;
        bool hasLetter = false;
        foreach (char ch in cellRef)
        {
            if (char.IsLetter(ch))
            {
                hasLetter = true;
                col = col * 26 + (char.ToUpperInvariant(ch) - 'A' + 1);
            }
            else
            {
                break;
            }
        }
        return hasLetter ? col - 1 : -1;
    }

    private static TabularReadResult ReadCsvRows(byte[] bytes)
    {
        using var ms = new MemoryStream(bytes, writable: false);
        using var reader = new StreamReader(ms, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

        var rows = new List<IReadOnlyList<string>>();
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var parsed = ParseCsvLine(line.Trim());
            if (parsed.Any(c => !string.IsNullOrWhiteSpace(c)))
            {
                rows.Add(parsed);
            }
        }

        return new TabularReadResult(true, rows);
    }

    private static List<string> ParseCsvLine(string line)
    {
        var result = new List<string>();
        bool inQuotes = false;
        var current = new StringBuilder();

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '\"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '\"')
                {
                    current.Append('\"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if ((c == ',' || c == ';') && !inQuotes)
            {
                result.Add(current.ToString().Trim());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }
        result.Add(current.ToString().Trim());
        return result;
    }
}
