using System.IO;
using UnityEngine;
using UnityEngine.Video;

public partial class GameController
{
    SignExampleLibrary signExamples;
    VideoPlayer signExamplePlayer;
    GameObject signExampleObject;
    string signExampleLabel;
    readonly Vector2[] signExamplePoints = new Vector2[21];
    static readonly string[] signExampleKeys = { "b", "ng", "h", "r", "s" };
    static readonly string[] signExampleLabels = { "ㅂ", "ㅇ", "ㅎ", "ㄹ", "ㅅ" };

    void LoadSignExamples()
    {
        if (signExamples != null) return;
        signExamples = new SignExampleLibrary();
        for (int i = 0; i < signExampleKeys.Length; i++)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "SignExamples", signExampleKeys[i] + ".json");
            try
            {
                var example = JsonUtility.FromJson<SignExample>(File.ReadAllText(path));
                if (example != null) signExamples.Register(signExampleLabels[i], signExampleKeys[i] + ".webm", example);
            }
            catch (System.Exception e) { Debug.LogWarning("수어 예시를 불러오지 못했습니다: " + e.Message); }
        }
    }

    void SelectSignExample(string label)
    {
        LoadSignExamples();
        if (signExampleLabel == label) return;
        StopSignExamplePlayback();
        signExampleLabel = label;
        var example = signExamples.Get(label);
        if (example == null) return;
        if (signExampleObject == null)
        {
            signExampleObject = new GameObject("SignExampleVideo");
            signExampleObject.transform.SetParent(transform, false);
            signExamplePlayer = signExampleObject.AddComponent<VideoPlayer>();
            signExamplePlayer.playOnAwake = false;
            signExamplePlayer.renderMode = VideoRenderMode.APIOnly;
            signExamplePlayer.audioOutputMode = VideoAudioOutputMode.None;
            signExamplePlayer.isLooping = true;
        }
        signExamplePlayer.url = Path.Combine(Application.streamingAssetsPath, "SignExamples", example.video);
        signExamplePlayer.Play();
    }

    void StopSignExamplePlayback()
    {
        if (signExamplePlayer != null) signExamplePlayer.Stop();
        signExampleLabel = null;
    }

    void ReleaseSignExamples()
    {
        StopSignExamplePlayback();
        if (signExampleObject != null) Destroy(signExampleObject);
        signExampleObject = null; signExamplePlayer = null; signExamples = null;
    }

    void DrawSignExamples()
    {
        string label = signSession.CurrentLabel;
        SelectSignExample(label);
        var example = signExamples.Get(label);
        NovelUI.Label(new Rect(120, 105, 1040, 34), "연습 · " + label, NovelUI.Round, 23, NovelUI.Berry, TextAnchor.MiddleCenter);
        Rect video = new Rect(120, 165, 330, 220), sample = new Rect(475, 165, 330, 220), mine = new Rect(830, 165, 330, 220);
        if (example != null)
        {
            NovelUI.Label(new Rect(120, 138, 330, 25), "예시 영상", NovelUI.Soft, 17, NovelUI.Plum, TextAnchor.MiddleCenter);
            NovelUI.Label(new Rect(475, 138, 330, 25), "영상 골격", NovelUI.Soft, 17, NovelUI.Plum, TextAnchor.MiddleCenter);
        }
        else NovelUI.Label(new Rect(120, 138, 685, 25), "수형 설명", NovelUI.Soft, 17, NovelUI.Plum, TextAnchor.MiddleCenter);
        NovelUI.Label(new Rect(830, 138, 330, 25), "내 손 골격", NovelUI.Soft, 17, NovelUI.Plum, TextAnchor.MiddleCenter);
        NovelUI.Fill(video, NovelUI.Cream, 4); NovelUI.Fill(sample, NovelUI.Cream, 4); NovelUI.Fill(mine, NovelUI.Cream, 4);
        if (example != null)
        {
            if (signExamplePlayer != null && signExamplePlayer.texture != null) GUI.DrawTexture(video, signExamplePlayer.texture, ScaleMode.ScaleToFit);
            else NovelUI.Label(video, "영상 준비 중", NovelUI.Soft, 17, NovelUI.Plum, TextAnchor.MiddleCenter);
            var frame = signExamplePlayer != null ? example.FrameAt(signExamplePlayer.time) : null;
            bool representative = frame == null || frame.landmarks == null || frame.landmarks.Length != 63;
            if (representative) frame = example.Representative();   // no hand on screen yet: show the held hand shape
            if (representative && frame != null) NovelUI.Label(new Rect(sample.x, sample.yMax - 24, sample.width, 22), "대표 손 모양", NovelUI.Soft, 14, NovelUI.Plum, TextAnchor.MiddleCenter);
            if (frame != null && frame.landmarks != null && frame.landmarks.Length == 63)
            {
                for (int i = 0; i < 21; i++) signExamplePoints[i] = new Vector2(frame.landmarks[i * 3] * example.width, frame.landmarks[i * 3 + 1] * example.height);
                DrawSignSkeleton(sample, signExamplePoints);
            }
            else NovelUI.Label(sample, "준비 중", NovelUI.Soft, 17, NovelUI.Plum, TextAnchor.MiddleCenter);
        }
        else
        {
            NovelUI.Label(new Rect(135, 170, 655, 160), "“" + (SignExampleLibrary.Description(label) ?? "수형 설명 준비 중") + "”", NovelUI.Soft, 23, NovelUI.Plum, TextAnchor.MiddleCenter);
            NovelUI.Label(new Rect(135, 335, 655, 35), "예시 영상 준비 중", NovelUI.Soft, 16, NovelUI.Plum, TextAnchor.MiddleCenter);
        }
        if (handProbe != null && handProbe.IsHandDetected)
        {
            for (int i = 0; i < 21; i++) signExamplePoints[i] = new Vector2(handProbe.Landmarks[i].x * handProbe.FrameWidth, handProbe.Landmarks[i].y * handProbe.FrameHeight);
            DrawSignSkeleton(mine, signExamplePoints);
        }
        else NovelUI.Label(mine, "손을 보여 주세요", NovelUI.Soft, 17, NovelUI.Plum, TextAnchor.MiddleCenter);
        NovelUI.Label(new Rect(120, 388, 690, 23), "영상·수형 설명: 국립국어원 한국수어사전 (CC BY-NC-ND 2.0 KR)", NovelUI.Soft, 14, NovelUI.Plum, TextAnchor.MiddleLeft);
        if (example != null) NovelUI.Label(new Rect(120, 412, 1040, 38), "“" + (SignExampleLibrary.Description(label) ?? "") + "”", NovelUI.Soft, 18, NovelUI.Plum, TextAnchor.MiddleCenter);
        NovelUI.Label(new Rect(120, 450, 1040, 24), SignExampleLibrary.FingerGuide, NovelUI.Soft, 14, NovelUI.Plum, TextAnchor.MiddleCenter);
        NovelUI.Label(new Rect(120, 478, 220, 30), signCountdown ?? "연습", NovelUI.Soft, 16, NovelUI.Plum, TextAnchor.MiddleLeft);
        long tenths = (signSession.RemainingMs(SignSessionTime(SignTimeMs)) + 50) / 100;
        if (tenths != signCountdownTenths) { signCountdownTenths = tenths; signCountdown = $"남은 시간 {tenths / 10f:F1}초"; }
        NovelUI.Label(new Rect(350, 478, 220, 30), $"유지 {signVoteResult.HoldProgress * 100:F0}%", NovelUI.Soft, 16, NovelUI.Plum, TextAnchor.MiddleLeft);
        NovelUI.Fill(new Rect(500, 488, 170 * signVoteResult.HoldProgress, 10), NovelUI.Pink, 3);
        if (signFeedback != null && SignTimeMs < signFeedbackUntil) NovelUI.Label(new Rect(680, 478, 250, 30), signFeedback, NovelUI.Soft, 14, NovelUI.Plum, TextAnchor.MiddleLeft);
        if (NovelUI.Button(new Rect(950, 475, 190, 40), "다음 글자", false, 18)) { signSession.SkipPracticeLetter(); ResetSignVote(); }
    }

    void DrawSignSkeleton(Rect rect, Vector2[] points)
    {
        float minX = points[0].x, maxX = minX, minY = points[0].y, maxY = minY;
        for (int i = 1; i < 21; i++) { minX = Mathf.Min(minX, points[i].x); maxX = Mathf.Max(maxX, points[i].x); minY = Mathf.Min(minY, points[i].y); maxY = Mathf.Max(maxY, points[i].y); }
        float scale = Mathf.Min((rect.width - 30) / Mathf.Max(1, maxX - minX), (rect.height - 30) / Mathf.Max(1, maxY - minY));
        float x = rect.center.x - (minX + maxX) * scale / 2, y = rect.center.y - (minY + maxY) * scale / 2;
        for (int i = 0; i < 21; i++) points[i] = new Vector2(x + points[i].x * scale, y + points[i].y * scale);
        for (int i = 0; i < handEdges.Length; i += 2)
        {
            Vector2 a = points[handEdges[i]], delta = points[handEdges[i + 1]] - a;
            Matrix4x4 matrix = GUI.matrix; Color color = GUI.color;
            NovelUI.RotateAround(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, a);
            GUI.color = NovelUI.Berry; GUI.DrawTexture(new Rect(a.x, a.y - 2, delta.magnitude, 4), Texture2D.whiteTexture); GUI.color = color; GUI.matrix = matrix;
        }
        for (int i = 0; i < 21; i++) NovelUI.Fill(new Rect(points[i].x - 4, points[i].y - 4, 8, 8), NovelUI.Pink, 4);
    }
}
