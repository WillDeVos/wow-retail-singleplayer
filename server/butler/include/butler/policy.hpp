#pragma once
#include <cstdint>
namespace solo_butler {
enum class Request { Login, Whistle };
enum class Service {
    QuestJournal, NearestVendorHint, TravelPlan, Settings, Accessibility,
    ChangeDifficulty, FreeGold, FreeEquipment, QuestCompletion, Teleport,
    ResetCooldowns, AccountAdministration, GMCommands
};
struct Context {
    bool inWorld = false, alive = false, inCombat = false, inInstance = false;
    bool inBattleground = false, onTaxi = false, inCinematic = false, optedOut = false;
    std::uint32_t secondsSinceLastSummon = 0;
};
struct Decision { bool allowed; const char* reason; };
Decision maySummon(const Context& context, Request request) noexcept;
Decision mayOffer(Service service, const Context& context) noexcept;
} // namespace solo_butler