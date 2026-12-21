using System;
using System.Linq;
using DrownedLedger;

internal static class CatchWorkshopTrial
{
    private static void DemandChartTurnIn(CatchWorkshop chart, Action<bool, string> check)
        => check(chart.TurnIn(true) && chart.Credits == 372, "Fishing funds chart study");
    public static void Verify(Action<bool, string> check)
    {
        var scratch = new System.Collections.Generic.List<int>();
        System.Collections.Generic.IReadOnlyList<int> Query(int slot)
        {
            scratch.Clear();
            scratch.Add(slot);
            return scratch;
        }
        var (firstSlot, secondSlot) = EngineStorageSwap.CaptureFootprints(() => Query(2), () => Query(5));
        Query(7);
        check(firstSlot.Length == 1 && firstSlot[0] == 2 && secondSlot.Length == 1 && secondSlot[0] == 5,
            "Engine donor footprints survive the retail grid's reused query buffer and a subsequent fit check");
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
        var nativeDesk = new CatchWorkshop();
        for (int i=0; i<6; i++) nativeDesk.RecordFish(400);
        decimal wallet = 200;
        bool Purchase(int rank, decimal cost)
        {
            wallet -= cost;
            return true;
        }
        int Desk(string action, bool ready = true, Func<int,decimal,bool> buy = null) =>
            NativeChartActions.Apply(nativeDesk, ready, action, wallet, buy ?? Purchase);
        check(Desk("file", false) == 0 && nativeDesk.Pending == 372,
            "Live or off-berth interaction cannot file reports");
        check(Desk("file") == 1 && Desk("file") == 0 && nativeDesk.Credits == 372,
            "Native chart desk files each batch once");
        check(Desk("wake-eel") == 0 && wallet == 200 && nativeDesk.ChartRank == 0,
            "Cannot skip the starter chart");
        check(NativeChartActions.Apply(nativeDesk,true,"brassfin",59.99m,Purchase) == -2 && wallet == 200 &&
            nativeDesk.ChartRank == 0, "An unaffordable native upgrade cannot stage or charge");
        int asked = 0;
        check(Desk("brassfin", buy: (rank, _) => { asked=rank; return false; }) == -1 &&
            asked == 1 && nativeDesk.ChartRank == 0 && wallet == 200,
            "An unresolved native shoal keeps the player's money and previous chart");
        check(Desk("brassfin") == 2 && Desk("brassfin") == 0 && nativeDesk.ChartRank == 1 && wallet == 140,
            "Brassfin spends $60 exactly once");
        check(Desk("wake-eel", buy: (_, _) => false) == -1 && nativeDesk.ChartRank == 1 && wallet == 140,
            "A failed Wake Eel upgrade leaves the earned Brassfin rank and wallet");
        check(Desk("wake-eel") == 3 && Desk("wake-eel") == 0 && nativeDesk.ChartRank == 2 && wallet == 0 &&
            nativeDesk.Credits == 372, "Wake Eel spends $140 once and does not spend report credits");
        var loadedDesk = new CatchWorkshop();
        check(loadedDesk.TryRestore(nativeDesk.Export()) && loadedDesk.ChartRank == 2 && loadedDesk.Credits == 372,
            "Native chart rank survives the existing save format");
        var basinDesk=new CatchWorkshop();
        decimal basinWallet=5000;
        bool BasinPurchase(int rank,decimal fee)
        {
            if (rank!=basinDesk.ChartRank+1) return false;
            basinWallet-=fee;
            return true;
        }
        int BasinDesk(string action) => NativeChartActions.Apply(basinDesk,true,action,basinWallet,BasinPurchase,basin:true);
        check(BasinDesk("basin-2")==0 && BasinDesk("brassfin")==0 && basinWallet==5000,
            "A Basin chart cannot skip a stage or use the obsolete chart action");
        check(NativeChartActions.Apply(basinDesk,true,"basin-1",39.99m,BasinPurchase,basin:true)==-2 && basinWallet==5000,
            "Basin chart funds are checked before the native transaction");
        check(Enumerable.Range(0,4).Select(BasinChartTier.Get).All(tier=>!tier.Custom) &&
            BasinChartTier.Get(3).Day=="hammerhead-shark" && BasinChartTier.Get(4).Custom,
            "Vanilla species progress through Hammerhead before custom editions");
        for(int rank=1;rank<=BasinChartTier.MaxRank;rank++)
        {
            var tier=BasinChartTier.Get(rank);
            decimal balance=basinWallet;
            check(BasinDesk(tier.PurchaseAction)==9 && BasinDesk(tier.PurchaseAction)==0 &&
                basinDesk.ChartRank==rank && basinWallet==balance-tier.Price,
                "Every Basin chart applies in order and a repeated confirmation spends nothing");
        }
        check(loadedDesk.TryRestore(basinDesk.Export()) && loadedDesk.ChartRank==BasinChartTier.MaxRank,
            "The final Basin tier survives the existing save format");
        var deskGear = new CatchWorkshop();
        for (int i=0; i<3; i++) deskGear.RecordFish(400);
        NativeChartActions.Apply(deskGear, true, "file", 0m, null);
        check(NativeChartActions.Apply(deskGear, false, "log-box", 0m, null) == 0 &&
            NativeChartActions.Apply(deskGear, true, "merge-trays", 0m, null) == 0 && deskGear.Credits == 186,
            "Workshop actions require the verified berth and a matching spare");
        check(NativeChartActions.Apply(deskGear, true, "log-box", 0m, null) == 4 &&
            deskGear.Capacity == 9 && deskGear.Credits == 151, "Native berth expands report capacity");
        check(NativeChartActions.Apply(deskGear, true, "spare-tray", 0m, null) == 5 &&
            NativeChartActions.Apply(deskGear, true, "spare-tray", 0m, null) == 0 &&
            deskGear.OwnsSpare && deskGear.Credits == 111, "Native berth sells only one spare");
        var savedAtBerth = new CatchWorkshop();
        check(savedAtBerth.TryRestore(deskGear.Export()) &&
            NativeChartActions.Apply(savedAtBerth, true, "merge-trays", 0m, null) == 6 &&
            NativeChartActions.Apply(savedAtBerth, true, "merge-trays", 0m, null) == 0 &&
            savedAtBerth.BoxRank == 1 && savedAtBerth.TrayRank == 1 &&
            !savedAtBerth.OwnsSpare && savedAtBerth.Credits == 51,
            "Reloaded gear merges once and preserves the independent box upgrade");
        check(savedAtBerth.RecordFish(45) && savedAtBerth.Pending == 18,
            "Merged tray improves future reports without changing fish or wallet");
        MergePart Motor(string id,string model="twin",string fit="2x1",int rank=0,bool fitted=false) =>
            new MergePart(id,"engine",model,fit,rank,fitted,
                new[]{new PartTrait("speed",24,PartGrowth.HigherIsBetter)});
        var engine=Motor("A");
        check(EngineMergeQuote.Find(new[]{engine,engine})==null &&
            EngineMergeQuote.Find(new[]{engine, Motor("B", fitted:true)})==null,
            "Engine quotes reject aliases and fitted donors");
        check(EngineMergeQuote.Find(new[]{engine, Motor("B", fit:"1x2"), Motor("C",model:"single"), Motor("D",rank:1)})==null,
            "Engine quote does not mix different fit, model or rank");
        var donor=Motor("B");
        var quote=EngineMergeQuote.Find(new[]{engine, donor});
        check(quote!=null && quote.SpeedBefore==24 && quote.SpeedAfter>24 && quote.Price==60 &&
            ReferenceEquals(quote.Primary,engine) && ReferenceEquals(quote.Donor,donor) &&
            engine.Rank==0 && donor.Rank==0, "Storage pair yields a nonmutating factual quote");
        var quotesYard=new MergeWorkshop(quote.Price,new[]{engine,donor});
        check(quotesYard.TryMerge("A","B",out var engineResult,out _) &&
            engineResult.Traits[0].AtRank(engineResult.Rank)==quote.SpeedAfter &&
            engineResult.Fit==engine.Fit && quotesYard.SpareCount==1,
            "Bench quote matches merge maths and preserves footprint");
        var p=new object();var q=new object();var o=new object();var unrelated=new object();
        var storage=new System.Collections.Generic.HashSet<object>{p,q,unrelated};
        var paid=0;
        bool Original()=>storage.SetEquals(new[]{p,q,unrelated});
        bool Updated()=>storage.SetEquals(new[]{o,unrelated});
        EngineSwapResult Swap(bool ready, Action<object> remove, Action<object> place)=>
            EngineStorageSwap.Run(p,q,o,()=>ready,storage.Contains,remove,
                x=>storage.Add(x),x=>storage.Add(x),place,Original,Updated,()=>paid++);
        check(Swap(false,x=>storage.Remove(x),x=>storage.Add(x))==EngineSwapResult.Unchanged &&
            Original() && paid==0,"Stale or unaffordable engine quote causes no mutation");
        check(Swap(true,x=>{storage.Remove(x); if(x==q)throw new InvalidOperationException();},
            x=>storage.Add(x))==EngineSwapResult.Restored && Original() && paid==0,
            "Partial native removal restores the exact original parts and charges nothing");
        check(Swap(true,x=>storage.Remove(x),x=>{storage.Add(x);throw new InvalidOperationException();})==
            EngineSwapResult.Restored && Original() && paid==0,
            "Exception after output placement removes it and restores both originals");
        check(Swap(true,x=>storage.Remove(x),_=>{})==EngineSwapResult.Restored && Original() && paid==0,
            "Silent missing placement does not lose originals or credits");
        check(Swap(true,x=>storage.Remove(x),x=>storage.Add(x))==EngineSwapResult.Swapped &&
            Updated() && paid==1 && Swap(true,x=>storage.Remove(x),x=>storage.Add(x))==EngineSwapResult.Unchanged &&
            paid==1,"Successful replacement preserves unrelated inventory and replay cannot charge twice");
        storage.Clear();storage.UnionWith(new[]{p,q,unrelated});
        var failedRestore=EngineStorageSwap.Run(p,q,o,()=>true,storage.Contains,x=>storage.Remove(x),
            _=>throw new InvalidOperationException(),x=>storage.Add(x),
            _=>throw new InvalidOperationException(),Original,Updated,()=>paid++);
        check(failedRestore==EngineSwapResult.RestoreFailed && paid==1 && storage.Contains(q),
            "An unsuccessful rollback is never reported as restored or charged");
        check(HarborEngineFamily.Rank(HarborEngineFamily.Id(0)) == 0 &&
            HarborEngineFamily.Rank(HarborEngineFamily.Id(2)) == 2 &&
            HarborEngineFamily.Id(3) == null && HarborEngineFamily.Rank("engine2") == -1,
            "Only exact item IDs identify a ranked Lantern Piston");
        var rankOneA = new MergePart("A", "engine", HarborEngineFamily.Id(1), "1x1", 1, false, new[]{HarborEngineFamily.Speed});
        var rankOneB = new MergePart("B", "engine", HarborEngineFamily.Id(1), "1x1", 1, false, new[]{HarborEngineFamily.Speed});
        var rankTwoQuote=EngineMergeQuote.Find(new[]{rankOneA,rankOneB});
        check(rankTwoQuote!=null && rankTwoQuote.SpeedBefore==HarborEngineFamily.Speed.AtRank(1) &&
            rankTwoQuote.SpeedAfter==20.7m && rankTwoQuote.Price==240,
            "Second native engine rank uses original base and does not compound an earlier boost");
        var permit=new EngineOfferPermit<object>();
        var visit=new object(); var otherVisit=new object(); var order=new object();
        permit.Set(order,visit,10);
        check(ReferenceEquals(permit.Take(visit,11),order) && permit.Take(visit,11)==null,
            "Explicit engine confirmation can be taken exactly once");
        permit.Set(order,visit,10);
        check(permit.Take(otherVisit,11)==null && permit.Take(visit,11)==null,
            "Switching the workshop session cancels pending confirmation without replay");
        permit.Set(order,visit,10);
        check(permit.Take(visit,131)==null,"An expired engine confirmation cannot spend credits");
        permit.Set(order,visit,10);permit.Clear();
        check(permit.Take(visit,11)==null,"Closing or canceling the engine quote never triggers the swap");
        var harbor = new CatchWorkshop();
        for (int batch = 0; batch < 2; batch++)
        {
            check(harbor.RecordFish(45) && harbor.RecordFish(45) && harbor.TurnIn(true),
                "Two native starter catches fund the ledger; a renewed shoal supplies the next two");
        }
        check(harbor.Credits == 68 && !harbor.BuyChartUpgrade(false) &&
            harbor.BuyChartUpgrade(true) && harbor.Credits == 13 && harbor.ChartRank == 1,
            "Four Last Light Wicksprat reports pay for the Brassfin chart, only at the allowed berth");
        for (int i = 0; i < 8; i++)
        {
            check(harbor.RecordFish(58), "Native Brassfin report accepted");
            if ((i + 1) % 2 == 0) check(harbor.TurnIn(true), "Reports turn in exactly once per run");
        }
        check(harbor.Credits == 165 && harbor.BuyChartUpgrade(true) && harbor.ChartRank == 2 &&
            harbor.Credits == 5 && !harbor.BuyChartUpgrade(true),
            "Brassfin reports unlock the night chart with no repeat charge");
        var chart = new CatchWorkshop();
        check(chart.SoundingRange == 85 && chart.SoundingValueCeiling == 30 &&
              !chart.BuyChartUpgrade(true), "Unpaid chart stays in the shallows");
        for (int i=0; i<6; i++) chart.RecordFish(400);
        DemandChartTurnIn(chart, check);
        check(!chart.BuyChartUpgrade(false) && chart.BuyChartUpgrade(true) &&
              chart.SoundingRange == 150 && chart.SoundingValueCeiling == 100, "First dock upgrade reveals higher-value leads");
        check(chart.BuyChartUpgrade(true) && chart.SoundingRange == 250 &&
              chart.SoundingValueCeiling == decimal.MaxValue && !chart.BuyChartUpgrade(true), "Final chart extends radius without repeat charges");
        check(chart.BuySpare(true) && chart.StagePortBonus(0) && chart.RecordFish(40), "Persist both a port bonus and catch log");
        var snapshot = chart.Export();
        var reopened = new CatchWorkshop();
        check(reopened.TryRestore(snapshot) && reopened.Export() == snapshot && reopened.OwnsSpare,
            "Reopened workshop keeps tiers, earned credits, catch log and pending turn-in");
        check(!reopened.StagePortBonus(0) && reopened.StagePortBonus(1),
            "Port bonus cannot be paid again by reopening");
        var savedSpare = new CatchWorkshop();
        check(savedSpare.TryRestore(w.Export()) && savedSpare.TrayRank == 1 &&
              savedSpare.BoxRank == 1 && savedSpare.YieldMultiplier == w.YieldMultiplier,
            "Restoring keeps the sorting tray and expanded log box");
        var unchanged = reopened.Export();
        foreach (string invalid in new[] {null, "", "2|0|0|0|0|0|2|0|0",
            "1|-5|0|0|0|0|2|0|0", "1|0|0|0|0|0|6|0|0", "1|0|20|7|0|0|1|0|0",
            "1|0|0|2|0|0|1|0|0", "1|0|0|0|0|2147483647|0|0|0",
            "1|" + new string('9', 81) + "|0|0|0|0|0|0|0", "1|0|0|0|0|0|0|0|8"})
            check(!reopened.TryRestore(invalid) && reopened.Export() == unchanged,
                "Malformed record rejects atomically without wiping an existing ledger");
    }
}
