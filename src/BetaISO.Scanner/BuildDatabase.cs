using System.Text.Json;
using System.Text.Json.Serialization;
using BetaISO.Core;

namespace BetaISO.Scanner;

public sealed class BuildDatabase
{
    private sealed record DatabaseDocument(
        int SchemaVersion,
        string? Description,
        List<DatabaseRule>? Rules);

    private sealed record DatabaseRule(
        int BuildNumber,
        string ProductFamily,
        ReleaseClassification Classification,
        bool Allowed,
        string EvidenceSource);

    public IReadOnlyList<EligibilityRule> Rules { get; }

    private BuildDatabase(IReadOnlyList<EligibilityRule> rules) => Rules = rules;

    public static BuildDatabase Load(string path)
    {
        if (!File.Exists(path))
            return new BuildDatabase([]);

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };
        var document = JsonSerializer.Deserialize<DatabaseDocument>(File.ReadAllText(path), options)
            ?? throw new InvalidDataException("Build database JSON is empty or invalid.");

        if (document.SchemaVersion != 1)
            throw new InvalidDataException($"Unsupported build database schema: {document.SchemaVersion}.");

        var rules = (document.Rules ?? []).Select(rule =>
        {
            if (rule.BuildNumber <= 0 || string.IsNullOrWhiteSpace(rule.ProductFamily) ||
                string.IsNullOrWhiteSpace(rule.EvidenceSource))
                throw new InvalidDataException("Every build rule needs a positive build number, product family, and evidence source.");

            return new EligibilityRule(rule.BuildNumber, rule.ProductFamily.Trim(),
                rule.Classification, rule.Allowed, rule.EvidenceSource.Trim());
        }).ToArray();

        return new BuildDatabase(rules);
    }
}
