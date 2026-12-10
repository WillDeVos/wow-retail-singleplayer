#include "butler/policy.hpp"
#include <string_view>
#define REQUIRE(expr) do { if (!(expr)) return __LINE__; } while(false)
using namespace solo_butler;
int main() {
    Context c;
    REQUIRE(!maySummon(c, Request::Login).allowed);
    c.inWorld = true; c.alive = true;
    REQUIRE(maySummon(c, Request::Login).allowed);
    REQUIRE(!maySummon(c, Request::Whistle).allowed);
    c.secondsSinceLastSummon = 90;
    REQUIRE(maySummon(c, Request::Whistle).allowed);
    REQUIRE(!maySummon(c, static_cast<Request>(99)).allowed);
    REQUIRE(std::string_view(maySummon(c, static_cast<Request>(99)).reason) == "unknown-request");

    const Service informational[] = {
        Service::QuestJournal, Service::NearestVendorHint, Service::TravelPlan,
        Service::Settings, Service::Accessibility
    };
    for (Service service : informational)
        REQUIRE(mayOffer(service, c).allowed);
    REQUIRE(mayOffer(Service::ChangeDifficulty, c).allowed);

    const Service blocked[] = {
        Service::FreeGold, Service::FreeEquipment, Service::QuestCompletion,
        Service::Teleport, Service::ResetCooldowns, Service::AccountAdministration,
        Service::GMCommands
    };
    for (Service service : blocked)
        REQUIRE(!mayOffer(service, c).allowed);
    REQUIRE(std::string_view(mayOffer(static_cast<Service>(99), c).reason) == "unknown-service");

    const bool Context::* summonUnsafeStates[] = {
        &Context::inCombat, &Context::inInstance, &Context::inBattleground,
        &Context::onTaxi, &Context::inCinematic
    };
    for (auto state : summonUnsafeStates) {
        Context blockedContext = c;
        blockedContext.*state = true;
        REQUIRE(!maySummon(blockedContext, Request::Login).allowed);
        REQUIRE(!maySummon(blockedContext, Request::Whistle).allowed);
    }

    const bool Context::* interactionUnsafeStates[] = {
        &Context::inCombat, &Context::inBattleground, &Context::onTaxi,
        &Context::inCinematic
    };
    for (auto state : interactionUnsafeStates) {
        Context blockedContext = c;
        blockedContext.*state = true;
        for (Service service : informational)
            REQUIRE(!mayOffer(service, blockedContext).allowed);
        REQUIRE(!mayOffer(Service::ChangeDifficulty, blockedContext).allowed);
    }

    Context inInstance = c;
    inInstance.inInstance = true;
    for (Service service : informational)
        REQUIRE(mayOffer(service, inInstance).allowed);
    REQUIRE(!mayOffer(Service::ChangeDifficulty, inInstance).allowed);

    Context dead = c;
    dead.alive = false;
    REQUIRE(!maySummon(dead, Request::Login).allowed);
    for (Service service : informational)
        REQUIRE(!mayOffer(service, dead).allowed);

    Context notInWorld = c;
    notInWorld.inWorld = false;
    REQUIRE(!maySummon(notInWorld, Request::Login).allowed);
    for (Service service : informational)
        REQUIRE(!mayOffer(service, notInWorld).allowed);

    c.optedOut = true;
    REQUIRE(!maySummon(c, Request::Login).allowed);
}