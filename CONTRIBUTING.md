# Contributing

Thanks for considering a contribution to BetaISO Toolkit.

## Before opening a pull request

- Search existing issues to avoid duplicate work.
- Keep changes focused and explain the problem they solve.
- Do not add guessed historical build classifications.
- Do not commit Windows ISO files, proprietary binaries, credentials or private test media.
- Add or update tests for behavior changes.
- Update documentation when capabilities, requirements or compatibility change.

## Development setup

1. Install the .NET 10 SDK.
2. Install external tools listed in docs/INSTALLATION.md.
3. Clone the repository.
4. Run:

    dotnet restore BetaISO.sln
    dotnet build BetaISO.sln --configuration Release

## Build database contributions

Every new rule must include a reliable evidence source and exact product-family/build match. Explain how the source supports the classification. Speculative rules will not be accepted.

## Pull request checklist

- [ ] The change has a clear description.
- [ ] The solution builds in Release configuration.
- [ ] Relevant tests pass or missing tests are explained.
- [ ] Documentation is updated.
- [ ] No copyrighted media, secrets or unnecessary binaries are included.

Contributions are provided under the repository's MIT License, subject to applicable law.
