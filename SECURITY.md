# Security policy

## Disclosure

**Never publish a suspected credential or confidential detail in a public GitHub issue or pull request.** For a suspected leak, notify the maintainer privately using GitHub private vulnerability reporting if available, or another previously established private channel. Never paste the value into public comments.

## Contributor requirements

- Only commit code, tests, documentation, and assets that you are authorized to distribute.
- Use placeholders in `.example` files. Do not copy real values into examples.
- Check staged files, Git history, commit messages, screenshots, and generated output.
- Before a push, run `pwsh ./tools/Test-Publication.ps1` from the repository root.
- A clean automated scan is **not** a guarantee; human review is still required.
- Do not use any public pull-request workflow to execute code on personal self-hosted runners.

## If anything sensitive is committed

1. Keep the repository private or stop distribution.
2. Revoke/rotate every exposed credential; deleting a commit does not revoke a key.
3. Assess all clones, branches, tags, issues, pull requests, releases and workflow artifacts.
4. Rewrite history or recreate the public repository from a clean source snapshot when appropriate, and verify again before publishing.

See [docs/PUBLICATION-POLICY.md](docs/PUBLICATION-POLICY.md).
