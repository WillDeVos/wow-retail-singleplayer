using WoWRetailLauncher.Services;
int n=0;
void Check(bool ok,string name){if(!ok)throw new Exception("R198 player guidance: "+name);n++;}
void Target(string expected,string admin,bool admPwd,string player,bool playerPwd,bool busy=false)
{
 var result=LauncherR198PlayerNextFieldPolicy.Evaluate(admin,admPwd,player,playerPwd,busy);
 Check(result.TargetName==expected,expected);
 Check(result.Enabled==!busy,expected+" busy");
 Check(!result.Guidance.Contains("execute",StringComparison.OrdinalIgnoreCase),expected+" navigation only");
}
Target("SoapUsername","bad admin!",false,"",false);
Target("SoapUsername","",false,"",false);
Target("SoapPassword","restricted.qa",false,"",false);
Target("PlayerUsername","restricted.qa",true,"",false);
Target("PlayerUsername","restricted.qa",true,"invalid name!",false);
Target("PlayerPassword","restricted.qa",true,"hero.valid",false);
Target("ListPlayerAccountsButton","restricted.qa",true,"hero.valid",true);
Target("","restricted.qa",true,"hero.valid",true,true);
Check(LauncherR198PlayerNextFieldPolicy.Evaluate("restricted.qa",true,"hero.valid",true,false)
    .Guidance.Contains("Press separately"),"focus does not execute list");
Console.WriteLine("R198_COMPILED_ORIGINAL_PLAYER_NEXT_FIELD_POLICY_PASS assertions="+n);
