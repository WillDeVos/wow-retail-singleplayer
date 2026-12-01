#include "butler/policy.hpp"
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
    c.inCombat = true; REQUIRE(!maySummon(c, Request::Whistle).allowed);
    REQUIRE(!mayOffer(Service::Settings, c).allowed);
    c.inCombat = false; c.inInstance = true;
    REQUIRE(!maySummon(c, Request::Login).allowed);
    REQUIRE(!mayOffer(Service::ChangeDifficulty, c).allowed);
    c.inInstance = false; c.inBattleground = true;
    REQUIRE(!maySummon(c, Request::Whistle).allowed);
    c.inBattleground = false;
    REQUIRE(mayOffer(Service::QuestJournal, c).allowed);
    REQUIRE(mayOffer(Service::TravelPlan, c).allowed);
    REQUIRE(mayOffer(Service::Accessibility, c).allowed);
    REQUIRE(mayOffer(Service::ChangeDifficulty, c).allowed);
    const Service blocked[] = {
        Service::FreeGold, Service::FreeEquipment, Service::QuestCompletion,
        Service::Teleport, Service::ResetCooldowns, Service::AccountAdministration,
        Service::GMCommands
    };
    for (Service s : blocked) REQUIRE(!mayOffer(s, c).allowed);
    c.optedOut = true;
    REQUIRE(!maySummon(c, Request::Login).allowed);
}