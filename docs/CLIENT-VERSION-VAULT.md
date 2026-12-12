Use **My Client → More copy actions → Find required client build** to search verified vaults (including drive-root PlayableClients directories) and known local installations for the exact build declared by the pinned server. On a first launch without a saved selection, only an exact verified match is selected. An existing explicit selection is never silently replaced, including when a newly preserved copy completes. If the required build is absent, browse to a lawfully obtained local backup, or use **Open official client source** for the Battle.net distribution page. Battle.net may provide a newer build; it does not guarantee historical availability. The launcher does not pull game files from unofficial archives. After obtaining an installation, inspect and preserve it with the existing SHA-256 copy workflow.


# Keeping your own retail client safe

The launcher does not change or download World of Warcraft files. It makes a complete independent copy from a game installation you already own.

On your first launch, choose your existing retail game folder. The launcher checks the game version and the size of its files, then suggests places to save your copy. You can choose another drive or folder. It checks free space before copying and keeps a 5 GiB reserve.

The launcher copies every file as a separate file, compares SHA-256 checksums, and records the result privately. You can pause and resume. An unfinished copy is not marked ready for play. Existing copies are not silently replaced or deleted, even after the original updates through Battle.net.

**No background services or Windows Scheduled Tasks are required.** Leave the launcher open during copying; if you close it, reopen it to resume.

A client version can only connect when a compatible server and connection path have been verified. Today, the approved original TrinityCore source declares 12.1.5.70961, while a newer 12.1.7.71240 retail client has been observed. Simply copying or renaming the client does not make these versions compatible.

An older preservation job used a Windows Scheduled Task on the developer's computer. That tool is retired and is **not part of the public launcher**. No player should use or install it.

See [Launcher setup](LAUNCHER.md) and [Native launcher](NATIVE-LAUNCHER.md).
