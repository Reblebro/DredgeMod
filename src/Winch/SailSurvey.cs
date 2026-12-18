using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Winch.Core;

namespace DrownedLedger;

public sealed class SailSurvey : MonoBehaviour
{
    private Func<DlcGate> gate;
    private SailContinuity trace;
    private int scene;
    private float nextSample, nextNote;
    internal void Bind(Func<DlcGate> verify) => gate = verify;
    internal void Stop() => trace = null;
    private void OnApplicationFocus(bool focus) { if (!focus && trace != null) Abort("focus lost"); }
    private void Abort(string reason)
    {
        Stop();
        WinchCore.Log.Info("[Drowned Ledger] Sail trace refused: " + reason);
    }
    private static bool Pose(out SeaPoint result, out float height)
    {
        result = default;
        height = 0;
        var game = GameManager.Instance;
        if (game == null || game.Player == null) return false;
        var p = game.Player.transform.position;
        result = new SeaPoint(p.x, p.z);
        height = p.y;
        return result.Valid && !float.IsNaN(height) && !float.IsInfinity(height);
    }

    private void Update()
    {
        if (gate == null) return;
        var now = Time.unscaledTime;
        if (trace != null && Time.timeScale <= 0) { Abort("game paused"); return; }
        if (Input.GetKeyDown(KeyCode.F7))
        {
            var access = gate();
            if (!access.Open) { Abort(access.Reason); return; }
            if (Time.timeScale <= 0 || !Pose(out var p, out var height)) { Abort("boat unavailable"); return; }
            var world = SceneManager.GetActiveScene().handle;
            if (trace == null)
            {
                scene = world;
                trace = new SailContinuity(p, now, height);
                nextSample = now + (float)SailContinuity.Interval;
                nextNote = now + 5;
                WinchCore.Log.Info(FormattableString.Invariant($"[Drowned Ledger] Sail trace start x={p.X:F2} z={p.Z:F2}; F7 ends."));
                return;
            }
            if (!trace.Sample(p, now, world == scene, height)) { Abort(trace.Failure); return; }
            WinchCore.Log.Info(FormattableString.Invariant(
                $"[Drowned Ledger] Sail trace sampled={trace.HasUsableTrace} n={trace.Samples} distance={trace.Distance:F2} maxStep={trace.LargestStep:F2} x={p.X:F2} z={p.Z:F2}; not a terrain or docking pass."));
            Stop();
            return;
        }

        if (trace == null || now < nextSample) return;
        nextSample = now + (float)SailContinuity.Interval;
        if (!Pose(out var pos, out var y)) { Abort("boat unavailable"); return; }
        if (!trace.Sample(pos, now, SceneManager.GetActiveScene().handle == scene, y)) { Abort(trace.Failure); return; }
        if (now < nextNote) return;
        var entitlement = gate();
        if (!entitlement.Open) { Abort(entitlement.Reason); return; }
        nextNote = now + 5;
        WinchCore.Log.Info(FormattableString.Invariant($"[Drowned Ledger] Sail trace point {trace.Samples}: x={pos.X:F2} z={pos.Z:F2}"));
    }
}
