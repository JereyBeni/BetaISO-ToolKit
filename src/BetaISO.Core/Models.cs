namespace BetaISO.Core;

public enum MediaKind { Iso, ExtractedDirectory }
public enum ReleaseClassification { Unknown, Alpha, Beta, ReleaseCandidate, Rtm, ServicePack, Final, InsiderOrDevelopment }
public enum EligibilityStatus { Unverified, Eligible, Rejected, Unsupported }

public sealed record BuildInfo(
    string ProductName,
    string? Codename,
    Version? Version,
    int? BuildNumber,
    string? Architecture,
    ReleaseClassification Classification,
    IReadOnlyList<string> Evidence);

public sealed record ScanResult(
    string SourcePath,
    MediaKind MediaKind,
    bool HasBootImage,
    bool HasInstallImage,
    IReadOnlyList<string> DiscoveredFiles,
    BuildInfo? Build,
    IReadOnlyList<BuildInfo> Images,
    EligibilityStatus Eligibility,
    IReadOnlyList<string> Warnings,
    string Summary);

public sealed record EligibilityRule(
    int BuildNumber,
    string ProductFamily,
    ReleaseClassification Classification,
    bool Allowed,
    string EvidenceSource);

public sealed record BuildProfile(
    string SourcePath,
    string OutputPath,
    string BuilderKind,
    IReadOnlyList<string> SelectedOperations);

public sealed record BuildResult(bool Success, string OutputPath, IReadOnlyList<string> Messages);
