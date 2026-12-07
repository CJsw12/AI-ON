using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

// 다른 체험자 기록 (local demo): after a student gives their own 1~5 맛보기 관심도, the taste result shows how many times
// the department has been tasted and the other students' average and 4~5점 share, read from the local demo server's
// public totals (Tools/PlayAnalytics/local-admin.mjs → /api/public-stats). Totals only; the average stays hidden below the
// server's minimum. Shown only after the student's own answer, so peers do not steer it. Needs the demo upload switch.
public partial class GameController
{

    [Serializable] sealed class PeerDepartment { public int major, plays, tastes, answers, top = -1; public float average = -1; }
    [Serializable] sealed class PeerStatsData { public List<PeerDepartment> departments = new List<PeerDepartment>(); public int minimum, plays; }

    PeerStatsData peerStats;
    UnityWebRequest peerRequest;
    double peerNextFetchAt;
    bool peerFailed;

    /// <summary>Starts or finishes a fetch of the public totals; refreshed every 15 s while the result is on screen.</summary>
    void PollPeerStats()
    {
        double now = Time.realtimeSinceStartupAsDouble;
        if (peerRequest != null)
        {
            if (!peerRequest.isDone) return;
            if (peerRequest.result == UnityWebRequest.Result.Success && peerRequest.responseCode == 200)
            {
                // JsonUtility cannot read null: the server's hidden values (null) become -1 here.
                string json = peerRequest.downloadHandler.text.Replace("\"average\":null", "\"average\":-1").Replace("\"top\":null", "\"top\":-1");
                try { peerStats = JsonUtility.FromJson<PeerStatsData>(json); peerFailed = false; }
                catch (ArgumentException) { peerFailed = true; }
            }
            else peerFailed = true;
            peerRequest.Dispose();
            peerRequest = null;
            peerNextFetchAt = now + (peerFailed ? 30 : 15);
            return;
        }
        string server = AnalyticsServerBase;   // the same server the records go to (this PC or the same router)
        if (now < peerNextFetchAt || server == null) return;
        peerRequest = UnityWebRequest.Get(server + "/api/public-stats");
        peerRequest.timeout = 4;
        try { peerRequest.SendWebRequest(); }
        catch (InvalidOperationException)   // HTTP to a non-localhost address blocked by Player Settings
        {
            peerRequest.Dispose();
            peerRequest = null;
            peerFailed = true;
            peerNextFetchAt = now + 30;
        }
    }

    /// <summary>The public totals page (/stats) can be opened only while the demo upload sends to a local or same-router server.</summary>
    bool PeerStatsPageAvailable => analyticsUpload && AnalyticsServerBase != null;

    /// <summary>Opens "다른 체험자들은?" (/stats) in the browser: from the lobby, the 맛보기 result and the story ending.</summary>
    void OpenPeerStatsPage()
    {
        string server = AnalyticsServerBase;
        if (server == null) return;
        novelAudio.Play("Select");
        Application.OpenURL(server + "/stats");
        ShowToast("브라우저에서 다른 체험자 통계를 열었어요");
    }

    /// <summary>The peer line for one department, or null when there is nothing to show (demo off, no answer yet).</summary>
    string PeerStatsText(int major)
    {
        if (!analyticsUpload) return null;
        PollPeerStats();
        if (peerStats == null) return peerFailed ? "다른 체험자 기록을 불러오지 못했어요 (시연 서버가 꺼져 있어요)." : "다른 체험자 기록을 불러오는 중이에요.";
        PeerDepartment d = peerStats.departments.Find(item => item.major == major);
        if (d == null) return null;
        string plays = "다른 체험자 기록 · 이 학과 맛보기 " + d.tastes.ToString("N0") + "회";
        string feel = d.average >= 0
            ? "\n'더 알아보고 싶어요' 평균 " + d.average.ToString("0.0") + "점 / 5점 · " + "응답 " + d.answers.ToString("N0") + "건 중 " + d.top + "%가 4~5점"
            : "\n응답이 " + peerStats.minimum + "건 모이면 다른 체험자 평균을 보여 줘요 (지금 " + d.answers + "건).";
        return plays + feel;
    }
}
