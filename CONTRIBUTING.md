# Contributing

The public GitHub main branch is the authoritative record of publishable work. Update code, tests, roadmap and documentation together; push each verified milestone and confirm the remote SHA. Community contributions arrive through pull requests for review.

Before a PR, compile the standalone module and run CTest, run the publication script with a local verified Gitleaks binary, review all changed files and commit author metadata for personal information, and validate copyright/license rights.

Never submit secrets, private addresses/hostnames, proprietary game files, account data, extracted game content or personally identifying logs. Use generic example values.

CI uses GitHub-hosted runners and read-only GitHub token permissions. Do not execute public PR code on home/office self-hosted runners or use pull_request_target to run untrusted code.

## Current-documentation requirement

Every engineering commit must update docs/ROADMAP.md and create a durable docs/handovers revision in the SAME commit. Update docs/PROJECT-STATUS.json and the README latest handover reference, and link visitor features from docs/index.md. GitHub-hosted CI runs tools/check_docs.py and tests/test_setup_wizard.py on Windows and Ubuntu, rejecting stale documentation and premature gameplay claims.
