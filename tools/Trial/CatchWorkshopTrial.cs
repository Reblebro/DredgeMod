using System;
using DrownedLedger;

internal static class CatchWorkshopTrial
{
    private static void DemandChartTurnIn(CatchWorkshop chart, Action<bool, string> check)
        => check(chart.TurnIn(true) && chart.Credits == 372, "Fishing funds chart study");
    public static void Verify(Action<bool, string> check)
    {
        var w = new CatchWorkshop();
        check(!w.TurnIn(true) && !w.RecordFish(0), "No empty or invalid credits");
        for (int i=0; i<6; i++) check(w.RecordFish(24), "Regular catch counts while capacity remains");
        check(!w.RecordFish(24) && !w.TurnIn(false) && w.Pending == 90 && w.Credits == 0,
              "Full box does not block actual fishing; afloat claim refused");
        check(w.TurnIn(true) && !w.TurnIn(true) && w.Credits == 90 && w.Pending == 0, "Reports pay exactly once");
        check(!w.BuyBoxUpgrade(false) && !w.BuySpare(false) && !w.MergeTray(true), "Dock required, no free merge");
        check(w.BuyBoxUpgrade(true) && w.Capacity == 9 && w.Credits == 55, "Box upgrade adds three report slots");
        check(w.BuySpare(true) && !w.BuySpare(true) && w.Credits == 15, "Only one matching spare is reserved");
        check(!w.MergeTray(true) && w.OwnsSpare, "Unaffordable merge does not eat the spare");
        for (int i=0; i<3; i++) w.RecordFish(24);
        check(w.TurnIn(true) && w.MergeTray(true) && w.TrayRank == 1 &&
              w.Credits == 0 && !w.OwnsSpare, "Fish report finances first real tray merge");
        check(w.RecordFish(24) && w.Pending == 16, "Same fish earns more after the merge");
        check(w.RecordFish(decimal.MaxValue) && w.Pending < 100, "Unusually valuable fish cannot blow up report credits");
        check(new CatchWorkshop().Credits == 0, "New loaded session is isolated from earlier workshop");
        var chart = new CatchWorkshop();
        check(chart.SoundingRange == 85 && chart.SoundingValueCeiling == 30 &&
              !chart.BuyChartUpgrade(true), "Unpaid chart stays in the shallows");
        for (int i=0; i<6; i++) chart.RecordFish(400);
        DemandChartTurnIn(chart, check);
        check(!chart.BuyChartUpgrade(false) && chart.BuyChartUpgrade(true) &&
              chart.SoundingRange == 150 && chart.SoundingValueCeiling == 100, "First dock upgrade reveals higher-value leads");
        check(chart.BuyChartUpgrade(true) && chart.SoundingRange == 250 &&
              chart.SoundingValueCeiling == decimal.MaxValue && !chart.BuyChartUpgrade(true), "Final chart extends radius without repeat charges");
    }
}
