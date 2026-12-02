# Keeping your own retail client safe

The launcher does not change or download World of Warcraft files. It makes a complete independent copy from a game installation you already own.

On your first launch, choose your existing retail game folder. The launcher checks the game version and the size of its files, then suggests places to save your copy. You can choose another drive or folder. It checks free space before copying and keeps a 5 GiB reserve.

The launcher copies every file as a separate file, compares SHA-256 checksums, and records the result privately. You can pause and resume. An unfinished copy is not marked ready for play. Existing copies are not silently replaced or deleted, even after the original updates through Battle.net.

**No background services or Windows Scheduled Tasks are required.** Leave the launcher open during copying; if you close it, reopen it to resume.

A client version can only connect when a compatible server and connection path have been verified. Today, the approved original TrinityCore source declares 12.1.5.70961, while a newer 12.1.7.71240 retail client has been observed. Simply copying or renaming the client does not make these versions compatible.

An older preservation job used a Windows Scheduled Task on the developer's computer. That tool is retired and is **not part of the public launcher**. No player should use or install it.

See [Launcher setup](LAUNCHER.md) and [Native launcher](NATIVE-LAUNCHER.md).
