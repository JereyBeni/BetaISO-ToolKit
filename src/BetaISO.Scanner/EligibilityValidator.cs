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
        if (!rule.Allowed || rule.Classification is ReleaseClassification.Rtm
            or ReleaseClassification.ServicePack or ReleaseClassification.Final)
            return EligibilityStatus.Rejected;

        return rule.Classification is ReleaseClassification.Alpha or ReleaseClassification.Beta
            or ReleaseClassification.ReleaseCandidate or ReleaseClassification.InsiderOrDevelopment
                ? EligibilityStatus.Eligible
                : EligibilityStatus.Unverified;
    }
}
