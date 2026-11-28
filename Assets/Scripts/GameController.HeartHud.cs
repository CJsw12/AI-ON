using UnityEngine;

public partial class GameController
{
    HeartRateUdpReceiver heartHudReceiver;
    readonly HeartHudDisplay heartHudDisplay = new HeartHudDisplay();
    int heartHudBpm = -1;
    string heartHudText;

    void StartHeartHud()
    {
        heartHudReceiver = new HeartRateUdpReceiver();
        heartHudReceiver.HeartPacket = OnPlayerHeartPacket;
        if (!heartHudReceiver.Start())
        {
            Debug.LogWarning("심박 HUD 수신 시작 실패: " + heartHudReceiver.Error);
            DisposeHeartHud();
        }
    }

    void PollHeartHud()
    {
        if (heartHudReceiver == null) return;
        double now = Time.realtimeSinceStartupAsDouble;
        heartHudReceiver.Poll(now);
        heartHudDisplay.Update(heartHudReceiver.Tracker, now);
    }

    void DisposeHeartHud()
    {
        if (heartHudReceiver == null) return;
        heartHudReceiver.Dispose();
        heartHudReceiver = null;
    }

    void DrawHeartHud()
    {
        if (!NovelUI.Repaint || heartHudReceiver == null) return;
        HeartHudState state = heartHudDisplay.State;
        if (state == HeartHudState.Hidden) return;
        string label;
        if (state == HeartHudState.Valid)
        {
            int bpm = Mathf.RoundToInt((float)heartHudDisplay.Bpm);
            if (heartHudBpm != bpm) { heartHudBpm = bpm; heartHudText = bpm.ToString() + " bpm"; }
            label = heartHudText;
        }
        else label = state == HeartHudState.OffBody ? "착용 확인" : "신호 없음";
        int rgb = HeartHudModel.ColorRgb(state, heartHudDisplay.Level);
        Color color = new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
        Rect card = new Rect(1120, 866, 154, 31);
        NovelUI.Card(card, new Color(1f, .98f, .98f, .9f), 15, new Color(color.r, color.g, color.b, .5f), 1);
        float scale = state == HeartHudState.Valid ? (float)HeartHudModel.Pulse(heartHudDisplay.Phase, GameSettings.Effects) : 1f;
        float pulseAge = Time.unscaledTime - heartLinePulseAt;
        if (GameSettings.Effects && pulseAge >= 0f && pulseAge < .4f)
            scale = Mathf.Max(scale, 1f + .6f * Mathf.Sin(Mathf.PI * pulseAge / .4f));
        float size = 22 * scale;
        NovelUI.Heart(new Rect(1141 - size / 2, 881.5f - size / 2, size, size), color);
        NovelUI.Label(new Rect(1160, 866, 112, 31), label, NovelUI.Round, 18, color, TextAnchor.MiddleLeft);
    }
}
