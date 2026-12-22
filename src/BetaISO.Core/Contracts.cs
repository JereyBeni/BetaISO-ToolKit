namespace BetaISO.Core;

public interface IIsoScanner
{
    Task<ScanResult> ScanAsync(string sourcePath, CancellationToken cancellationToken = default);
}

public interface IEligibilityValidator
{
    EligibilityStatus Validate(BuildInfo? build, IReadOnlyCollection<EligibilityRule> rules);
}

public interface IIsoBuilder
{
    Task<BuildResult> BuildAsync(BuildProfile profile, CancellationToken cancellationToken = default);
}

public interface IProgramIntegrator
{
    Task<BuildResult> IntegrateAsync(BuildProfile profile, CancellationToken cancellationToken = default);
}
