#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Neokteo.EditorTools
{
    /// <summary>
    /// 엑셀과 주고받는 CSV 읽기·쓰기 (RFC 4180: 쉼표·따옴표·줄바꿈이 든 칸은 따옴표로 감싼다).
    /// 쓰기는 UTF-8(BOM 포함)이라 엑셀에서 바로 열어도 한글이 깨지지 않는다.
    /// 읽기는 UTF-8만 받는다. 엑셀에서 그냥 "CSV"로 저장하면(CP949) 오류로 알려 준다.
    /// Unity에 의존하지 않는다.
    /// </summary>
    public static class Csv
    {
        /// <summary>한 줄 = 머리글 이름 → 값. Line은 파일에서의 줄 번호(1부터, 오류 표시용)</summary>
        public sealed class Row
        {
            public int Line;
            public readonly Dictionary<string, string> Cells = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            public bool Has(string column) => Cells.ContainsKey(column);
            public string this[string column] => Cells.TryGetValue(column, out var v) ? v : "";
        }

        public sealed class Table
        {
            public readonly List<string> Headers = new List<string>();
            public readonly List<Row> Rows = new List<Row>();
            public bool HasColumn(string column) => Headers.Exists(h => string.Equals(h, column, StringComparison.OrdinalIgnoreCase));
        }

        public static Table ReadFile(string path)
        {
            string text;
            try
            {
                text = File.ReadAllText(path, new UTF8Encoding(false, true));
            }
            catch (DecoderFallbackException)
            {
                throw new InvalidDataException($"{Path.GetFileName(path)}: UTF-8이 아니다. 엑셀에서 \"CSV UTF-8(쉼표로 분리)\"로 저장해 주세요.");
            }
            return Parse(text);
        }

        /// <summary>CSV 글 → 표. 첫 줄은 머리글. 빈 줄과 id 칸이 # 로 시작하는 줄(메모)은 건너뛴다.</summary>
        public static Table Parse(string text)
        {
            var table = new Table();
            var records = Split(text.TrimStart('﻿'));
            if (records.Count == 0) return table;

            foreach (var h in records[0].Cells) table.Headers.Add(h.Trim());
            for (int r = 1; r < records.Count; r++)
            {
                var rec = records[r];
                if (rec.Cells.TrueForAll(c => string.IsNullOrWhiteSpace(c))) continue;
                if (rec.Cells.Count > 0 && rec.Cells[0].TrimStart().StartsWith("#")) continue;

                var row = new Row { Line = rec.Line };
                for (int c = 0; c < table.Headers.Count; c++)
                {
                    string header = table.Headers[c];
                    if (header.Length == 0 || row.Cells.ContainsKey(header)) continue;
                    row.Cells[header] = c < rec.Cells.Count ? rec.Cells[c].Trim() : "";
                }
                table.Rows.Add(row);
            }
            return table;
        }

        sealed class Record
        {
            public int Line;
            public readonly List<string> Cells = new List<string>();
        }

        static List<Record> Split(string text)
        {
            var records = new List<Record>();
            var cell = new StringBuilder();
            var rec = new Record { Line = 1 };
            int line = 1;
            bool quoted = false, any = false;

            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (quoted)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                        else quoted = false;
                    }
                    else
                    {
                        if (ch == '\n') line++;
                        cell.Append(ch);
                    }
                    continue;
                }

                switch (ch)
                {
                    case '"':
                        quoted = true;
                        any = true;
                        break;
                    case ',':
                        rec.Cells.Add(cell.ToString());
                        cell.Clear();
                        any = true;
                        break;
                    case '\r':
                        break;
                    case '\n':
                        rec.Cells.Add(cell.ToString());
                        cell.Clear();
                        records.Add(rec);
                        line++;
                        rec = new Record { Line = line };
                        any = false;
                        break;
                    default:
                        cell.Append(ch);
                        any = true;
                        break;
                }
            }
            if (any || cell.Length > 0)
            {
                rec.Cells.Add(cell.ToString());
                records.Add(rec);
            }
            return records;
        }

        // ---------------- 쓰기 ----------------

        public static string Write(IList<string> headers, IEnumerable<IList<string>> rows)
        {
            var sb = new StringBuilder();
            AppendLine(sb, headers);
            foreach (var row in rows) AppendLine(sb, row);
            return sb.ToString();
        }

        public static void WriteFile(string path, IList<string> headers, IEnumerable<IList<string>> rows)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, Write(headers, rows), new UTF8Encoding(true));
        }

        /// <summary>한 줄을 CSV 글로 (줄바꿈 없이)</summary>
        public static string Line(IList<string> cells)
        {
            var sb = new StringBuilder();
            AppendLine(sb, cells);
            return sb.ToString().TrimEnd('\r', '\n');
        }

        /// <summary>한 줄을 탭으로 나눈 글로 (구글 시트에 붙이면 칸마다 나뉘어 들어간다)</summary>
        public static string TsvLine(IList<string> cells)
        {
            var parts = new string[cells.Count];
            for (int i = 0; i < cells.Count; i++)
                parts[i] = (cells[i] ?? "").Replace('\t', ' ').Replace("\r", " ").Replace("\n", " ");
            return string.Join("\t", parts);
        }

        static void AppendLine(StringBuilder sb, IList<string> cells)
        {
            for (int i = 0; i < cells.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(Escape(cells[i] ?? ""));
            }
            sb.Append("\r\n");
        }

        static string Escape(string value)
        {
            bool needs = value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 || value != value.Trim();
            return needs ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
        }
    }
}
#endif
