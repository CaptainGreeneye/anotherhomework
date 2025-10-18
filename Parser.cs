using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;

namespace ConfigParserDemo
{
    public class ConfigFormatException : FormatException
    {
        public int LineNumber { get; }

        public ConfigFormatException(string message, int lineNumber, Exception inner = null)
            : base($"Помилка у рядку {lineNumber}: {message}", inner)
        {
            LineNumber = lineNumber;
        }
    }

    public static class Parser
    {
        public static (string key, string value) ParseSetting(
            string line,
            [CallerArgumentExpression("line")] string expr = "")
        {
            if (string.IsNullOrWhiteSpace(line))
                throw new ArgumentNullException(nameof(line), $"Рядок налаштування ('{expr}') не може бути порожнім або null.");

            int idx = line.IndexOf('=');
            if (idx < 0)
                throw new FormatException($"Рядок '{expr}' не містить символу '=' (value=\"{line}\").");

            string key = line[..idx].Trim();
            string value = line[(idx + 1)..].Trim();

            if (key.Length == 0)
                throw new FormatException($"Ключ у рядку '{expr}' порожній.");

            return (key, value);
        }

        public static Dictionary<string, string> ParseFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentNullException(nameof(path), "Шлях до файлу не може бути порожнім.");

            if (!File.Exists(path))
                throw new FileNotFoundException($"Файл не знайдено: {path}", path);

            var dict = new Dictionary<string, string>();
            string[] lines = File.ReadAllLines(path);

            int processedLines = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string raw = lines[i];
                string trimmed = raw.Trim();

                if (trimmed.Length == 0 || trimmed.StartsWith("#"))
                {
                    processedLines++;
                    continue;
                }

                try
                {
                    var (key, value) = ParseSetting(trimmed);
                    dict[key] = value;
                }
                catch (FormatException ex) when (ex is not ConfigFormatException)
                {
                    throw new ConfigFormatException(ex.Message, i + 1, ex);
                }
                catch (ArgumentNullException ex)
                {
                    throw new ConfigFormatException($"Порожній рядок або ключ у {nameof(ParseSetting)}.", i + 1, ex);
                }
                finally
                {
                    processedLines++;
                }
            }

            return dict;
        }
    }

    class Program
    {
        static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            string path = "config.txt";
            File.WriteAllLines(path, new[]
            {
                "# Приклад конфігу",
                "name=ДанТест",
                "lang=uk",
                "invalid_line_without_equals",
                "timeout=30",
                ""
            });

            try
            {
                var settings = Parser.ParseFile(path);
                Console.WriteLine("\nУспішно зчитані налаштування:");
                foreach (var kv in settings)
                    Console.WriteLine($"  {kv.Key} = {kv.Value}");
            }
            catch (ConfigFormatException ex)
            {
                Console.WriteLine($"\n❌ {ex.Message}");
                if (ex.InnerException != null)
                    Console.WriteLine($"   Внутрішня причина: {ex.InnerException.GetType().Name}: {ex.InnerException.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nНевідома помилка: {ex.GetType().Name}: {ex.Message}");
            }
        }
    }
}
