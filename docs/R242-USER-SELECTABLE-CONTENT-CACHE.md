# R242 — selectable shared download cache in original native WPF launcher

**Owner request:** select any suitable local cache folder; a temporarily spacious drive is an example, never a hard-coded choice. Keep the playable client copy directory independent.

## User-facing flow

My Client → Shared download cache → Choose cache folder → Use this cache. Choosing a drive root offers a namespaced subfolder *on that selected drive*. A directory can be typed manually. The selected path is saved in native settings only after successful explicit validation and a small write probe. Use default reverts to historical protected staging without deleting any files. Status displays free space and the 1 GiB reserve. No automatic relocation.

## What uses the folder

The release-component downloader now writes SHA-256 verified assets under `<chosen>/wowrs-cache-v1/packages/<first-two-sha>/<full-sha>/<asset-name>`. A repeated component with identical checksum and filename reuses its SHA-checked file even across release tags; mismatches are refused, never overwritten. The default setting (empty) preserves existing local staging. The **native launcher self-updater is intentionally not relocated**: its original `LocalSettings.Home/packages` prerequisite remains in place for secure in-place updates and rollback.

This is working *component-package* caching. The future full Blizzard CDN/CASC client downloader is a separate engineering task and is **not** claimed complete by this PR. No legal rights to proprietary game files are asserted by this feature.

## Security

Refuse non-absolute, drive-root, unavailable/network, insufficient-space, link/junction and protected-client-overlapping paths. The selected cache uses its own subfolder, includes an extra 1 GiB capacity reserve and never clears files or modifies C:/F retail clients, G: by default, DELL, Apollo/Sunshine or the installed native launcher. No actual owner drive was accessed. Tests use disposable Windows CI temporary paths.

## Acceptance

Dedicated Windows workflow runs compiled cache-policy tests, Python source-route checks and original .NET 10 WPF compilation. Existing full WPF CI branch allowlist expanded. No merge, installation, deployment, release or generated launcher ZIP. Only the built-in self-updater may eventually upgrade the installed launcher after a separately approved release.
