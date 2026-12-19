#if LAST_LIGHT_TERRAIN_DEV
using Winch.Util;

namespace DrownedLedger;

// Winch fills these before parsing mod asset JSON. Register unique keys
// instead of borrowing the stock merchant's inventory grids.
[EnumHolder]
public static class LastLightGridKeys
{
    public static readonly GridKey OMNIVARETH_DROWNEDLEDGER_LASTLIGHT_FISH_COUNTER;
    public static readonly GridKey OMNIVARETH_DROWNEDLEDGER_LASTLIGHT_YARD;
}
#endif
