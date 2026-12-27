using System.Collections.Generic;

namespace BossGatedPortalsLite;

internal class Tier
{
    public int Index;
    public string Name;
    public string GlobalKey;
    public string BossItem;
    public string BossItemToken;
    public HashSet<string> Items = new HashSet<string>();
    public string Hint;
    public string UnlockMessage;
    public bool AllowEverything;
}