#if LAST_LIGHT_TERRAIN_DEV
using UnityEngine;
using Winch.Core;

namespace DrownedLedger;

// Diagnostic only: an attached collider is not a witnessed boat impact.
public sealed class LastLightContactWitness : MonoBehaviour
{
    private bool reported;
    private void OnCollisionEnter(Collision collision)
    {
        var other=collision?.collider;
        var player=GameManager.Instance?.Player;
        if (reported || other==null || player==null || other.isTrigger ||
            other.gameObject.layer!=LayerMask.NameToLayer("Player") ||
            !other.transform.IsChildOf(player.transform) || collision.contactCount==0) return;
        reported=true;
        WinchCore.Log.Info("[Drowned Ledger] Last Light headland: native hull contact witnessed.");
    }
}
#endif
