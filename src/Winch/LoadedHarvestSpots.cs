using System.Collections.Generic;
using UnityEngine;

namespace DrownedLedger;

// Reference assemblies expose HarvestValidator internals that are private in
// the actual player assembly. Query Unity's supported scene-object API instead.
// Used only on an explicit keypress or opt-in circuit mount, never each frame.
internal static class LoadedHarvestSpots
{
    internal static List<HarvestPOI> Snapshot()
    {
        var result = new List<HarvestPOI>();
        foreach (var spot in Resources.FindObjectsOfTypeAll<HarvestPOI>())
            if (spot != null && spot.gameObject.activeInHierarchy &&
                spot.gameObject.scene.IsValid() && spot.gameObject.scene.isLoaded)
                result.Add(spot);
        return result;
    }
}
