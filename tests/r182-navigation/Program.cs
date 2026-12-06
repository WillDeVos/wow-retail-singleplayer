using WoWRetailLauncher.Services;
var checks=0;
void Check(bool ok,string detail)
{
    if(!ok)throw new InvalidOperationException("R182_NATIVE_FAIL: "+detail);
    checks++;
}
int Move(int index,int direction,params bool[] choices)
    =>LauncherSelectionPolicy.Move(index,choices,direction);
Check(Move(0,1,true,true)==1,"next enabled");
Check(Move(1,-1,true,true)==0,"previous enabled");
Check(Move(1,1,true,true)==0,"wrap forwards");
Check(Move(0,-1,true,true)==1,"wrap backwards");
Check(Move(0,1,true,false,true)==2,"skip disabled next");
Check(Move(2,-1,true,false,true)==0,"skip disabled before");
Check(Move(2,1,false,true,false)==1,"only enabled in list");
Check(Move(1,-1,false,true,false)==1,"stay when one enabled");
Check(Move(1,1,false,false,false)==-1,"refuse all disabled");
Check(Move(0,1)==-1,"empty selector");
Check(Move(0,0,true)==-1,"reject unexpected D-pad action");
Check(Move(0,2,true)==-1,"reject out of range direction");
Check(Move(-1,1,true,false)==0,"empty focus chooses first valid");
Check(Move(-1,-1,true,false)==0,"reverse from empty focus");
Check(Move(999,1,true,false,true)==0,"out-of-range focus bounded");
var provider="Sunshine";
StreamingHostDiscovery.Snapshot S(string state,int count=0,bool exact=false)
    =>new(provider,state,count,exact,"Fixture only");
var current=StreamingEntryReadiness.Review(S("Current",1,true));
Check(current.Decision=="CandidateMatch","exact candidate is only candidate, never verified ownership");
Check(!current.CanWriteProviderConfiguration,"current cannot trigger writes");
Check(!current.RequiresSeparateApproval,"read-only candidate needs no approval");
var notExact=StreamingEntryReadiness.Review(S("Current",1,false));
Check(notExact.Decision=="Unavailable","inconsistent exact state fails closed");
Check(StreamingEntryReadiness.Review(S("Current",2,true)).Decision=="Unavailable",
    "ambiguous current cannot be treated as candidate");
foreach(var state in new[]{"Missing","NotFound","Stale","Duplicates"})
{
    var p=StreamingEntryReadiness.Review(S(state));
    Check(!p.CanWriteProviderConfiguration,"no writable state: "+state);
    Check(p.RequiresSeparateApproval,"all modifications require independent approval: "+state);
    Check(p.Decision!="CandidateMatch","cannot claim already configured: "+state);
}
var unavailable=StreamingEntryReadiness.Review(S("Unavailable"));
Check(!unavailable.RequiresSeparateApproval&&!unavailable.CanWriteProviderConfiguration,
    "unavailable never approves speculative mutation");
var unknown=StreamingEntryReadiness.Review(
    new StreamingHostDiscovery.Snapshot("Unknown","Current",1,true,""));
Check(unknown.Decision=="Unsupported"&&!unknown.CanWriteProviderConfiguration,
    "unknown provider fails closed");
foreach(var name in new[]{"Apollo","Sunshine"})
{
    var p=StreamingEntryReadiness.Review(
        new StreamingHostDiscovery.Snapshot(name,"Duplicates",3,false,""));
    Check(p.Provider==name&&!p.CanWriteProviderConfiguration,
        "provider isolated; no auto-reconciliation");
}
Console.WriteLine("R182_NATIVE_POLICY_PASS checks="+checks+
    " synthetic_only=true provider_writes=false client_io=false auth_reverse_engineering=false");
