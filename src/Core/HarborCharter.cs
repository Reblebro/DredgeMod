using System;
using System.Collections.Generic;

namespace DrownedLedger;

public sealed class HarborCharter
{
    public const int FirstGoal = 3, FinalGoal = 5;
    private readonly HashSet<string> landed = new HashSet<string>(StringComparer.Ordinal);
    public bool Started { get; private set; }
    public int Landed => landed.Count;
    public int Goal => Landed < FirstGoal ? FirstGoal : FinalGoal;
    public bool Complete => Landed == FinalGoal;

    public void Start() { landed.Clear(); Started = true; }
    public bool Catch(string id)
    {
        return Started && !Complete && !string.IsNullOrWhiteSpace(id) && landed.Add(id);
    }
}
