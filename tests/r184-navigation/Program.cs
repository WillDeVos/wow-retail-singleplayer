using WoWRetailLauncher.Services;
var count=0;
void Check(bool ok,string detail)
{
    if(!ok)throw new InvalidOperationException("R184_NATIVE_FAILED "+detail);
    count++;
}
double Offset(double current,double viewport,double max,double top,double height)
    =>LauncherScrollPolicy.RevealOffset(current,viewport,max,top,height);
Check(Offset(0,300,800,550,44)==306,"below fold scroll target and margin");
Check(Offset(300,300,800,-20,44)==268,"above fold scroll target and margin");
Check(Offset(10,300,800,120,44)==10,"already visible retains offset");
Check(Offset(0,300,800,4,44)==0,"above first control clamps at zero");
Check(Offset(780,300,800,550,44)==800,"deep target clamps maximum");
Check(Offset(400,300,800,280,44)==436,"near bottom margin scrolls");
Check(Offset(123,300,0,500,44)==0,"no available scroll returns home");
Check(Offset(990,300,800,160,40)==800,"invalid current clamped");
Check(LauncherScrollPolicy.FocusMarginDip==12,"consistent readable focus margin");
foreach(var invalid in new[]{double.NaN,double.PositiveInfinity,double.NegativeInfinity})
{
    Check(Offset(invalid,300,500,600,44)==0,"invalid offset fails closed");
    Check(Offset(0,invalid,500,600,44)==0,"invalid viewport fails closed");
    Check(Offset(0,300,invalid,600,44)==0,"invalid max scroll fails closed");
    Check(Offset(0,300,500,invalid,44)==0,"invalid target pos fails closed");
    Check(Offset(0,300,500,600,invalid)==0,"invalid target height fails closed");
}
Check(Offset(0,0,500,600,44)==0,"empty viewport no scroll");
Check(Offset(0,300,-1,600,44)==0,"negative scroll range no scroll");
Check(Offset(0,300,500,600,0)==0,"zero-height target no scroll");
var targets=new[]{
    new LauncherFocusTarget(0,0,true),new LauncherFocusTarget(0,120,true),
    new LauncherFocusTarget(0,300,false),new LauncherFocusTarget(0,600,true)};
Check(LauncherPadPolicy.ChooseNext(targets,0,LauncherPadAction.Down)==1,
    "D-pad down finds next enabled original control");
Check(LauncherPadPolicy.ChooseNext(targets,1,LauncherPadAction.Down)==3,
    "D-pad down skips unavailable control far below fold");
Check(LauncherPadPolicy.ChooseNext(targets,3,LauncherPadAction.Up)==1,
    "D-pad up returns to preceding available control");
Check(LauncherPadPolicy.ChooseNext(targets,3,LauncherPadAction.Down)==3,
    "D-pad edge never leaves safe selection");
Check(LauncherPadPolicy.ChooseNext(targets,-1,LauncherPadAction.Down)==0,
    "initial focus chooses available topmost");
int Move(int index,int direction,params bool[] choices)
    =>LauncherSelectionPolicy.Move(index,choices,direction);
Check(Move(12,1,Enumerable.Range(0,18).Select(i=>i!=13).ToArray())==14,
    "Asset list skips disabled 13 on controller Down");
Check(Move(14,-1,Enumerable.Range(0,18).Select(i=>i!=13).ToArray())==12,
    "Asset list skips disabled 13 on controller Up");
Check(Move(17,1,Enumerable.Range(0,18).Select(i=>i!=13).ToArray())==0,
    "Asset list wraps safely");
Check(Move(0,1,false,false,false)==-1,
    "All disabled returns no selection, no action");
Console.WriteLine("R184_NATIVE_NESTED_SCROLL_PASS checks="+count+
    " synthetic_only=true client_io=false provider_writes=false network=false");
