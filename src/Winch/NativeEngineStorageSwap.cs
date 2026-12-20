#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Winch.Util;

namespace DrownedLedger;

// Exposed only in an explicitly opted-in private trial, after preflight
// resolves the authored rank asset. No custom engine is invented at runtime.
internal static class NativeEngineStorageSwap
{
    internal static EngineSwapResult TryApply(GameManager game, CatchWorkshop ledger, EngineMergeQuote quote,
        SpatialItemInstance primary, SpatialItemInstance donor, EngineItemData ranked)
    {
        var storage=game?.SaveData?.Storage;
        if (storage==null || game.ItemManager==null || game.GridManager==null || ledger==null ||
            quote==null || ReferenceEquals(primary,null) || ReferenceEquals(donor,null) || ranked==null ||
            ranked.id==null || !ranked.id.StartsWith("omnivareth.drownedledger.engine.",StringComparison.Ordinal) ||
            !ReferenceEquals(ranked, ItemUtil.GetModdedItemData(ranked.id)) ||
            !ReferenceEquals(ranked,game.ItemManager.GetItemDataById<EngineItemData>(ranked.id)))
            return EngineSwapResult.Unchanged;
        var baseEngine=game.ItemManager.GetItemDataById<EngineItemData>(primary.id);
        int rank=HarborEngineFamily.Rank(primary.id);
        if (rank<0 || rank!=quote.Primary.Rank || ranked.id!=HarborEngineFamily.Id(rank+1) ||
            !ReferenceEquals(baseEngine,NativeHarborEngineFamily.Resolve(game,rank)) ||
            !ReferenceEquals(ranked,NativeHarborEngineFamily.Resolve(game,rank+1)) ||
            baseEngine==null || !SameFit(baseEngine,ranked) || primary.id!=donor.id ||
            primary.id!=quote.Primary.Model || !(baseEngine.speedBonus>0 && baseEngine.speedBonus<1000000) ||
            !Near((decimal)baseEngine.speedBonus,quote.SpeedBefore) ||
            !(ranked.speedBonus>0 && ranked.speedBonus<1000000) ||
            !Near((decimal)ranked.speedBonus,quote.SpeedAfter))
            return EngineSwapResult.Unchanged;
        // Only the closed player storage tray may change. Native storage
        // add/remove emits this callback even with item events disabled.
        if (game.GridManager.IsShowingGrid || storage.OnContentsUpdated!=null || storage.spatialItems==null ||
            storage.spatialItems.Count>256 || !BerthSaveWitness.MatchesActiveGame() ||
            !IslandBerthCheck.AtLastLight(game) || ledger.Credits<quote.Price)
            return EngineSwapResult.Unchanged;
        var before=storage.spatialItems.ToArray();
        if (before.Any(i=>ReferenceEquals(i,null)) ||
            new HashSet<SpatialItemInstance>(before,IdentityComparer.Instance).Count!=before.Length)
            return EngineSwapResult.Unchanged;
        var underlays=storage.spatialUnderlayItems?.ToArray();
        if (underlays==null) return EngineSwapResult.Unchanged;
        var a=primary.GetPosition(); var b=donor.GetPosition();
        if (a==b || quote.Primary.Id!=StorageKey(a) || quote.Donor.Id!=StorageKey(b) ||
            !Healthy(primary) || !Healthy(donor)) return EngineSwapResult.Unchanged;
        // The retail grid reuses one scratch list for queries, including TestPos.
        // Keep independent snapshots of the live cells before either donor moves.
        var (ca,cb)=EngineStorageSwap.CaptureFootprints(
            ()=>storage.GetCellsAffectedByObjectAtPosition(baseEngine.dimensions,a),
            ()=>storage.GetCellsAffectedByObjectAtPosition(baseEngine.dimensions,b));
        if (!Owns(ca,primary,baseEngine.dimensions.Count) || !Owns(cb,donor,baseEngine.dimensions.Count) ||
            ca.Any(x=>cb.Any(y=>ReferenceEquals(x,y)))) return EngineSwapResult.Unchanged;
        var output=game.ItemManager.CreateItem<SpatialItemInstance>(ranked);
        if (ReferenceEquals(output,null) || output.id!=ranked.id) return EngineSwapResult.Unchanged;
        bool Present(SpatialItemInstance item)=>storage.spatialItems.Any(x=>ReferenceEquals(x,item));
        bool BaseUnchanged() => ReferenceEquals(storage,game.SaveData?.Storage) &&
            storage.spatialUnderlayItems.SequenceEqual(underlays,IdentityComparer.Instance);
        bool MatchesOriginal() => BaseUnchanged() && SameMembers(storage.spatialItems,before) &&
            Owns(ca,primary,ca.Length) && Owns(cb,donor,cb.Length) &&
            primary.GetPosition()==a && donor.GetPosition()==b;
        bool MatchesSwap() => BaseUnchanged() && storage.spatialItems.Count==before.Length-1 &&
            before.Where(i=>!ReferenceEquals(i,primary)&&!ReferenceEquals(i,donor)).All(Present) &&
            !Present(primary) && !Present(donor) && Present(output) && output.GetPosition()==a &&
            Owns(ca,output,ca.Length) && cb.All(x=>ReferenceEquals(x.spatialItemInstance,null));
        void Place(SpatialItemInstance item,Vector3Int pos) => storage.AddObjectToGridData(item,pos,false,null);
        var result=EngineStorageSwap.Run(primary,donor,output,
            ()=>ledger.Credits>=quote.Price && !game.GridManager.IsShowingGrid && storage.OnContentsUpdated==null &&
                IslandBerthCheck.AtLastLight(game) && BerthSaveWitness.MatchesActiveGame(),
            Present,item=>storage.RemoveObjectFromGridData(item,false),
            item=>Place(item,a),item=>Place(item,b),
            item=>{
                if (!storage.TestPos(ranked,a.x,a.y,a.z,out var candidate) || candidate!=a)
                    throw new InvalidOperationException("Ranked engine no longer fits the original slots.");
                Place(item,a);
            },MatchesOriginal,MatchesSwap,()=>ledger.DebitConfirmedEngineMerge(quote.Price));
        // Restore inventory traversal order after native re-add on a failed swap.
        if (result==EngineSwapResult.Restored)
        {
            storage.spatialItems.Clear();
            storage.spatialItems.AddRange(before);
        }
        return result;
    }
    private static string StorageKey(Vector3Int at) =>
        FormattableString.Invariant($"{at.x}:{at.y}:{at.z}");
    private static bool Healthy(SpatialItemInstance item) =>
        !item.GetIsOnDamagedCell() && item.GetMissingDurabilityAmount()<=0;
    private static bool SameFit(EngineItemData a,EngineItemData b) =>
        a.itemType==b.itemType && a.itemSubtype==b.itemSubtype && !a.isUnderlayItem && !b.isUnderlayItem &&
        a.moveMode==MoveMode.INSTALL && b.moveMode==MoveMode.INSTALL && a.damageMode==b.damageMode &&
        a.dimensions!=null && b.dimensions!=null && a.dimensions.Count>0 &&
        a.dimensions.OrderBy(p=>p.x).ThenBy(p=>p.y).SequenceEqual(b.dimensions.OrderBy(p=>p.x).ThenBy(p=>p.y));
    private static bool Near(decimal a,decimal b) => Math.Abs(a-b)<.001m;
    private static bool Owns(GridCellData[] cells,SpatialItemInstance item,int count) =>
        cells!=null && cells.Length==count && cells.All(c=>c!=null && ReferenceEquals(c.spatialItemInstance,item));
    private static bool SameMembers(List<SpatialItemInstance> list,SpatialItemInstance[] before) =>
        list.Count==before.Length && new HashSet<SpatialItemInstance>(list,IdentityComparer.Instance).SetEquals(before);
    private sealed class IdentityComparer : IEqualityComparer<SpatialItemInstance>
    {
        internal static readonly IdentityComparer Instance=new IdentityComparer();
        public bool Equals(SpatialItemInstance a,SpatialItemInstance b) => ReferenceEquals(a,b);
        public int GetHashCode(SpatialItemInstance a)=>System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(a);
    }
}
#endif
