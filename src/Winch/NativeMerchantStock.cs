#if LAST_LIGHT_TERRAIN_DEV
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace DrownedLedger;

// A narrow read adapter for private stock data on retail DREDGE. Asking
// the game for a new stock roll would not guarantee the same merchant stock.
internal static class NativeMerchantStock
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly FieldInfo Shop = typeof(ShopRestocker.ShopDataGridConfig).GetField("shopData", Instance);
    private static readonly PropertyInfo ShopProperty = typeof(ShopRestocker.ShopDataGridConfig).GetProperty("shopData", Instance);
    private static readonly FieldInfo Stock = typeof(ShopData).GetField("alwaysInStock", Instance);

    internal static IEnumerable<ShopData.ShopItemData> AlwaysStock(ShopRestocker.ShopDataGridConfig source)
    {
        if (source == null || Stock == null) return Enumerable.Empty<ShopData.ShopItemData>();
        var catalog = (Shop?.GetValue(source) ?? ShopProperty?.GetValue(source)) as ShopData;
        return catalog == null ? Enumerable.Empty<ShopData.ShopItemData>() :
            Stock.GetValue(catalog) as IEnumerable<ShopData.ShopItemData> ??
            Enumerable.Empty<ShopData.ShopItemData>();
    }
}
#endif
