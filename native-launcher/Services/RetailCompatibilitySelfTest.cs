using WoWRetailLauncher.Models;

namespace WoWRetailLauncher.Services;

/// <summary>Pure synthetic compatibility checks used by frozen native Windows QA.</summary>
public static class RetailCompatibilitySelfTest
{
    public static int Run()
    {
        var checkedCases=0;
        static ClientCopyReceipt Copy(string version,bool sha=true) => new()
        {
            Version=version,FullSha256Verified=sha
        };
        void Require(bool good,string message)
        {
            checkedCases++;
            if(!good) throw new InvalidOperationException("Original 71240 gate: "+message);
        }
        var noCopy=RetailCompatibilityGate.Assess(null,false,false,false);
        Require(noCopy.Next==RetailCompatibilityGate.NextAction.SetupServer,
            "server must be accessible without a client copy");
        Require(noCopy.ServerPreparationAllowed && !noCopy.GameplayVerified,
            "server preparation cannot imply game readiness");
        Require(noCopy.Copy==RetailCompatibilityGate.CopyStatus.Missing,
            "no client copy must remain missing");
        var savedConnection=RetailCompatibilityGate.Assess(null,true,false,false);
        Require(savedConnection.Next==RetailCompatibilityGate.NextAction.VerifyServerConnection,
            "a saved host requires fresh pinned SSH verification");
        var readyWithoutCopy=RetailCompatibilityGate.Assess(null,true,true,true);
        Require(readyWithoutCopy.Next==RetailCompatibilityGate.NextAction.SelectClient,
            "prepared server must let the owner select a client later");
        var oldBuild=RetailCompatibilityGate.Assess(Copy("12.1.5.70961"),true,true,true);
        Require(oldBuild.Copy==RetailCompatibilityGate.CopyStatus.DifferentVerifiedBuild &&
            !oldBuild.TargetCopyVerified && !oldBuild.GameplayVerified,
            "older server baseline must never be treated as compatible original target");
        Require(oldBuild.Next==RetailCompatibilityGate.NextAction.SelectClient,
            "different build must point to proper original copy");
        var exactButUnverified=RetailCompatibilityGate.Assess(Copy("12.1.7.71240",false),true,true,true);
        Require(exactButUnverified.Copy==RetailCompatibilityGate.CopyStatus.Unverified &&
            !exactButUnverified.TargetCopyVerified,
            "an unverified copy receipt is not a trusted client");
        var correct=RetailCompatibilityGate.Assess(Copy("12.1.7.71240"),true,true,true);
        Require(correct.TargetCopyVerified && !correct.GameplayVerified &&
            correct.Next==RetailCompatibilityGate.NextAction.ReviewBlockers,
            "verified original target still lacks real server auth/opcodes/runtime");
        Require(correct.CompatibilitySummary.Contains("NOT VERIFIED",StringComparison.Ordinal) &&
            correct.CompatibilitySummary.Contains("12.1.5.70961",StringComparison.Ordinal),
            "missing compatibility evidence and pinned baseline must be explicit");
        Require(!RetailCompatibilityGate.Assess(Copy("12.1.7.71263"),true,true,true).TargetCopyVerified,
            "future retail build must not be accepted");
        Require(!RetailCompatibilityGate.Assess(Copy("12.1.7.71240 "),true,true,true).TargetCopyVerified,
            "malformed target version cannot be normalized into acceptance");
        Require(RetailCompatibilityGate.Assess(Copy(""),true,true,true).Next==
            RetailCompatibilityGate.NextAction.SelectClient,
            "empty version must remain non-target");
        Require(RetailCompatibilityGate.Assess(Copy("12.1.7.71240"),false,false,false).Next==
            RetailCompatibilityGate.NextAction.SetupServer,
            "even with the correct copy, server setup remains available");
        Require(RetailCompatibilityGate.Assess(Copy("12.1.7.71240"),true,false,true).Next==
            RetailCompatibilityGate.NextAction.VerifyServerConnection,
            "last session's SSH trust is not current session authentication");
        Require(RetailCompatibilityGate.Assess(Copy("12.1.7.71240"),true,true,false).Next==
            RetailCompatibilityGate.NextAction.SetupServer,
            "incomplete server preparation is not hidden by correct client build");
        Require(correct.ClientSummary!=oldBuild.ClientSummary,
            "changing the selected build must replace stale UI status");
        Require(correct.NextTitle!=noCopy.NextTitle,
            "changing preparation state must produce a new next action");
        return checkedCases;
    }
}