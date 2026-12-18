using System;
using UnityEngine;
using Winch.Core;

namespace DrownedLedger;

// Local lab only: never changes hull forces, game money, cargo, collision or saves.
public sealed class TowTelemetry : MonoBehaviour
{
    private Func<DlcGate> verifyDlc;
    private TowLine line;
    private LineRenderer rope;
    private Material material;
    private float nextCheck;
    private Vector3 stern;
    private string notice;
    private float noticeUntil;
    private bool running;
    private bool haveSample;
    private float prevTime;

    internal void Bind(Func<DlcGate> gate) => verifyDlc = gate;

    private bool BoatPose(out Vector3 anchor, out Vector3 forward)
    {
        anchor = default;
        forward = default;
        var game = GameManager.Instance;
        if (game == null || game.Player == null) return false;
        var pose = game.Player.transform;
        forward = pose.forward;
        forward.y = 0;
        if (!(forward.sqrMagnitude > .001f)) return false;
        forward.Normalize();
        anchor = pose.position - forward * 1.4f;
        return Point(anchor).Valid && !float.IsNaN(anchor.y) && !float.IsInfinity(anchor.y);
    }

    private static SeaPoint Point(Vector3 p) => new(p.x, p.z);

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.F9) || verifyDlc == null || Time.timeScale <= 0) return;
        if (running)
        {
            line?.Cut(); Finish("Tow cut. No cargo or save was changed."); return;
        }
        var gate = verifyDlc();
        if (!gate.Open) { Finish(gate.Reason); return; }
        if (!BoatPose(out stern, out var forward)) { Finish("Start on the water first."); return; }
        Stop();
        line = new TowLine(Point(stern), Point(forward));
        running = true;
        haveSample = false;
        nextCheck = Time.unscaledTime + 1;
        var shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            var ropeObject = new GameObject("Drowned Ledger | temporary line");
            ropeObject.transform.SetParent(transform, false);
            rope = ropeObject.AddComponent<LineRenderer>();
            material = new Material(shader);
            rope.sharedMaterial = material;
            rope.useWorldSpace = true;
            rope.positionCount = 2;
            rope.startWidth = .08f; rope.endWidth = .045f;
            DrawLine();
        }
        WinchCore.Log.Info("[Drowned Ledger] Tow Lab attached; visual and load telemetry only.");
    }

    private void FixedUpdate()
    {
        if (!running) return;
        if (Time.unscaledTime >= nextCheck)
        {
            nextCheck = Time.unscaledTime + 1;
            var gate = verifyDlc();
            if (!gate.Open) { Finish(gate.Reason); return; }
        }
        if (haveSample && Time.unscaledTime - prevTime > TowLine.MaxTick)
        {
            Finish("Tow disengaged after sampling stopped."); return;
        }
        haveSample = true;
        prevTime = Time.unscaledTime;
        if (!BoatPose(out stern, out _)) { Finish("Boat tracking lost."); return; }
        // This lab uses still water. It does not claim to sample DREDGE currents.
        line.Sample(Point(stern), default, Time.fixedDeltaTime);
        if (line.Status != LineStatus.Attached)
        {
            var peak = line.HighestLoad;
            Finish(FormattableString.Invariant($"Tow {line.Status}: peak load {peak:F1}. No cargo or save was changed."));
            return;
        }
        DrawLine();
    }

    private void DrawLine()
    {
        if (rope == null) return;
        var tail = new Vector3((float)line.Catch.X,stern.y + .13f,(float)line.Catch.Z);
        rope.SetPosition(0, stern + Vector3.up * .24f);
        rope.SetPosition(1, tail);
        var tint = line.Warning ? new Color(1f,.34f,.16f) : new Color(.82f,.68f,.31f);
        rope.startColor = tint;
        rope.endColor = tint;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused && running) Finish("Tow disengaged when the game lost focus.");
    }

    private void OnGUI()
    {
        if (running && line != null)
        {
            GUI.Box(new Rect(16, 16, 300, 60),
                FormattableString.Invariant($"Drowned Ledger • Tow Lab\nLoad {line.Load:F1}/{TowLine.RatedLoad:F0}  ·  Strain {line.Strain:P0}  ·  F9 cut"));
        }
        else if (!string.IsNullOrEmpty(notice) && Time.unscaledTime < noticeUntil)
        {
            GUI.Box(new Rect(16, 16, 340, 55), notice);
        }
    }

    private void Finish(string message)
    {
        Stop();
        notice = message;
        noticeUntil = Time.unscaledTime + 6;
        WinchCore.Log.Info("[Drowned Ledger] " + message);
    }

    internal void Stop()
    {
        running = false;
        line = null;
        notice = null;
        if (rope != null) { rope.enabled = false; Destroy(rope.gameObject); }
        if (material != null) Destroy(material);
        rope = null; material = null;
    }

    private void OnDestroy() => Stop();
}
