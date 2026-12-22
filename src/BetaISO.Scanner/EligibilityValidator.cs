using BetaISO.Core;

namespace BetaISO.Scanner;

public sealed class EligibilityValidator : IEligibilityValidator
{
    public EligibilityStatus Validate(BuildInfo? build, IReadOnlyCollection<EligibilityRule> rules)
    {
        if (build?.BuildNumber is null)
            return EligibilityStatus.Unverified;

        var matches = rules.Where(rule =>
            rule.BuildNumber == build.BuildNumber.Value &&
            string.Equals(rule.ProductFamily, build.ProductName, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (matches.Length != 1)
            return EligibilityStatus.Unverified;

        var rule = matches[0];
        if (!rule.Allowed)
            return EligibilityStatus.Rejected;

        return rule.Classification switch
        {
            ReleaseClassification.Beta => EligibilityStatus.Eligible,
            ReleaseClassification.Unknown => EligibilityStatus.Unverified,
            _ => EligibilityStatus.Rejected
        };
    }
}
