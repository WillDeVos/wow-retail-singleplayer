# R176 — Safe space check before resuming an interrupted client copy

**Status:** source draft; synthetic hosted verification passed at source code head `58cbeb8bb4a3e0db74ef68eda25c1aa5f6fcb51f`.  
**Scope:** native launcher copy/recovery only.

When a user resumes a partially copied client, the launcher now checks the copy manifest against the selected source inventory and estimates required free space from the files that remain, plus the configured safety reserve. If there is not enough room, it leaves the receipt in the paused state and explains the required byte count before writing another file.

The manifest check rejects duplicate entries, entries not present in the selected source inventory, mismatched lengths and malformed SHA-256 values before a resume proceeds. Existing per-file source/destination hashes remain the authority for deciding whether a listed file can actually be skipped. The space estimate uses the validated manifest inventory; this is a preflight, not a guarantee against another process consuming disk space afterward.

The C# capacity calculation is isolated in `ClientCopyResumePolicy` and tested with arithmetic-only synthetic cases, including exact-fit, one-byte-short, reserve, overflow and invalid-input boundaries. Integration checks verify the real copy path performs manifest validation and the capacity gate before its copy loop. At that source head, GitHub-hosted R176 run [47634248737](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47634248737) passed 31 Python regression tests (including 3 R176 integration checks), 11 compiled C# capacity assertions, and the full WPF Release build. The existing R170 synthetic vault suite and cross-platform C++/documentation QA also passed in runs [47634248729](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47634248729) and [47634248726](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47634248726).

No original installation, saved vault, full client hash, game process, server, SQL, SSH, network, DELL, or client compatibility operation is used by this change or its tests. The UI can offer resume only for a saved partial copy; this work does not change any sealed verified copy.
