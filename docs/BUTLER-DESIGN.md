# Personal single-player butler: fair-play design and current implementation

## Vision

On safe login, an optional personal concierge appears nearby to reduce configuration and navigation friction. A unique Butler Whistle later recalls it, where permitted. Its identity can use character-safe cosmetic choices (name, greeting tone), but NEVER grants gameplay power.

**What exists:** server/butler is an original C++17 deny-by-default standalone policy engine with unit tests. There is NO linked TrinityCore NPC, PlayerScript, Gossip menu, whistle item/spell, spawn, settings persistence, account administration, or in-game gameplay acceptance yet.

## Suggested useful services

| Service | Allowed behavior |
| --- | --- |
| Next objective | Read-only quest recap and nearby eligible objective hints; no auto-completion |
| Service directions | Guidance toward nearby repair vendors, normal shops, innkeepers and trainers; ordinary cost, requirements and travel still apply |
| Travel diary | Route suggestion and known explored places; no free teleport or unlocked flights |
| Solo profile | Explain opt-in bounded solo difficulty adjustment at rest; never change mid-combat or in instances |
| Accessibility | Show controller/keyboard guidance and safe display/notification preferences; do not modify executable or server admin config |
| Personality | Per-character opt-in nickname/greeting and frequency preferences, no combat effects |

Optional shop interaction or portable repair is NOT allowed by default. Any later exception must honor gold costs and vendor/zone restrictions and undergo separate exploit review.

## Prohibited services

Free gold, items, gear, consumables, levels, XP, reputation, loot, quests, achievements, travel unlocks, boss skips, teleports, cooldown resets, combat buffs, account creation/password reset, database connections, GM rights/commands, firewall or server admin configuration. Client menu requests must never bypass server-side checks.

## Login and whistle rules

- Only after player enters safe world; once per login session when enabled; opt-out available.
- No summon when dead, in combat, taxi, dungeon/raid, battleground, cutscene or restricted/phased context.
- Private owner-only spawn with safe walkable placement; don't pull the player or bypass encounter boundaries.
- Whistle is optional, with at least 90-second cooldown; temporary NPC duration ~120 seconds and dismiss option.
- If blocked, notify unobtrusively or offer menu when safe; no force spawning during protected activities.
- Player preferences are per-character and persist privately only after a real server implementation exists.
- A whistle item/spell and original NPC require compatible retail DB IDs and source APIs verified against the pinned server. No overwriting default IDs or client data.

## Source and next integration

server/butler/include/butler/policy.hpp and server/butler/src/policy.cpp implement maySummon and mayOffer, blocking unsafe contexts and all privileged/game-spoiling operations. Unknown request or service values fail closed with an explicit rejection reason; they never fall through to an allowed option. server/butler/tests/policy_tests.cpp runs the standalone unit-policy acceptance, including synthetic unknown-enum and unsafe-state cases.

Actual integration will need a compatible pinned TrinityCore PlayerScript OnLogin hook, world-safe owner/phasing NPC spawn, Gossip actions on server, explicit allowed per-character settings, persistent cool-down/prefs, and correctly licensed original whistle implementation. The complete worldserver must first compile, boot and accept a real client. Extensive tests will cover relog, logout, combat, death, instances, races/classes, cross-character leakage, spam, whistle repeated use, controller input, and no player progression bypass.

Reference: https://github.com/TrinityCore/TrinityCore/blob/master/src/server/game/Scripting/ScriptMgr.h .
