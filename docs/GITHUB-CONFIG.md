# Public GitHub repository configuration

Canonical repository: https://github.com/WillDeVos/wow-retail-singleplayer
Priority order: P0 GitHub, P1 server, P2 client, P3 customizations.

## Enabled/verified controls

- Repository visibility PUBLIC with GitHub no-reply commit metadata. Historical private Git remains separate.
- Protected main: linear history, owner/admin enforcement, no force push and no deletion.
- Additional public version-tag ruleset protects matching version tags from rewrite or deletion.
- Secret scanning and push protection, Dependabot alerts and automated security fixes enabled. Private vulnerability reporting is enabled for responsible disclosures.
- Weekly Dependabot GitHub Actions updates; pinned official checkout action in source CI.
- CodeQL default setup configured and GitHub code-scanning APIs accessible; inspect new findings after changes.
- Public Issues, Discussions, Wiki, Projects and useful topic classification enabled.
- CODEOWNERS, PR template, bug/feature forms, Code of Conduct, support guidance, security policy and generated release-changelog categories are maintained in Git.
- GitHub Actions uses only standard public GitHub-hosted runners and read-only permissions. Existing Linux source CI is Ubuntu 24.04; a separate Windows hosted source-CI job is added. Neither should be presented as the exact Ubuntu 26.04/Windows 11 release acceptance.
- Public engineering docs under docs/ and site entrypoint are suitable for GitHub Pages. No custom domain or proprietary media.

## Release safeguards

- GitHub Releases is the destination for **reviewed binaries**; none are certified for release yet.
- Binary release target names must identify Windows 11 x64 and Ubuntu 26.04 x86-64 distinctly, with a matching source commit and two independent runtime test receipts.
- tools/Test-BinaryRelease.ps1 is intentionally read-only and refuses missing/full server inputs, incompatible architecture, mismatched source receipts or missing corresponding-source bundle.
- docs/RELEASES.md lists GPL v2/source compliance, upstream notice retention, OpenSSL linking exception, third-party library licensing, proprietary game exclusions and manual legal review.
- Artifacts use explicit version, notices, SBOM, checksums and where possible verifiable provenance/attestations.
- A draft Release may be assembled for final review **only after real binaries and their source have been verified**. Do not publish a fake or unit-test-only worldserver.

## Notes and unresolved gates

- Public CI jobs consume no paid runner minutes when using the standard hosted runners provided for public repositories. Avoid any premium runner or billable feature.
- No publicly accessible self-hosted runner should execute untrusted pull request code.
- GitHub Wiki and Projects are enabled, but no Projects board was created: the current GitHub CLI authorization lacks the Projects scope. Four GitHub milestones and actionable issues are available without that additional authorization. Avoid contradictory wiki content.
- GitHub Pages is enabled from public main /docs; the Pages deployment workflow completed successfully. Canonical published site: https://willdevos.github.io/wow-retail-singleplayer/.
- Production server credentials, personal SSH connections, internal network details and retail client data never belong in issues, handovers, logs or releases.
- No full TrinityCore server binary and no actual game authentication has been verified from this repository yet.