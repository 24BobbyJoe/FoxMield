using System.Text.RegularExpressions;
using FoxMield.Components.Models;

namespace FoxMield.Components.Services
{
    public static class DeckTextParser
    {
        private static readonly Regex CardLine = new(
            @"^(?<quantity>\d+)\s*x?\s+(?<name>.+)$",
            RegexOptions.IgnoreCase);

        private static readonly Regex SetInformation = new(
            @"^(?<name>.+?)\s+\((?<set>[A-Za-z0-9]{2,12})\)\s+(?<number>\S+)$");

        private static readonly Regex IdentityTag = new(
            @"\s+\[(?<type>id|oracle):(?<value>[^\]]+)\]\s*$",
            RegexOptions.IgnoreCase);

        private static readonly Dictionary<string, string>
            Sections = new(StringComparer.OrdinalIgnoreCase)
            {
                ["Commander"] = "Commander",
                ["Commanders"] = "Commander",
                ["Deck"] = "Main Deck",
                ["Main"] = "Main Deck",
                ["Mainboard"] = "Main Deck",
                ["Main Deck"] = "Main Deck",
                ["Sideboard"] = "Sideboard",
                ["Maybeboard"] = "Maybeboard",
                ["Considering"] = "Maybeboard",
                ["Companion"] = "Companion"
            };

        public static List<DeckEntry> Parse(string? deckText)
        {
            if (string.IsNullOrWhiteSpace(deckText))
            {
                throw new FormatException(
                    "Please paste a deck list before importing.");
            }

            List<DeckEntry> cards = new();

            string currentSection = "Main Deck";

            string[] lines = deckText
                .TrimStart('\uFEFF')
                .Split('\n');

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();

                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                string header = line
                    .TrimStart('/', '#', ' ')
                    .TrimEnd(':')
                    .Trim();

                header = Regex.Replace(
                    header,
                    @"\s*\(\d+\)$",
                    ""
                );

                if (Sections.TryGetValue(
                    header, out string? section))
                {
                    currentSection = section;
                    continue;
                }

                if (line.StartsWith("//") ||
                    line.StartsWith("#"))
                {
                    continue;
                }

                if (line.StartsWith(
                    "SB:",
                    StringComparison.OrdinalIgnoreCase))
                {
                    currentSection = "Sideboard";
                    line = line[3..].Trim();
                }

                int quantity = 1;
                string cardName = line;

                Match match = CardLine.Match(line);

                if (match.Success)
                {
                    quantity = int.Parse(
                        match.Groups["quantity"].Value);

                    cardName =
                        match.Groups["name"].Value.Trim();
                }

                if (quantity <= 0)
                {
                    throw new FormatException(
                        $"Invalid quantity on line {i + 1}.");
                }

                Guid? cardId = null;
                Guid? oracleId = null;

                Match identityMatch =
                    IdentityTag.Match(cardName);

                while (identityMatch.Success)
                {
                    if (!Guid.TryParse(
                        identityMatch.Groups["value"].Value,
                        out Guid id) ||
                        id == Guid.Empty)
                    {
                        throw new FormatException(
                            $"Invalid card ID on line {i + 1}.");
                    }

                    string type =
                        identityMatch.Groups["type"].Value;

                    if (type.Equals(
                        "id",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        cardId = id;
                    }
                    else
                    {
                        oracleId = id;
                    }

                    cardName = cardName[
                        ..identityMatch.Index].Trim();

                    identityMatch =
                        IdentityTag.Match(cardName);
                }

                cardName = Regex.Replace(
                    cardName,
                    @"\s+(?:#\S+\s*)+$",
                    ""
                ).Trim();

                cardName = Regex.Replace(
                    cardName,
                    @"\s+\*(F|E)\*\s*$",
                    "",
                    RegexOptions.IgnoreCase
                ).Trim();

                string setCode = "";
                string collectorNumber = "";

                Match setMatch =
                    SetInformation.Match(cardName);

                if (setMatch.Success)
                {
                    cardName =
                        setMatch.Groups["name"].Value.Trim();

                    setCode =
                        setMatch.Groups["set"].Value
                            .ToLowerInvariant();

                    collectorNumber =
                        setMatch.Groups["number"].Value;
                }

                if (string.IsNullOrWhiteSpace(cardName))
                {
                    throw new FormatException(
                        $"Missing card name on line {i + 1}.");
                }

                cards.Add(new DeckEntry
                {
                    Name = cardName,
                    CardId = cardId,
                    OracleId = oracleId,
                    SetCode = setCode,
                    CollectorNumber = collectorNumber,
                    Quantity = quantity,
                    Section = currentSection
                });
            }

            return DeckImportParser.ValidateAndCombine(cards);
        }
    }
}