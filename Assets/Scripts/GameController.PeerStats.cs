using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

// 다른 체험자 기록은 설정된 시연 서버의 /api/public-stats에서 읽는다.
// 자동 전송을 켜고 맛보기 관심도에 답하면 해당 학과의 체험 횟수를 보여 준다.
// 응답이 서버의 공개 기준만큼 모이면 평균과 4~5점 비율도 표시한다.
// 학생이 자기 점수를 먼저 답한 뒤에만 보여 줘서 다른 사람의 평균이 답을 끌고 가지 않게 한다.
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
        string server = AnalyticsServerBase;   // 기록을 보내는 서버에서 공개 합계도 읽는다.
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

    /// <summary>자동 전송을 켜고 지원하는 서버 주소를 설정하면 공개 통계 페이지(/stats)를 열 수 있다.</summary>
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
