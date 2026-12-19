using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using DrownedLedger;

internal static class Program
{
    private static readonly DlcGate FixtureGate = DlcGate.Check(_ => EntitlementStatus.Owned);
    private static int checks;
    private static void Demand(bool ok, string text)
    {
        if (!ok) throw new Exception(text);
        checks++;
    }
    private static void Reject<T>(Action work) where T : Exception
    {
        try { work(); } catch (T) { checks++; return; }
        throw new Exception("Expected " + typeof(T).Name);
    }
    private static LastLight BuyAndReachBellmouth()
    {
        var trip = LastLight.Start(FixtureGate);
        Reject<InvalidOperationException>(() => trip.BuyWinch());
        trip.Sail(Water.FishingGround);
        Reject<InvalidOperationException>(() => trip.Fish(Catch.WakeEel));
        trip.Fish(Catch.Wicksprat);
        trip.Fish(Catch.Wicksprat);
        trip.Fish(Catch.Brassfin);
        Demand(trip.OccupiedSlots == 4, "Hold should reflect actual catch sizes");
        trip.Sail(Water.Harbor);
        Demand(trip.SellCatch() == 148 && trip.SellCatch() == 0, "Sell once: 148");
        trip.BuyWinch();
        Demand(trip.Credits == 8 && trip.Winch, "Pay 260 from 268");
        Reject<InvalidOperationException>(() => trip.BuyWinch());
        trip.Sail(Water.BellmouthEdge);
        return trip;
    }
    // Trial-only persistence. Never point this at a Unity profile or save.
    private static LastLight VerifyHarborSnapshot(LastLight trip)
    {
        var folder = Directory.CreateTempSubdirectory("drowned-ledger-trial-");
        try
        {
            var savePath = Path.Combine(folder.FullName, "last-light.trial.json");
            var staging = savePath + ".next";
            var snapshot = trip.Export();
            using (var stream = File.Open(staging, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, snapshot);
                stream.Flush(flushToDisk: true);
            }
            File.Move(staging, savePath, overwrite: true);
            using var read = File.OpenRead(savePath);
            return LastLight.Restore(FixtureGate, JsonSerializer.Deserialize<Snapshot>(read));
        }
        finally { folder.Delete(recursive: true); }
    }

    private static void VerifyPontoonSearch()
    {
        var pier = new PontoonBerthSearch.Point(100,200);
        var boat = new PontoonBerthSearch.Point(106,200);
        var sites = PontoonBerthSearch.Near(pier,boat).ToArray();
        Demand(sites.Length==12,"bounded search");
        Demand(sites.All(s=>s.Dock.X>boat.X && s.Fish.Distance(s.Berth)>9.99),"keep new berths seaward; fish lane separate");
        Demand(PontoonBerthSearch.Near(pier,pier).Count()==0,"ambiguous departure refused");
        Demand(PontoonBerthSearch.Near(pier,new PontoonBerthSearch.Point(double.NaN,0)).Count()==0,"invalid anchor refused");
        var first=sites[0];
        Demand(PontoonBerthSearch.Inspect(first,(p,r)=>p.Distance(first.Fish)<.01 ?
            PontoonBerthSearch.Reading.Obstruction : PontoonBerthSearch.Reading.Clear)==PontoonBerthSearch.Reading.Obstruction,"refuse blocked fish lane");
        Demand(PontoonBerthSearch.Inspect(first,(p,r)=>p.Distance(first.Entrance)<.01 ?
            PontoonBerthSearch.Reading.NoDepth : PontoonBerthSearch.Reading.Clear)==PontoonBerthSearch.Reading.NoDepth,"refuse unsafe approach");
        Demand(PontoonBerthSearch.Inspect(first,(p,r)=>r>2 ?
            PontoonBerthSearch.Reading.ExistingSite : PontoonBerthSearch.Reading.Clear)==PontoonBerthSearch.Reading.ExistingSite,"refuse occupied footprint");
        Demand(PontoonBerthSearch.Inspect(first,(p,r)=>PontoonBerthSearch.Reading.Clear)==PontoonBerthSearch.Reading.Clear,"accept fully measured candidate");
    }

    private static int Verify()
    {
        VerifyPontoonSearch();
        var routePier = new PontoonBerthSearch.Point(0,0);
        var routeAnchor = new PontoonBerthSearch.Point(0,5);
        var routeSite = System.Linq.Enumerable.First(PontoonBerthSearch.Near(routePier, routeAnchor));
        var waterStart = routeAnchor.Offset(routeSite.Outward,7);
        var sideAxis = new PontoonBerthSearch.Point(-routeSite.Outward.Z,routeSite.Outward.X);
        var harborWall = waterStart.Offset(sideAxis,8);
        var westReef = waterStart.Offset(sideAxis,-8);
        Demand(PontoonBerthSearch.TryOpenPassage(routeSite,routeAnchor,(p,r) => PontoonBerthSearch.Reading.Clear,out int firstSide) && firstSide==1,
            "Continuous sampled corridor can connect the stock pontoon to the island entrance");
        Demand(PontoonBerthSearch.TryOpenPassage(routeSite,routeAnchor,(p,r) =>
            p.Distance(harborWall)<r ? PontoonBerthSearch.Reading.Obstruction : PontoonBerthSearch.Reading.Clear,
            out int otherSide) && otherSide==-1,
            "One obstructed side uses the other measured route");
        Demand(!PontoonBerthSearch.TryOpenPassage(routeSite,routeAnchor,(p,r) =>
            p.Distance(harborWall)<r || p.Distance(westReef)<r ?
            PontoonBerthSearch.Reading.Obstruction : PontoonBerthSearch.Reading.Clear,
            out int noSide) && noSide==0,
            "A clear entrance alone cannot certify the island when both passages are blocked");
        CheckBerthSaveIdentity();
        Demand(HeadlandCollisionRule.CanAttach(7,8,true,false,16,5),"clear isolated headland accepts contact rehearsal");
        Demand(!HeadlandCollisionRule.CanAttach(7,8,false,false,50,10),"no stock solid witness");
        Demand(!HeadlandCollisionRule.CanAttach(7,8,true,true,50,10),"native matrix refuses");
        Demand(!HeadlandCollisionRule.CanAttach(7,8,true,false,15.99,10),"do not spawn against boat");
        Demand(!HeadlandCollisionRule.CanAttach(7,8,true,false,50,4.99),"protect the dock slot");
        Demand(!HeadlandCollisionRule.CanAttach(-1,8,true,false,50,10),"unknown layer is not a fallback");
        Demand(!HeadlandCollisionRule.CanAttach(7,8,true,false,double.PositiveInfinity,10),"reject invalid hull bounds");
        Demand(!HeadlandCollisionRule.CanAttach(7,7,true,false,50,10),"borrow only a distinct terrain layer");
        foreach (Dlc d in Enum.GetValues(typeof(Dlc)))
        foreach (var state in new[] { EntitlementStatus.NotOwned, EntitlementStatus.Unknown })
        {
            var gate = DlcGate.Check(slot => slot == d ? state : EntitlementStatus.Owned);
            Demand(!gate.Open && gate.Reason.Contains(d.ToString()), "Must name missing DLC");
            Reject<InvalidOperationException>(() => LastLight.Start(gate));
            Reject<InvalidOperationException>(() => LastLight.Restore(gate, new Snapshot()));
        }
        Reject<InvalidOperationException>(() => LastLight.Start(DlcGate.Check(_ => throw new IOException("Offline store"))));
        var t = BuyAndReachBellmouth();
        Reject<InvalidOperationException>(() => t.Export());
        t.HookRay();
        Reject<InvalidOperationException>(() => t.Sail(Water.Harbor));
        t.CutLine();
        Demand(!t.Towing && t.Place == Water.BellmouthEdge, "Free to cut the tow and stay at sea");
        t.HookRay();
        Demand(t.TowHome(Route.OpenWater, Helm.GunIt) == StepResult.LineParted, "Bad throttle on exposed route loses the tow");
        Reject<InvalidOperationException>(() => t.SellRay());
        t.Sail(Water.BellmouthEdge); t.HookRay();
        Demand(t.TowHome(Route.LeeOfTheReef, Helm.Ease) == StepResult.ArrivedWithTow, "Sheltered slow tow");
        var read = VerifyHarborSnapshot(t);
        Demand(read.Winch && read.Credits == 8 && read.DeliveredTow && !read.Towing, "Save before payout preserves the moored catch");
        var ray = read.SellRay();
        Demand((ray == 1800 || ray == 2600) && read.Credits == 8+ray, "Correct payout");
        Reject<InvalidOperationException>(() => read.SellRay());
        var bad = read.Export(); bad.Cargo = new[] { 7,7,7 };
        Reject<FormatException>(() => LastLight.Restore(FixtureGate, bad));
        bad = read.Export(); bad.Credits = "999";
        Reject<FormatException>(() => LastLight.Restore(FixtureGate, bad));
        bad = read.Export(); bad.Version++;
        Reject<FormatException>(() => LastLight.Restore(FixtureGate, bad));
        bad = read.Export();
        bad.LifetimeSales = "99999999999999999999999999999999999999";
        bad.Credits = (System.Numerics.BigInteger.Parse(bad.LifetimeSales)-140).ToString();
        Demand(LastLight.Restore(FixtureGate,bad).Credits.ToString()==bad.Credits, "Ledger round trips above 64-bit capacity");
        var charter = new HarborCharter();
        Demand(!charter.Catch("old") && charter.Landed == 0, "No credit before accepting");
        charter.Start();
        Demand(!charter.Catch("") && charter.Catch("cod"), "Only known nonblank IDs");
        Demand(!charter.Catch("cod") && charter.Landed == 1, "Duplicate does not count");
        Demand(charter.Catch("eel") && charter.Goal == 3, "First goal stays at three");
        Demand(charter.Catch("crab") && charter.Goal == 5, "Third catch unlocks bonus");
        Demand(charter.Catch("shark") && charter.Catch("snapper") && charter.Complete, "Five distinct catches finish");
        Demand(!charter.Catch("extra") && charter.Landed == 5, "Completion cannot overflow");
        charter.Start();
        Demand(charter.Landed == 0 && !charter.Complete && charter.Catch("cod"), "Replay clears fish IDs");
        TowTrial.Verify(Demand);
        ContractTrial.Verify(Demand);
        QuayTrial.Verify(Demand);
        MarketTrial.Verify(Demand);
        PartMergeTrial.Verify(Demand);
        CatchWorkshopTrial.Verify(Demand);
        var islandRun = new IslandRun();
        Demand(!islandRun.Visit(2, 0) && !islandRun.Visit(0, 6) && !islandRun.Visit(0,double.NaN), "No out-of-order, distant or invalid buoy");
        Demand(islandRun.Visit(0, 5) && islandRun.LogbookScore == 20 && !islandRun.Visit(0, 4), "First landfall counts once");
        Demand(islandRun.Visit(1, 2) && islandRun.Visit(2, 0) && islandRun.Complete &&
               islandRun.LogbookScore == 155 && !islandRun.Visit(2, 1), "Three physical landfalls complete the course");
        Demand(!FishGroundRank.Accepts(0, 20, 30) && !FishGroundRank.Accepts(1, 30, 30),
               "No unbought upgrade and no sidegrade");
        Demand(FishGroundRank.Accepts(1, 30, 48) && !FishGroundRank.Accepts(1, 30, 68),
               "First fishing rank supports bounded better catch");
        Demand(FishGroundRank.Accepts(2, 30, 68) && !FishGroundRank.Accepts(2, 30, 91),
               "Second rank opens more expensive fish without extreme jumps");
        var restoreWindow = new RankedShoalRestoreWindow();
        Demand(Enumerable.Range(0, 16).All(_ => !restoreWindow.ShouldAttempt(false, 1, 0)),
               "Waiting at a stock berth does not try or exhaust Last Light's restore");
        Demand(Enumerable.Range(0, 8).All(_ => restoreWindow.ShouldAttempt(true, 1, 0)),
               "The saved chart receives all eight retries on arrival");
        Demand(!restoreWindow.ShouldAttempt(true, 1, 0), "Unavailable assets cannot cause unbounded retries");
        Demand(!restoreWindow.ShouldAttempt(false, 1, 0) && restoreWindow.ShouldAttempt(true, 1, 0),
               "A return visit opens a new window after a temporary outage");
        Demand(!restoreWindow.ShouldAttempt(true, 1, 1) && restoreWindow.ShouldAttempt(true, 2, 1),
               "Applied charts stay untouched; a new saved tier may attach");
        Demand(!restoreWindow.ShouldAttempt(true, 0, 0) && !restoreWindow.ShouldAttempt(true, 3, 0),
               "Starter and invalid tiers must not change the pool");
        var portContracts = new IslandFishingContracts();
        Demand(portContracts.Record(0, 5, "fish", 18) == 0, "No port payout before buoy arrival");
        portContracts.Arrive(0);
        Demand(portContracts.Record(0, 18, "fish", 18) == 30 && portContracts.Complete(0), "Last Light pays for an ordinary nearby catch");
        portContracts.Arrive(0);
        Demand(portContracts.Record(0, 3, "fish2", 18) == 0, "No repeat bonus after reopening the route");
        portContracts.Arrive(2);
        Demand(portContracts.Record(2, 2, "trout", 30) == 0 && portContracts.Count(2) == 0, "Bellmouth needs higher-value fish");
        Demand(portContracts.Record(2, 19, "trout", 35) == 0 && portContracts.Count(2) == 0, "Offsite catch does not count");
        Demand(portContracts.Record(2, 2, "eel", 45) == 0 && portContracts.Record(2, 3, "eel", 45) == 0, "Distinct species required");
        Demand(portContracts.Record(2, 2, "ray", 60) == 125, "Bellmouth pays once for two qualified species");
        var portWorkshop = new CatchWorkshop();
        Demand(portWorkshop.StagePortBonus(2) && !portWorkshop.StagePortBonus(2) &&
               !portWorkshop.TurnIn(false) && portWorkshop.TurnIn(true) && portWorkshop.Credits == 125,
               "Port payout routes to the dockside workshop exactly once");
        Console.WriteLine($"PASS {checks} Last Light checks (offline fixtures, not a DREDGE launch).");
        return 0;
    }
    private static int Demo()
    {
        var t = BuyAndReachBellmouth();
        Console.WriteLine("LAST LIGHT • OFFLINE REHEARSAL — fixture DLC entitlements, no game files");
        Console.WriteLine($"Sold the first catch for $148; bought a $260 winch; balance ${t.Credits}.");
        t.HookRay();
        var result = t.TowHome(Route.LeeOfTheReef, Helm.Ease);
        Console.WriteLine($"{result}: the Cathedral Ray made it home after the sheltered crossing.");
        var reload = LastLight.Restore(FixtureGate, JsonSerializer.Deserialize<Snapshot>(JsonSerializer.Serialize(t.Export())));
        Console.WriteLine($"Reopened harbor snapshot; sold ray for ${reload.SellRay()}; balance ${reload.Credits}.");
        return 0;
    }
    private static void CheckBerthSaveIdentity()
    {
        string tmp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "last-light-"+Guid.NewGuid().ToString("N"));
        try
        {
            var game = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(tmp, "game")).FullName;
            var saves = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(tmp, "copy")).FullName;
            var live = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(tmp, "live")).FullName;
            string id = new string('a', 32);
            string PathFor(string root, int slot) => System.IO.Path.Combine(root, "dredge-save" + slot + ".bin");
            string Marker(string root) => System.IO.Path.Combine(root, BerthSaveIdentity.Marker);
            System.IO.File.WriteAllText(Marker(game), id);
            System.IO.File.WriteAllText(Marker(saves), id);
            Demand(BerthSaveIdentity.Matches(game, 3, i => PathFor(saves, i)), "paired markers match the native paths, including empty slots");
            Demand(!BerthSaveIdentity.Matches(game, 3, i => PathFor(live, i)), "staging a copy does not witness live routing");
            Demand(!BerthSaveIdentity.Matches(game, 3, i => PathFor(i == 0 ? live : saves, i)), "every slot must route to the same copy");
            Demand(!BerthSaveIdentity.Matches(game, 0, i => PathFor(saves, i)), "unknown native slot count cannot establish routing");
            Demand(!BerthSaveIdentity.Matches(game, 3, i => "relative.bin"), "relative path cannot establish routing");
            Demand(!BerthSaveIdentity.Matches(game, 3, i => PathFor(game, i)), "game marker is not a separate save copy");
            System.IO.File.WriteAllText(Marker(saves), new string('b', 32));
            Demand(!BerthSaveIdentity.Matches(game, 3, i => PathFor(saves, i)), "other rehearsal markers cannot pair");
        }
        finally { System.IO.Directory.Delete(tmp, recursive:true); }
    }

    private static int Main(string[] args)
    {
        return args.SequenceEqual(new[] { "--demo" }) ? Demo() :
            args.SequenceEqual(new[] { "--tow" }) ? TowTrial.Demo() :
            args.SequenceEqual(new[] { "--contracts" }) ? ContractTrial.Play() : args.SequenceEqual(new[] { "--quay" }) ? QuayTrial.Play() : args.SequenceEqual(new[] { "--market" }) ? MarketTrial.Play() : args.SequenceEqual(new[] { "--merge" }) ? PartMergeTrial.Play() : args.Length == 0 ? Verify() : 2;
    }
}
