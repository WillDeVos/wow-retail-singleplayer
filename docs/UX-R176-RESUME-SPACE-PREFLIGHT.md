# R176 — Safe space check before resuming an interrupted client copy

**Status:** source draft; hosted verification pending.  
**Scope:** native launcher copy/recovery only.

When a user resumes a partially copied client, the launcher now checks the copy manifest against the selected source inventory and estimates required free space from the files that remain, plus the configured safety reserve. If there is not enough room, it leaves the receipt in the paused state and explains the required byte count before writing another file.

The manifest check rejects duplicate entries, entries not present in the selected source inventory, mismatched lengths and malformed SHA-256 values before a resume proceeds. Existing per-file source/destination hashes remain the authority for deciding whether a listed file can actually be skipped. The space estimate uses the validated manifest inventory; this is a preflight, not a guarantee against another process consuming disk space afterward.

The C# capacity calculation is isolated in `ClientCopyResumePolicy` and tested with arithmetic-only synthetic cases, including exact-fit, one-byte-short, reserve, overflow and invalid-input boundaries. Integration checks verify the real copy path performs manifest validation and the capacity gate before its copy loop. Hosted tests also build the full WPF application.

No original installation, saved vault, full client hash, game process, server, SQL, SSH, network, DELL, or client compatibility operation is used by this change or its tests. The UI can offer resume only for a saved partial copy; this work does not change any sealed verified copy.
