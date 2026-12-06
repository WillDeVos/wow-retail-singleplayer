# R195 — Hosted WPF screenshot viewport repair

## Root cause

The R194 synthetic screenshot gate rejected the original WPF render because the offscreen host window was 910 DIPs wide while RP6 readability mode renders a 960-DIP surface. The retained failure receipt showed an alpha-zero pixel at physical x=1840 (920 DIPs). A first fix enlarged the host to 1200×720 DIPs, but its hosted retest still failed at the same pixel. Keeping the root attached moved the transparent pixel to x=80, showing that the VisualBrush omitted the root background. The strict gate correctly rejected both outputs rather than accepting a partially clipped screenshot.

## Change

- Give the isolated hosted capture window 1200×720 DIPs, enough room for the original 960×540-DIP surface.
- Record actual host window dimensions in the screenshot receipt and fail before rendering if less than 984×564 DIPs.
- Run the screenshot acceptance workflow on pull requests that change the renderer, its regression tests, or the workflow itself.
- Keep the original root attached to the larger host during capture.
- Paint the original root's own `Background` brush beneath the `VisualBrush`; this preserves the actual WPF surface color while ensuring the detached drawing target does not introduce transparent pixels.
- Preserve the existing four-pixel alpha-coverage rejection, nine-image requirement, synthetic-data-only guards, and original WPF visual.

## Hosted validation

Pending exact-head GitHub-hosted CI for the root-background-composited capture. No screenshot is accepted until the native WPF capture produces all nine full-viewport images and the alpha checks pass.

## Boundaries

All screenshot inputs are synthetic on GitHub-hosted runners. No physical RP6, user display, launcher installation, client/vault, streaming provider, server, SQL/SSH, DELL, or production system was accessed or changed.
