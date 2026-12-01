using System.Text;
using System.Text.Json;
using FoxMield.Components.Models;

namespace FoxMield.Components.Services
{
    public enum DeckExportFormat
    {
        PlainText,
        Csv,
        Json,
        PlainTextWithPrintings,
        CsvWithPrintings,
        JsonWithPrintings
    }

    public static class DeckExportFormatter
    {
        public static string Generate(
            Deck deck,
            DeckExportFormat format)
        {
            ArgumentNullException.ThrowIfNull(deck);

            return format switch
            {
                DeckExportFormat.PlainText =>
                    BuildPlainText(deck, false),

                DeckExportFormat.Csv =>
                    BuildCsv(deck, false),

                DeckExportFormat.Json =>
                    BuildJson(deck, false),

                DeckExportFormat.PlainTextWithPrintings =>
                    BuildPlainText(deck, true),

                DeckExportFormat.CsvWithPrintings =>
                    BuildCsv(deck, true),

                DeckExportFormat.JsonWithPrintings =>
                    BuildJson(deck, true),

                _ => throw new ArgumentOutOfRangeException(
                    nameof(format))
            };
        }

        public static string GetExtension(
            DeckExportFormat format)
        {
            return format switch
            {
                DeckExportFormat.Csv or
                DeckExportFormat.CsvWithPrintings => ".csv",

                DeckExportFormat.Json or
                DeckExportFormat.JsonWithPrintings => ".json",

                _ => ".txt"
            };
        }

        public static string GetMediaType(
            DeckExportFormat format)
        {
            return format switch
            {
                DeckExportFormat.Csv or
                DeckExportFormat.CsvWithPrintings => "text/csv",

                DeckExportFormat.Json or
                DeckExportFormat.JsonWithPrintings =>
                    "application/json",

                _ => "text/plain"
            };
        }

        public static string GetFileName(
            Deck deck,
            DeckExportFormat format)
        {
            string safeName = new string(
                deck.Name.Select(c =>
                    char.IsLetterOrDigit(c) ||
                    c == '-' ||
                    c == '_'
                        ? c
                        : '-').ToArray()
            ).Trim('-');

            if (string.IsNullOrWhiteSpace(safeName))
            {
                safeName = "deck";
            }

            if (format is
                DeckExportFormat.PlainTextWithPrintings or
                DeckExportFormat.CsvWithPrintings or
                DeckExportFormat.JsonWithPrintings)
            {
                safeName += "-printings";
            }

            return safeName + GetExtension(format);
        }

        private static List<DeckEntry> GetSortedCards(
            Deck deck)
        {
            return deck.Cards
                .Where(c =>
                    !string.IsNullOrWhiteSpace(c.Name) &&
                    c.Quantity > 0)
                .OrderBy(c => GetSectionOrder(c.Section))
                .ThenBy(c => c.Name,
                    StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static int GetSectionOrder(string section)
        {
            return section switch
            {
                "Commander" => 0,
                "Main Deck" => 1,
                "Sideboard" => 2,
                "Maybeboard" => 3,
                "Companion" => 4,
                _ => 5
            };
        }

        private static string BuildPlainText(
            Deck deck,
            bool includePrintings)
        {
            StringBuilder builder = new();

            foreach (var group in GetSortedCards(deck)
                .GroupBy(c => c.Section))
            {
                string heading = group.Key == "Main Deck"
                    ? "Deck"
                    : group.Key;

                builder.AppendLine(heading);

                foreach (DeckEntry card in group)
                {
                    string line =
                        $"{card.Quantity} {card.Name}";

                    if (includePrintings)
                    {
                        if (!string.IsNullOrWhiteSpace(
                                card.SetCode) &&
                            !string.IsNullOrWhiteSpace(
                                card.CollectorNumber))
                        {
                            line +=
                                $" ({card.SetCode.ToUpperInvariant()})" +
                                $" {card.CollectorNumber}";
                        }

                        if (card.CardId.HasValue &&
                            card.CardId.Value != Guid.Empty)
                        {
                            line +=
                                $" [id:{card.CardId.Value}]";
                        }

                        if (card.OracleId.HasValue &&
                            card.OracleId.Value != Guid.Empty)
                        {
                            line +=
                                $" [oracle:{card.OracleId.Value}]";
                        }
                    }

                    builder.AppendLine(line);
                }

                builder.AppendLine();
            }

            return builder.ToString().TrimEnd();
        }

        private static string BuildCsv(
            Deck deck,
            bool includePrintings)
        {
            StringBuilder builder = new();

            builder.AppendLine(
                includePrintings
                    ? "Section,Quantity,Name,SetCode,CollectorNumber,CardId,OracleId"
                    : "Section,Quantity,Name");

            foreach (DeckEntry card in GetSortedCards(deck))
            {
                string line =
                    $"{EscapeCsv(card.Section)}," +
                    $"{card.Quantity}," +
                    $"{EscapeCsv(card.Name)}";

                if (includePrintings)
                {
                    line +=
                        $",{EscapeCsv(card.SetCode)}" +
                        $",{EscapeCsv(card.CollectorNumber)}" +
                        $",{EscapeCsv(card.CardId?.ToString())}" +
                        $",{EscapeCsv(card.OracleId?.ToString())}";
                }

                builder.AppendLine(line);
            }

            return builder.ToString().TrimEnd();
        }

        private static string EscapeCsv(string? value)
        {
            return "\"" +
                (value ?? "").Replace("\"", "\"\"") +
                "\"";
        }

        private static string BuildJson(
            Deck deck,
            bool includePrintings)
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };

            if (includePrintings)
            {
                var data = new
                {
                    deck.Name,
                    deck.ImportedAt,
                    Cards = GetSortedCards(deck)
                        .Select(c => new
                        {
                            c.Name,
                            c.Quantity,
                            c.Section,
                            c.CardId,
                            c.OracleId,
                            c.SetCode,
                            c.CollectorNumber
                        })
                        .ToList()
                };

                return JsonSerializer.Serialize(data, options);
            }

            var standardData = new
            {
                deck.Name,
                deck.ImportedAt,
                Cards = GetSortedCards(deck)
                    .Select(c => new
                    {
                        c.Name,
                        c.Quantity,
                        c.Section
                    })
                    .ToList()
            };

            return JsonSerializer.Serialize(
                standardData,
                options
            );
        }
    }
}