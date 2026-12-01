// SPDX-License-Identifier: GPL-2.0-or-later
#include "solo_balance/balance.hpp"
#include <algorithm>
#include <cmath>

namespace solo {

Scale CalculateScale(Encounter const& e) noexcept {
    // Fail open for unaudited contexts and for missing occupancy or difficulty.
    if (e.content == ContentType::OpenWorld || e.recommendedPlayers == 0 ||
        e.activePlayers == 0 || e.activePlayers >= e.recommendedPlayers)
        return {};

    double const fraction = static_cast<double>(e.activePlayers) /
                            static_cast<double>(e.recommendedPlayers);
    // Separate conservative floors: never increase difficulty for small groups.
    double const minHealth = e.content == ContentType::Dungeon ? 0.25 : 0.12;
    double const minDamage = e.content == ContentType::Dungeon ? 0.40 : 0.25;
    double const bossHealthFactor = e.boss ? 1.15 : 1.0;

    return {
        std::clamp(fraction * bossHealthFactor, minHealth, 1.0),
        std::clamp(std::sqrt(fraction), minDamage, 1.0),
        true
    };
}

} // namespace solo
