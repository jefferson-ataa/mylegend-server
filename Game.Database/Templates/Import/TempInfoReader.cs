using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Game.Database.Templates.Import;

public static class TempInfoReader
{
    public static IEnumerable<TempInfoRecord> ReadDirectory(string directory)
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "manifest.json")));

        foreach (var section in manifest.RootElement.GetProperty("sections").EnumerateArray())
        {
            var name = section.GetProperty("name").GetString()!;
            var files = section.TryGetProperty("dir", out var sectionDirectory)
                ? section.GetProperty("parts").EnumerateArray().Select(part => Path.Combine(directory, sectionDirectory.GetString()!, part.GetString()!))
                : [Path.Combine(directory, section.GetProperty("file").GetString()!)];

            var text = string.Concat(files.Select(file => File.ReadAllText(file, Encoding.UTF8)));

            foreach (var record in ReadSection(name, text))
            {
                yield return record;
            }
        }
    }

    public static IEnumerable<TempInfoRecord> ReadSection(string section, string text)
    {
        var position = 0;

        while ((position = text.IndexOf('<', position)) >= 0)
        {
            position++;

            if (position >= text.Length || text[position] is '/' or '?' or '!')
            {
                position = text.IndexOf('>', position) + 1;

                if (position == 0)
                {
                    yield break;
                }

                continue;
            }

            var element = ReadName(text, ref position);
            var attributes = ReadAttributes(text, ref position);

            if (attributes.Count > 0)
            {
                yield return new TempInfoRecord(section, element, attributes);
            }
        }
    }

    private static List<KeyValuePair<string, string>> ReadAttributes(string text, ref int position)
    {
        var attributes = new List<KeyValuePair<string, string>>();

        while (true)
        {
            SkipWhitespace(text, ref position);

            if (position >= text.Length || text[position] is '/' or '>')
            {
                return attributes;
            }

            var name = ReadName(text, ref position);

            SkipWhitespace(text, ref position);
            Expect(text, ref position, '=');
            SkipWhitespace(text, ref position);

            var quote = text[position];

            if (quote is not ('"' or '\''))
            {
                throw new FormatException($"Expected a quoted value for attribute '{name}' at offset {position}");
            }

            var end = text.IndexOf(quote, position + 1);

            if (end < 0)
            {
                throw new FormatException($"Unterminated value for attribute '{name}' at offset {position}");
            }

            attributes.Add(new(name, Decode(text.AsSpan(position + 1, end - position - 1))));
            position = end + 1;
        }
    }

    private static string ReadName(string text, ref int position)
    {
        var start = position;

        while (position < text.Length && (char.IsLetterOrDigit(text[position]) || text[position] is '_' or ':' or '-' or '.'))
        {
            position++;
        }

        if (position == start)
        {
            throw new FormatException($"Expected a name at offset {start}");
        }

        return text[start..position];
    }

    private static void SkipWhitespace(string text, ref int position)
    {
        while (position < text.Length && char.IsWhiteSpace(text[position]))
        {
            position++;
        }
    }

    private static void Expect(string text, ref int position, char expected)
    {
        if (position >= text.Length || text[position] != expected)
        {
            throw new FormatException($"Expected '{expected}' at offset {position}");
        }

        position++;
    }

    private static string Decode(ReadOnlySpan<char> raw)
    {
        if (raw.IndexOf('&') < 0)
        {
            return raw.ToString();
        }

        var builder = new StringBuilder(raw.Length);

        for (var index = 0; index < raw.Length; index++)
        {
            var semicolon = raw[index] == '&' ? raw[index..].IndexOf(';') : -1;

            if (semicolon < 0)
            {
                builder.Append(raw[index]);
                continue;
            }

            var entity = raw.Slice(index + 1, semicolon - 1);
            string? decoded = entity switch
            {
                "lt" => "<",
                "gt" => ">",
                "amp" => "&",
                "quot" => "\"",
                "apos" => "'",
                _ when entity.StartsWith("#x") && int.TryParse(entity[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var hex) => char.ConvertFromUtf32(hex),
                _ when entity.StartsWith("#") && int.TryParse(entity[1..], NumberStyles.None, CultureInfo.InvariantCulture, out var number) => char.ConvertFromUtf32(number),
                _ => null,
            };

            if (decoded is null)
            {
                builder.Append(raw[index]);
                continue;
            }

            builder.Append(decoded);
            index += semicolon;
        }

        return builder.ToString();
    }
}
