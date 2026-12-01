// SPDX-License-Identifier: GPL-2.0-or-later
#include "solo_balance/balance.hpp"
#include <cmath>
#include <cstdlib>
#include <iostream>

namespace {
void require(bool condition, char const* message) {
    if (!condition) { std::cerr << "FAIL: " << message << '\n'; std::exit(1); }
}
void close(double actual, double expected, char const* message) {
    require(std::abs(actual - expected) < 1e-10, message);
}
}

int main() {
    using solo::ContentType;
    using solo::Encounter;
    auto s = solo::CalculateScale({ContentType::OpenWorld, 5, 1, true});
    require(!s.applied, "do not rebalance open world");
    close(s.health, 1, "open world health");
    s = solo::CalculateScale({ContentType::Dungeon, 5, 1, false});
    require(s.applied, "solo dungeon should be scaled");
    close(s.health, 0.25, "solo dungeon floor");
    close(s.outgoingDamage, std::sqrt(0.2), "solo dungeon damage");
    s = solo::CalculateScale({ContentType::Dungeon, 5, 1, true});
    close(s.health, 0.25, "boss floor");
    s = solo::CalculateScale({ContentType::Dungeon, 5, 3, true});
    close(s.health, 0.69, "boss health multiplier");
    s = solo::CalculateScale({ContentType::Raid, 20, 1, true});
    close(s.health, 0.12, "solo raid floor");
    close(s.outgoingDamage, 0.25, "solo raid damage floor");
    s = solo::CalculateScale({ContentType::Dungeon, 5, 5, true});
    require(!s.applied, "full party unchanged");
    s = solo::CalculateScale({ContentType::Dungeon, 5, 8, false});
    require(!s.applied, "oversized party unchanged");
    s = solo::CalculateScale({ContentType::Dungeon, 0, 1, false});
    require(!s.applied, "unknown recommendation unchanged");
    s = solo::CalculateScale({ContentType::Dungeon, 5, 0, false});
    require(!s.applied, "empty instance unchanged");
    for (std::uint16_t players = 1; players < 25; ++players) {
        s = solo::CalculateScale({ContentType::Raid, 25, players, false});
        require(s.health >= 0.12 && s.health <= 1, "raid health bounded");
        require(s.outgoingDamage >= 0.25 && s.outgoingDamage <= 1, "raid damage bounded");
    }
    std::cout << "solo_balance_tests: PASS\n";
}
