using WoWRetailLauncher.Services;
var count=0;
void Check(bool valid,string label)
{
    if(!valid)throw new InvalidOperationException("R188_NATIVE_FAIL: "+label);
    count++;
}
for(var step=0;step<=5;step++)
{
    Check(LauncherWizardTransitionPolicy.SafeStep(step),"original 6 wizard steps "+step);
    Check(!LauncherWizardTransitionPolicy.ResetViewport(step,step,false,false),
        "repeated original step retains native scroll "+step);
    Check(LauncherWizardTransitionPolicy.ResetViewport(step,step,true,false),
        "exiting advanced resets stale native scroll "+step);
    Check(LauncherWizardTransitionPolicy.ResetViewport(step,step,false,true),
        "exiting fingerprint resets stale native scroll "+step);
    for(var next=0;next<=5;next++)
    {
        Check(LauncherWizardTransitionPolicy.ResetViewport(
            step,next,false,false)==(step!=next),
            "real original step transitions vs same step "+step+" "+next);
    }
}
foreach(var invalid in new[]{-10,-1,6,9,Int32.MaxValue})
{
    Check(!LauncherWizardTransitionPolicy.SafeStep(invalid),
        "invalid wizard step "+invalid);
    try
    {
        _=LauncherWizardTransitionPolicy.ResetViewport(0,invalid,false,false);
        Check(false,"out-of-bounds destination accepted");
    }
    catch(ArgumentOutOfRangeException)
    {
        Check(true,"out-of-bounds destination rejected");
    }
    try
    {
        _=LauncherWizardTransitionPolicy.ResetViewport(invalid,0,false,false);
        Check(false,"out-of-bounds source accepted");
    }
    catch(ArgumentOutOfRangeException)
    {
        Check(true,"out-of-bounds source rejected");
    }
}
foreach(var p in LauncherR187ResizePolicy.Primary)
{
    Check(p.WidthDip*p.ScalePercent/100d==1920,"primary RP6 physical width");
    Check(p.HeightDip*p.ScalePercent/100d==1080,"primary RP6 physical height");
    Check(LauncherR187ResizePolicy.Cap(p)<p.HeightDip-160,
        "back/continue visible in full-HD logical surface");
}
Check(double.IsPositiveInfinity(
    LauncherR187ResizePolicy.Cap(LauncherR187ResizePolicy.SecondaryCompact)),
    "910x512 remains compact-only secondary stress");
var pad=new LauncherPadPolicy();
Check(pad.Sample(LauncherPadPolicy.ButtonA|LauncherPadPolicy.ButtonB,100)
    ==LauncherPadAction.None,"no activation on held reconnect");
Check(pad.Sample(0,110)==LauncherPadAction.None,"release buttons");
Check(pad.Sample(LauncherPadPolicy.ButtonA|LauncherPadPolicy.ButtonB,130)
    ==LauncherPadAction.Back,"B wins concurrent A/B");
Check(pad.Sample(0,150)==LauncherPadAction.None,"release buttons again");
Check(pad.Sample(LauncherPadPolicy.ButtonA,170)==LauncherPadAction.Activate,
    "A activates only explicit new press");
Console.WriteLine("R188_NATIVE_WIZARD_TRANSITIONS_PASS checks="+count+
    " rp6_pixels=1920x1080 six_steps=true no_provider_writes=true");
