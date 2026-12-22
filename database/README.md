# Windows build classification database

The checked-in builds.json intentionally starts empty. A build rule is an allow/deny decision and must be supported by reliable evidence.

## Rule format

Add objects to the rules array:

```json
{
  "buildNumber": 12345,
  "productFamily": "Exact ProductName from the offline SOFTWARE hive",
  "classification": "Beta",
  "allowed": true,
  "evidenceSource": "https://example.invalid/primary-evidence"
}
```

The example above is a schema illustration only, not a real Windows build record. Do not copy it as historical data.

## Requirements
- Use the exact build number read from the offline registry or independently verified source.
- Use the exact ProductName value that BISO will read. Product-family matching is exact and case-insensitive.
- Allowed classifications are Alpha, Beta, ReleaseCandidate, Rtm, ServicePack, Final, and InsiderOrDevelopment.
- RTM, ServicePack, and Final are rejected even if allowed is set to true.
- Keep one unambiguous rule per product family and build number. Duplicate rules are treated as Unverified.
- Include a source URL or a clear archival reference in evidenceSource.
- Do not infer beta status from a build number alone. Validate the product family and release channel.

If metadata is missing, rules conflict, or a build is not listed, BISO must return Unverified.
