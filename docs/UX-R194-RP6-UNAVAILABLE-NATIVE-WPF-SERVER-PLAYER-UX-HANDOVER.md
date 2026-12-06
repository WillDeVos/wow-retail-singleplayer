# R194 immutable native WPF handover — RP6 unavailable

**Date:** December 6, 2026
**Repository:** WillDeVos/wow-retail-singleplayer
**Exact tested source:** 8f9b1464d81683b59d1c5cdec857504e0f9aaa9a
**Branch:** engineering/r194-native-server-player-ux-screenshots-20261206
**Pull request:** [draft PR #58](https://github.com/WillDeVos/wow-retail-singleplayer/pull/58), unmerged
**Parent:** independently verified R193 source f28b7a7079e1ba443cec70c6b5767d89426b17f3 and draft PR #56.

## Original native WPF source implemented

- Overview now has navigation-only **Set up server** and **Manage players** controls. Controller A activates shortcuts and B returns; focus moves to the existing first actionable field. Opening a page does not contact a server or run account operations.
- The Players workspace has explicit nonsecret SOAP administrator and player readiness guidance. List stays disabled until locally valid restricted SOAP administrator fields exist; Create and Reset also require player fields satisfying the existing PlayerAccounts validator. Local form readiness is NOT authentication. The original Yes/No approval, SOAP loopback, pinned SSH host identity, no-password-storage and credential rules remain intact.
- All three original asynchronous SOAP actions share a single-flight busy gate so repeated touch/gamepad activations cannot start overlapping account operations. No actual player changes were made by testing.
- RP6-readable mode now moves the four original header actions (readability, keyboard, tasks and full screen) onto a full-width second row, with a 122-DIP header. Desktop restores the original 68-DIP row. Eight original workspaces remain intact and use the existing touch-panning and gamepad A/B/D-pad navigation.
- A hosted-only nine-image synthetic original-WPF screenshot harness exists, guarded against owner-local screenshots, unverified data and image clipping. Screenshot acceptance remains blocked as explained below.

## Exact-source verification

**LENOVO:** 91 Python source/controller regression tests PASS; 23 independently compiled native C# Player-readiness assertions PASS; 44 compiled C# DPI policy assertions PASS; original XAML well-formed; documentation contract PASS. The local .NET SDK cannot build the .NET 10 WPF EXE, so the real native build is hosted.

**Windows hosted CI:** [R194 run 47709375463](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47709375463), on the exact tested source SHA above:
- Original Python WPF controller regressions and truthful docs — **PASS**.
- Compiled pure original C# Player-readiness and DPI tests — **PASS**.
- Publish original .NET 10 Windows WPF self-contained executable — **PASS**.
- Original WPF server-player focus navigation, SOAP form and controller B — **PASS**.
- Original eight-workspace RP6 and desktop synthetic acceptance — **PASS**.
- **Render nine true original WPF synthetic 1920x1080 screenshots — FAIL** by a deliberate pixel coverage gate. Therefore the source-pinned release packaging and artifact acceptance steps were SKIPPED, not claimed green.

## Screenshot blocker — do not waive

GitHub-hosted Windows constrains offscreen Window content to a smaller desktop. The initial false-green 1920x1080 PNGs either stretched previously clipped original WPF content or included transparent empty pixels. A direct capture contained only approximately 894x473 original GUI pixels; after detached single-scale drawing, the visual reached only approximately 1788x946 pixels. Strict 4-corner alpha coverage correctly rejected the output and retained an isolated seven-day synthetic diagnostic artifact. These files are **NOT accepted full-HD screenshots**, even though PNG metadata says 1920x1080. The screenshot harness, not account/controller source, is blocked.

Next: use an isolated full-HD original-WPF offscreen PresentationSource/HwndSource or an equivalently real native WPF rendering surface; require exact RenderSize, valid source pixels at all edges, nine verified image SHA-256 receipts and visual comparison. Never substitute a stretched cropped frame. Do not mark the screenshot workflow green unless actual original visual coverage is proven.

## Owner preservation and release status

- Physical Retroid Pocket 6 is unavailable; **physical touch/controller acceptance has NOT occurred** and is not required for ongoing engineering.
- Installed LENOVO launcher was last verified at v0.3.2; published v0.3.3 remains the latest accepted preview. The v0.3.4 source is **not deployed, installed or published**.
- Apollo/Sunshine registrations, service state and settings were not changed during R194; neither C:/F: original retail clients nor DELL were modified. No live SOAP, SSH, player-account, database or service operation occurred.
- All related PRs remain **draft and unmerged**. Original-client version compatibility and playable-game readiness remain official upstream TrinityCore concerns.

## Next engineering action

Preserve the newly working Players/server/header WPF source and CI policies. Independently solve the hosted actual-original-WPF screenshot clipping, then revalidate entire 1920x1080 nine-image set and source-pinned native candidate. Keep physical RP6 testing pending until the owner has the device. Do not relax security/readiness gates or automatically install the candidate.

**Status:** R194 original WPF usability and controller/source engineering verified; screenshot acceptance explicitly BLOCKED. This is a truthful immutable engineering handover, not a released or physically accepted product.
