namespace WoWRetailLauncher.Services;

/// <summary>Pure bounded, disabled-item-skipping selection. Never invokes a UI action.</summary>
public static class LauncherSelectionPolicy
{
    public static int Move(int current,IReadOnlyList<bool> enabled,int direction)
    {
        if(enabled.Count==0 || direction is not (-1 or 1))return -1;
        var index=Math.Clamp(current,-1,enabled.Count-1);
        for(var step=0;step<enabled.Count;step++)
        {
            index=direction>0
                ?(index+1)%enabled.Count
                :(index<=0?enabled.Count-1:index-1);
            if(enabled[index])return index;
        }
        return -1;
    }
}
