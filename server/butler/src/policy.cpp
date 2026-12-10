#include "butler/policy.hpp"
namespace solo_butler {
Decision maySummon(const Context& c, Request request) noexcept {
    if (c.optedOut) return {false, "player-opted-out"};
    if (!c.inWorld || !c.alive) return {false, "not-ready"};
    if (c.inCombat || c.inInstance || c.inBattleground || c.onTaxi || c.inCinematic)
        return {false, "unsafe-state"};
    switch (request) {
        case Request::Login:
            break;
        case Request::Whistle:
            if (c.secondsSinceLastSummon < 90)
                return {false, "whistle-cooldown"};
            break;
        default:
            return {false, "unknown-request"};
    }
    return {true, "safe"};
}
Decision mayOffer(Service s, const Context& c) noexcept {
    if (!c.inWorld || !c.alive || c.inCombat || c.onTaxi || c.inBattleground || c.inCinematic)
        return {false, "not-safe-to-interact"};
    switch (s) {
        case Service::QuestJournal:
        case Service::NearestVendorHint:
        case Service::TravelPlan:
        case Service::Settings:
        case Service::Accessibility: return {true, "information-or-preference"};
        case Service::ChangeDifficulty:
            if (c.inInstance) return {false, "difficulty-locked-in-instance"};
            return {true, "only-bounded-out-of-combat-profile"};
        case Service::FreeGold:
        case Service::FreeEquipment:
        case Service::QuestCompletion:
        case Service::Teleport:
        case Service::ResetCooldowns:
        case Service::AccountAdministration:
        case Service::GMCommands: return {false, "unfair-or-privileged"};
    }
    return {false, "unknown-service"};
}
} // namespace solo_butler
