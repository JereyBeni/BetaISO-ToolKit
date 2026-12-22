# Build Database

## Purpose

The build database is the evidence gate used to classify Windows images. Unknown builds stay Unverified.

Database file: database/builds.json.

## Rule fields

| Field | Meaning |
|---|---|
| buildNumber | Exact numeric Windows build number |
| productFamily | Product-family string expected by the scanner |
| classification | Alpha, Beta, ReleaseCandidate, InsiderOrDevelopment, Rtm, ServicePack, Final or Unknown |
| allowed | Whether the rule permits beta eligibility |
| evidenceSource | Source supporting the classification |

## Adding a rule

1. Confirm the exact build number from a reliable source.
2. Confirm the Windows product family, not just a codename.
3. Verify the release classification.
4. Record a stable source, preferably an official announcement, release note or primary artifact.
5. Check for duplicate or conflicting rules.
6. Add tests for the expected classification and unknown cases.

Do not infer beta status from filenames, ISO labels, screenshots, forum guesses or build-number patterns alone.

## Conservative behavior

- No matching rule: Unverified.
- More than one matching rule: Unverified.
- Explicit Beta rule with allowed=true: Eligible.
- Non-beta classification or allowed=false: Rejected.
- Missing or weak evidence: do not add the rule.

The database may remain empty until reliable historical research is available. Correctness is more important than completeness.
