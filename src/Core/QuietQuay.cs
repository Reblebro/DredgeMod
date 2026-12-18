using System;
using System.Collections.Generic;

namespace DrownedLedger;

public enum QuaySpot { LanternBench, NetmakersPier, SeaGlassSteps, Boathouse }
public enum SkyLight { Dawn, Day, Sunset, Night }

public readonly struct QuietView
{
    public string Name { get; }
    public string Detail { get; }
    public SkyLight Light { get; }
    public bool LowTide { get; }
    internal QuietView(string name, string detail, SkyLight light, bool lowTide)
    { Name = name; Detail = detail; Light = light; LowTide = lowTide; }
}

public sealed partial class LastLight
{
    private static readonly string[] SpotNames = { "Lantern Bench", "Netmaker's Pier", "Sea-Glass Steps", "The Boathouse" };
    private static readonly string[,] Sights = {
        { "A gull lifts off the unlit lantern.", "Paint dries on the dory below the breakwater.", "The lighthouse glass takes on the color of tea.", "Warm windows stripe the water." },
        { "The first net goes out to dry.", "The floats knock gently against the pilings.", "A netmaker pauses work to watch the clouds.", "A yellow work lamp sways over the bait table." },
        { "Water threads through mussel shells.", "Clear pools sit between the steps.", "The rocks still hold the last of the sunlight.", "Moonlight catches pale glass in the wrack." },
        { "A kettle ticks before it boils.", "The room smells of rope, pine and tea.", "Evening light draws long lines across the floor.", "The kettle goes quiet; rain taps the zinc roof." }
    };
    private int harborPhotos, seaGlass;
    private long pierDay = -1;
    private int pierCasts;
    public int HarborPhotoCount => CountBits(harborPhotos);
    public int SeaGlassCount => CountBits(seaGlass);
    private static int CountBits(int n) { int count = 0; while (n > 0) { count += n & 1; n >>= 1; } return count; }

    public QuietView ViewQuay(QuaySpot spot)
    {
        DockOnly();
        if (!Enum.IsDefined(typeof(QuaySpot), spot)) throw new ArgumentOutOfRangeException(nameof(spot));
        long hour = Minute % 1440;
        SkyLight sky = hour >= 300 && hour < 420 ? SkyLight.Dawn :
            hour >= 420 && hour < 1080 ? SkyLight.Day :
            hour >= 1080 && hour < 1200 ? SkyLight.Sunset : SkyLight.Night;
        return new QuietView(SpotNames[(int)spot], Sights[(int)spot, (int)sky], sky, Minute % 360 < 115);
    }

    // The view is free. Waiting is always explicit and happens at the harbor;
    // it does not empty the hold, settle contracts or take away a moored catch.
    public void SitAtLanternBench(int minutes)
    {
        DockOnly();
        if (minutes < 1 || minutes > 720) throw new ArgumentOutOfRangeException(nameof(minutes));
        Minute = Future(minutes);
    }

    public bool TakeQuayPhoto(QuaySpot spot)
    {
        var view = ViewQuay(spot);
        int bit = 1 << ((int)spot * 4 + (int)view.Light);
        if ((harborPhotos & bit) != 0) return false;
        harborPhotos |= bit;
        return true;
    }

    public string CombSeaGlass()
    {
        var view = ViewQuay(QuaySpot.SeaGlassSteps);
        if (!view.LowTide) return "The steps are underwater. Come back at low tide.";
        string[] finds = { "Bottle-green glass", "A cobalt button", "An amber fishing float", "Sea-worn milk glass" };
        int color = (int)((Minute / 360) % finds.Length);
        int bit = 1 << color;
        if ((seaGlass & bit) != 0) return "Only sand and empty shells this time.";
        seaGlass |= bit;
        return finds[color] + " goes into your keepsake tin.";
    }

    public bool FishNetmakersPier()
    {
        DockOnly();
        long day = Minute / 1440;
        int casts = day == pierDay ? pierCasts : 0;
        if (casts >= 2 || OccupiedSlots >= HoldCapacity) return false;
        long next = Future(20);
        cargo[(int)Catch.Wicksprat]++;
        pierDay = day;
        pierCasts = casts + 1;
        Minute = next;
        return true;
    }

    public string BoathouseTea() => ViewQuay(QuaySpot.Boathouse).Detail +
        " The keeper sets out a cup. No charge, no clock, no job attached.";

    private static bool ValidHarbor(Snapshot s)
    {
        if (s.Version <= 2)
            return s.HarborPhotos == 0 && s.SeaGlass == 0 && s.PierDay == -1 && s.PierCasts == 0;
        return s.HarborPhotos >= 0 && s.HarborPhotos <= 0xffff && s.SeaGlass >= 0 && s.SeaGlass <= 15 &&
            (s.PierDay == -1 ? s.PierCasts == 0 :
             s.PierDay >= 0 && s.PierDay <= s.Minute / 1440 && s.PierCasts >= 1 && s.PierCasts <= 2);
    }
}
