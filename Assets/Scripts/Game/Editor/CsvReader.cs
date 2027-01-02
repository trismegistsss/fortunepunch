using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using com.FortunePunch.Data;
using UnityEngine;

namespace com.FortunePunch.EditorTools
{
    // CSV с заголовком в первой строке. Запятая внутри кавычек не разделяет колонки ("9,2" - дробное число).
    public static class CsvReader
    {
        public static List<T> Read<T>(string path) where T : new()
        {
            var lines = File.ReadAllLines(path);
            var header = Split(lines[0]);
            var fields = typeof(T).GetFields(BindingFlags.Public | BindingFlags.Instance);
            var columns = new int[fields.Length];
            for (var i = 0; i < fields.Length; i++)
            {
                var name = fields[i].GetCustomAttribute<CsvColumnAttribute>()?.Name ?? fields[i].Name;
                columns[i] = header.IndexOf(name);
                if (columns[i] < 0) throw new InvalidDataException($"{path}: нет колонки «{name}»");
            }

            var rows = new List<T>();
            for (var line = 1; line < lines.Length; line++)
            {
                var cells = Split(lines[line]);
                if (cells.TrueForAll(string.IsNullOrEmpty)) continue;

                var row = new T();
                for (var i = 0; i < fields.Length; i++)
                {
                    var text = columns[i] < cells.Count ? cells[columns[i]] : string.Empty;
                    try
                    {
                        fields[i].SetValue(row, Parse(text, fields[i].FieldType));
                    }
                    catch (FormatException)
                    {
                        throw new InvalidDataException($"{path}, строка {line + 1}: «{text}» в поле {fields[i].Name}");
                    }
                }

                rows.Add(row);
            }

            Debug.Log($"[Tables] {Path.GetFileName(path)}: {rows.Count}");
            return rows;
        }

        private static object Parse(string text, Type type)
        {
            if (type == typeof(string)) return text;
            if (type == typeof(bool)) return text == "yes" || text == "on";

            var empty = text.Length == 0 || text == "-";
            if (type == typeof(int)) return empty ? 0 : int.Parse(text, CultureInfo.InvariantCulture);
            return empty ? 0f : float.Parse(text.Replace(',', '.'), CultureInfo.InvariantCulture);
        }

        public static List<string> Split(string line)
        {
            var cells = new List<string>();
            var cell = new StringBuilder();
            var quoted = false;
            foreach (var c in line)
            {
                if (c == '"') quoted = !quoted;
                else if (c == ',' && !quoted)
                {
                    cells.Add(cell.ToString().Trim());
                    cell.Clear();
                }
                else cell.Append(c);
            }

            cells.Add(cell.ToString().Trim());
            return cells;
        }
    }
}
