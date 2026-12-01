// SPDX-License-Identifier: GPL-2.0-or-later
#pragma once

#include <cstdint>

namespace solo {

enum class ContentType : std::uint8_t { OpenWorld, Dungeon, Raid };

struct Encounter {
    ContentType content = ContentType::OpenWorld;
    std::uint16_t recommendedPlayers = 0;
    std::uint16_t activePlayers = 0;
    bool boss = false;
};

struct Scale {
    double health = 1.0;
    double outgoingDamage = 1.0;
    bool applied = false;
};

// Pure, deterministic calculation only. It does NOT modify any TrinityCore
// creature, runtime state, database, loot table, encounter script or health.
// Integrate only after validating the exact upstream hook ABI and target build.
[[nodiscard]] Scale CalculateScale(Encounter const& encounter) noexcept;

} // namespace solo
