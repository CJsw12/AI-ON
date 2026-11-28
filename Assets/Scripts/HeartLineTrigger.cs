using System;
using System.Collections.Generic;

public enum HeartLineStage { None, One, Two }

public sealed class HeartLineTrigger
{
    public const double OneDelta = 6, TwoDelta = 12, OpportunityReduction = 3, RiseDelta = 5;
    public const double RiseWindow = 5, Cooldown = 4;
    public const int ConsecutivePackets = 2, MaxLines = 3;
    readonly List<double> times = new List<double>(), values = new List<double>();
    double sum, baseline, lastLine;
    int samples, oneCount, twoCount, lines;
    bool countdown, enabled, oneShown, twoShown;

    public void Start() { sum = 0; samples = oneCount = twoCount = lines = 0; countdown = true; enabled = oneShown = twoShown = false; lastLine = double.NegativeInfinity; times.Clear(); values.Clear(); }
    public void EndCountdown(double fallback)
    {
        if (!countdown) return;
        countdown = false;
        baseline = samples > 0 ? sum / samples : fallback;
        enabled = !double.IsNaN(baseline) && !double.IsInfinity(baseline);
    }
    public void Stop() { countdown = enabled = false; }
    public HeartLineStage Feed(double now, double bpm, bool ok, bool opportunity)
    {
        if (!ok || double.IsNaN(now) || double.IsInfinity(now) || double.IsNaN(bpm) || double.IsInfinity(bpm)) return HeartLineStage.None;
        if (countdown) { sum += bpm; samples++; return HeartLineStage.None; }
        if (!enabled) return HeartLineStage.None;
        while (times.Count > 0 && (now - times[0] > RiseWindow || now < times[0])) { times.RemoveAt(0); values.RemoveAt(0); }
        bool rising = false;
        for (int i = 0; i < values.Count; i++) if (bpm - values[i] >= RiseDelta) { rising = true; break; }
        times.Add(now); values.Add(bpm);
        double reduction = opportunity ? OpportunityReduction : 0;
        oneCount = bpm >= baseline + OneDelta - reduction || rising ? oneCount + 1 : 0;
        twoCount = bpm >= baseline + TwoDelta - reduction ? twoCount + 1 : 0;
        if (lines >= MaxLines || now - lastLine < Cooldown) return HeartLineStage.None;
        HeartLineStage stage = !twoShown && twoCount >= ConsecutivePackets ? HeartLineStage.Two : !oneShown && oneCount >= ConsecutivePackets ? HeartLineStage.One : HeartLineStage.None;
        if (stage != HeartLineStage.None) { if (stage == HeartLineStage.One) oneShown = true; else twoShown = true; lines++; lastLine = now; }
        return stage;
    }
}

public sealed class HeartLineDialogue
{
    static readonly string[] commonOne = { "교수님…!", "왜 이렇게 두근거리지…", "심장 소리 들리면 어떡해…" };
    static readonly string[] commonTwo = { "교수님…!! 너무 가까워요…", "숨, 숨을 쉬자…" };
    static readonly string[] dodgeOne = { "시, 시선 피해야 하는데…", "눈 마주치면 끝이야…!" };
    static readonly string[] matchOne = { "눈을 피하면 안 돼…", "계속 보고 있으니까 이상해…" };
    static readonly string[] dodgeTwo = { "도망칠 수가 없어…!" };
    static readonly string[] matchTwo = { "교수님 눈… 너무 깊어요…" };
    static readonly string[] chance = { "방금… 닿을 뻔했어…!", "지금 웃으신 건가…?" };
    readonly HashSet<string> used = new HashSet<string>();
    readonly Random random = new Random();
    public void Reset() { used.Clear(); }
    public string Next(HeartLineStage stage, bool match, bool opportunity)
    {
        if (stage == HeartLineStage.None) return null;
        string result = null;
        if (stage == HeartLineStage.One && opportunity) result = Pick(chance, match ? 1 : 0);
        string[] common = stage == HeartLineStage.One ? commonOne : commonTwo;
        string[] game = stage == HeartLineStage.One ? (match ? matchOne : dodgeOne) : (match ? matchTwo : dodgeTwo);
        bool gameFirst = random.Next(2) == 0;
        if (result == null) result = gameFirst ? Pick(game, random.Next(game.Length)) : Pick(common, random.Next(common.Length));
        if (result == null) result = gameFirst ? Pick(common, 0) : Pick(game, 0);
        return result;
    }
    string Pick(string[] pool, int start)
    {
        for (int i = 0; i < pool.Length; i++) { string line = pool[(start + i) % pool.Length]; if (used.Add(line)) return line; }
        return null;
    }
}
