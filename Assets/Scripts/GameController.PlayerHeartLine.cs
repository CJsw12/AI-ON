using UnityEngine;

public partial class GameController
{
    readonly HeartLineTrigger playerHeartTrigger = new HeartLineTrigger();
    readonly HeartLineDialogue playerHeartDialogue = new HeartLineDialogue();
    bool playerHeartActive, playerHeartMatch, playerHeartCounting, playerHeartOpportunity;
    double playerHeartDeadline, playerHeartChanceUntil;
    string playerHeartText;
    float playerHeartAt, heartLinePulseAt = -100f;

    void StartPlayerHeartLine(bool match, float countdown)
    {
        playerHeartTrigger.Start();
        playerHeartDialogue.Reset();
        playerHeartActive = playerHeartCounting = true;
        playerHeartMatch = match;
        playerHeartOpportunity = false;
        playerHeartChanceUntil = 0;
        playerHeartText = null;
        playerHeartDeadline = Time.realtimeSinceStartupAsDouble + countdown;
    }
    void StopPlayerHeartLine() { playerHeartActive = false; playerHeartText = null; playerHeartTrigger.Stop(); }
    void TickPlayerHeartLine(bool opportunity)
    {
        playerHeartOpportunity = opportunity;
        if (playerHeartActive && playerHeartCounting && Time.realtimeSinceStartupAsDouble >= playerHeartDeadline)
            EndPlayerHeartCountdown();
    }
    void PlayerHeartChance() { playerHeartChanceUntil = Time.realtimeSinceStartupAsDouble + 1.0; }
    void EndPlayerHeartCountdown()
    {
        if (!playerHeartCounting) return;
        playerHeartCounting = false;
        HeartRateTracker tracker = heartHudReceiver != null ? heartHudReceiver.Tracker : null;
        playerHeartTrigger.EndCountdown(tracker != null && tracker.HasBaseline ? tracker.Baseline : double.NaN);
    }
    void OnPlayerHeartPacket(HeartRatePacket packet, double now)
    {
        RecordAnalyticsHeart(packet, now);
        if (!playerHeartActive) return;
        if (playerHeartCounting && now >= playerHeartDeadline) EndPlayerHeartCountdown();
        bool chance = playerHeartOpportunity || now <= playerHeartChanceUntil;
        HeartLineStage stage = playerHeartTrigger.Feed(now, packet.Bpm, packet.Ok, chance);
        if (stage == HeartLineStage.None) return;
        string line = playerHeartDialogue.Next(stage, playerHeartMatch, chance);
        if (line != null) SayPlayer(line);
    }
    void SayPlayer(string line)
    {
        playerHeartText = line;
        playerHeartAt = Time.unscaledTime;
        if (GameSettings.Effects) { heartLinePulseAt = playerHeartAt; novelAudio.Play("Toggle"); }
    }
    void DrawPlayerHeartLine(float now)
    {
        if (!playerHeartActive || playerHeartCounting || string.IsNullOrEmpty(playerHeartText)) return;
        float age = now - playerHeartAt;
        if (age < 0f || age >= 2.25f) return;
        float fade = Mathf.Min(Mathf.Clamp01(age / .15f), Mathf.Clamp01((2.25f - age) / .3f));
        // Bottom-left corner: away from the professor's bubble (top right), the eyes (top) and the end button (bottom right).
        Rect card = new Rect(40, 800, 400, 64);
        NovelUI.Card(card, NovelUI.Alpha(Color.white, .93f * fade), 22, NovelUI.Alpha(NovelUI.DeepPink, .6f * fade));
        NovelUI.Heart(new Rect(56, 820, 24, 24), NovelUI.Alpha(NovelUI.DeepPink, fade));
        NovelUI.Label(new Rect(86, 804, 35, 22), "나", NovelUI.Round, 15, NovelUI.Alpha(NovelUI.DeepPink, fade), TextAnchor.MiddleLeft);
        int count = Mathf.Min(playerHeartText.Length, Mathf.FloorToInt(age / .04f) + 1);
        NovelUI.Label(new Rect(86, 823, 345, 32), playerHeartText.Substring(0, count), NovelUI.Round, 20, NovelUI.Alpha(NovelUI.Berry, fade), TextAnchor.MiddleLeft);
    }
}
