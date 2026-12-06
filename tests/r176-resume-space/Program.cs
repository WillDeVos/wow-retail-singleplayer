// R176 synthetic arithmetic cases for safe partial-copy resume capacity.
using WoWRetailLauncher.Services;

var checks = 0;
void Check(bool condition, string description)
{
    if (!condition) throw new InvalidOperationException("R176_RESUME_SPACE_FAIL: " + description);
    checks++;
}
void Reject(Action action, string description)
{
    try { action(); }
    catch (ArgumentOutOfRangeException) { checks++; return; }
    throw new InvalidOperationException("R176_RESUME_SPACE_FAIL: " + description);
}

var untouched = ClientCopyResumePolicy.Evaluate(10_000, 0, 5_000, 15_000);
Check(untouched.RemainingBytes == 10_000 && untouched.RequiredFreeBytes == 15_000
      && untouched.CanResume, "empty partial copy requires all bytes plus reserve");
var exact = ClientCopyResumePolicy.Evaluate(10_000, 4_000, 5_000, 11_000);
Check(exact.RemainingBytes == 6_000 && exact.RequiredFreeBytes == 11_000
      && exact.CanResume, "exact remaining plus reserve accepted");
var oneShort = ClientCopyResumePolicy.Evaluate(10_000, 4_000, 5_000, 10_999);
Check(!oneShort.CanResume, "one byte below threshold refused");
var complete = ClientCopyResumePolicy.Evaluate(10_000, 10_000, 5_000, 5_000);
Check(complete.RemainingBytes == 0 && complete.RequiredFreeBytes == 5_000
      && complete.CanResume, "completed-data receipt still preserves reserve");
var zeroReserve = ClientCopyResumePolicy.Evaluate(1_000, 900, 0, 100);
Check(zeroReserve.CanResume && zeroReserve.RequiredFreeBytes == 100,
      "exact remaining bytes accepted when reserve is zero");
var overflow = false;
try { _ = ClientCopyResumePolicy.Evaluate(long.MaxValue, 0, 1, long.MaxValue); }
catch (OverflowException) { overflow = true; }
Check(overflow, "required-byte overflow fails closed");
Reject(() => ClientCopyResumePolicy.Evaluate(-1, 0, 0, 0), "negative total rejected");
Reject(() => ClientCopyResumePolicy.Evaluate(10, -1, 0, 20), "negative verified count rejected");
Reject(() => ClientCopyResumePolicy.Evaluate(10, 11, 0, 20), "verified bytes beyond source rejected");
Reject(() => ClientCopyResumePolicy.Evaluate(10, 0, -1, 20), "negative reserve rejected");
Reject(() => ClientCopyResumePolicy.Evaluate(10, 0, 0, -1), "negative available bytes rejected");

Console.WriteLine($"R176_RESUME_SPACE_PASS checks={checks} synthetic_only=true filesystem=false network=false");
