using System;
using System.Collections.Generic;

namespace DrownedLedger;

public sealed class IslandFishingContracts
{
    private static readonly int[] Targets = { 1, 2, 2 };
    private static readonly int[] Rewards = { 30, 70, 125 };
    private static readonly decimal[] MinimumValue = { .01m, 15m, 35m };
    public const double Radius = 18;
    private readonly bool[] visited = new bool[3];
    private readonly HashSet<string>[] fish = {
        new HashSet<string>(StringComparer.Ordinal),
        new HashSet<string>(StringComparer.Ordinal),
        new HashSet<string>(StringComparer.Ordinal)
    };

    private static bool Valid(int port) => port >= 0 && port < Targets.Length;
    public static int Target(int port) => Targets[port];
    public static int Reward(int port) => Rewards[port];
    public static decimal MinValue(int port) => MinimumValue[port];
    public int Count(int port) => fish[port].Count;
    public bool Visited(int port) => Valid(port) && visited[port];
    public bool Complete(int port) => Visited(port) && Count(port) >= Target(port);
    public void Arrive(int port) { if (Valid(port)) visited[port] = true; }

    // Only the caller's nearest eligible landfall is offered the catch.
    // Never consumes a fish. Returns the pending bonus only on completion.
    public int Record(int port, double distance, string id, decimal value)
    {
        if (!Visited(port) || Complete(port) || distance < 0 || distance > Radius ||
            double.IsNaN(distance) || string.IsNullOrWhiteSpace(id) || value < MinimumValue[port])
            return 0;
        return fish[port].Add(id) && Complete(port) ? Rewards[port] : 0;
    }
}
