using System.Reflection;

namespace DrownedLedger;

// These known retail fields are private even though the mod SDK exposes them.
// Read only these boolean traits, and refuse uncertain values.
internal static class NativeFishTraits
{
    private const BindingFlags Fields = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static readonly FieldInfo DayField = typeof(FishItemData).GetField("day", Fields);
    private static readonly FieldInfo NightField = typeof(FishItemData).GetField("night", Fields);
    private static readonly FieldInfo BaitField = typeof(FishItemData).GetField("canAppearInBaitBalls", Fields);
    private static readonly FieldInfo AberrantField = typeof(FishItemData).GetField("isAberration", Fields);
    private static readonly FieldInfo HiddenField = typeof(FishItemData).GetField("locationHiddenUntilCaught", Fields);
    private static bool? Read(FieldInfo member, FishItemData data) => data == null ? null : member?.GetValue(data) as bool?;
    internal static bool Day(FishItemData data) => Read(DayField,data) == true;
    internal static bool Night(FishItemData data) => Read(NightField,data) == true;
    internal static bool HasDaySetting(FishItemData data,bool expected) => Read(DayField,data) == expected;
    internal static bool HasNightSetting(FishItemData data,bool expected) => Read(NightField,data) == expected;
    internal static bool BaitOrUnknown(FishItemData data) => Read(BaitField,data) != false;
    internal static bool AberrantOrUnknown(FishItemData data) => Read(AberrantField,data) != false;
    internal static bool HiddenOrUnknown(FishItemData data) => Read(HiddenField,data) != false;
}
