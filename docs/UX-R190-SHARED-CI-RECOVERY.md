# R190 shared CI and compact recovery repair

Date: 2026-12-06

## Source change

Public draft PR #52 is stacked on draft PR #50 and leaves PR #50 and the concurrent PR #51 untouched. The repair addresses three inherited WPF checks that had become stale after the compact workspaces introduced hidden, vertical touch-pannable page viewports:

- The compact UI source ceiling now permits R189's one new explicit streaming-registration action while native layout tests remain responsible for actual panel geometry.
- The My Client recovery layout reduces the saved-copy list below 800 effective DIPs and identifies the actual border containing recovery actions.
- The R171 probe understands the wrapped original client workspace and reports synthetic geometry or a minimal exception receipt before failing.
- R177 and R178 probes validate the compact viewport's hidden vertical scrollbar, disabled horizontal scrollbar, and vertical panning policy.

## Verification

At source/test SHA `1078a7e62699eba68ab0dd7dd6dff484cb73d3d1`, all 17 applicable GitHub-hosted workflows passed. Key checks: R171 run 47697429789, R177 run 47697429708, R178 run 47697429701, and C++/documentation run 47697429706. This includes the real compiled WPF tree in synthetic 100%, 125%, and 150% layout scenarios; DPI was simulated, not measured on a physical display. A documentation-only follow-up on PR #52 is receiving a fresh final-head check.

## Boundaries

No original client, installed launcher, server, SQL, SSH, credentials, streaming provider, DELL, or production system was accessed or changed by this repair. It makes no client-compatibility or gameplay claim. All proposed changes remain draft and unmerged.
