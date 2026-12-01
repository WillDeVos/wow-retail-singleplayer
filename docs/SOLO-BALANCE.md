# Solo Balance — core calculation foundation

## Current implementation

Source: [server/solo_balance](../server/solo_balance/). Pure C++17 library; builds independently with CMake and runs CTest on Linux or Windows with a compiler/toolchain installed.

CalculateScale accepts the encounter context, recommended party size, current participant count, and boss flag. It outputs deterministic **health** and **outgoing-damage** multipliers and whether a scaling recommendation is active.

Rules:
- Open-world combat remains untouched.
- No scaling for unknown party size, zero players, full-sized parties or oversized groups.
- Dungeon health floor 0.25, outgoing-damage floor 0.40.
- Raid health floor 0.12, outgoing-damage floor 0.25.
- Health scales with active/recommended group size (bosses use a conservative 1.15 factor), and damage roughly follows its square root, clamped to the relevant floor and 1.0.
- Configuration constants are experimental and require actual encounter QA. Do not claim balanced gameplay from unit tests alone.

## Tests

CTests cover open-world protection, solo dungeon/raid floors, boss behaviour, full/oversized parties, invalid/empty contexts and multipliers for a range of raid sizes.

## Deliberate limitations

**No TrinityCore creature hooks or database changes are installed yet.** The library does not automatically rebalance live mobs, loot, encounter timers, heal checks, immunity phases, solo mechanics or quest requirements. A deterministic calculation alone is not a finished solo MMO. Upstream master hook interfaces must be verified and version-pinned before integration.

## Next implementation stages

1. Confirm upstream master build and exact retail client compatibility; track the upstream source SHA.
2. Add feature-flagged creature health/damage hook adapters with explicit dungeon/raid and PvP exclusions, plus telemetry without personal data.
3. Add instance script exceptions for mechanics requiring multiple players, and quest/raid completion QA.
4. Add performance/regression tests and one-player end-to-end gameplay validation on the target Linux host.

Until then, mark this component as **implemented + locally unit tested**, not game-integrated or production-ready.
