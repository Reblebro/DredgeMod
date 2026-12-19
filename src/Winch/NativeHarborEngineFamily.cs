#if LAST_LIGHT_TERRAIN_DEV
using System;
using UnityEngine;
using Winch.Util;

namespace DrownedLedger;

internal static class NativeHarborEngineFamily
{
    internal static EngineItemData Resolve(GameManager game,int rank)
    {
        string id=HarborEngineFamily.Id(rank);
        if (id==null || game?.ItemManager==null) return null;
        var data=game.ItemManager.GetItemDataById<EngineItemData>(id);
        return data!=null && ReferenceEquals(data,ItemUtil.GetModdedItemData(id)) &&
            data.itemType==ItemType.EQUIPMENT && data.itemSubtype==ItemSubtype.ENGINE &&
            data.moveMode==MoveMode.INSTALL && data.damageMode==DamageMode.OPERATION &&
            !data.isUnderlayItem && !data.ForbidStorageTray && data.sprite!=null &&
            data.dimensions!=null && data.dimensions.Count==1 && data.dimensions[0]==Vector2Int.zero &&
            data.speedBonus>0 && data.speedBonus<1000000 &&
            Math.Abs((decimal)data.speedBonus-HarborEngineFamily.Speed.AtRank(rank))<.001m &&
            data.value==38m && data.hasSellOverride && data.sellOverrideValue==18m ? data : null;
    }
}
#endif
