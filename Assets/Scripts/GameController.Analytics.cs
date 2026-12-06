using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public partial class GameController
{
    const string AnalyticsConsentKey = "AION.Analytics.Consent";
    const string AnalyticsQueueKey = "AION.Analytics.Pending";
    const int AnalyticsBatchSize = 24;

    [Serializable] sealed class PlayMetric
    {
        public string id, day, kind, mode, item, outcome;
        public int major, seconds, count, value;
    }

    [Serializable] sealed class PlayMetricBatch
    {
        public List<PlayMetric> events = new List<PlayMetric>();
    }

    sealed class AnalyticsAttempt
    {
        public int Major;
        public string Mode, Item;
        public float Seconds;
    }

    PlayMetricBatch analyticsPending;
    UnityWebRequest analyticsRequest;
    double analyticsSendAt, analyticsNextHeartAt;
    bool analyticsSettingsOpen, analyticsShareHeart;
    bool analyticsConsent => PlayerPrefs.GetInt(AnalyticsConsentKey, 0) == 1;
    bool analyticsHeartConsent => analyticsConsent && analyticsShareHeart;
    AnalyticsAttempt analyticsStory, analyticsTaste, analyticsMini, analyticsSign, analyticsGaze, analyticsStar;
    MiniGame analyticsObservedMini;
    int analyticsChapter, analyticsHeartCount, analyticsHeartSum;
    bool analyticsSawMajorInfo, analyticsSawFitReport, analyticsSawTasteMap, analyticsSawInterests, analyticsSawCompare;

    PlayMetricBatch PendingMetrics
    {
        get
        {
            if (analyticsPending != null) return analyticsPending;
            try { analyticsPending = JsonUtility.FromJson<PlayMetricBatch>(PlayerPrefs.GetString(AnalyticsQueueKey, "")); }
            catch (ArgumentException) { }
            if (analyticsPending?.events == null) analyticsPending = new PlayMetricBatch();
            return analyticsPending;
        }
    }

    void QueueMetric(string kind, int major, string mode, string item, string outcome, float seconds = 0, int count = 0, int value = 0)
    {
        if (!analyticsConsent) return;
        var events = PendingMetrics.events;
        // ponytail: bounded local queue, use disk-backed batches if offline venues routinely exceed 480 events.
        if (events.Count >= 480 && analyticsRequest != null) return;
        if (events.Count >= 480) events.RemoveAt(0);
        events.Add(new PlayMetric {
            id = Guid.NewGuid().ToString("N"), day = DateTime.UtcNow.AddHours(9).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            kind = kind, major = major, mode = mode, item = item ?? "", outcome = outcome,
            seconds = Mathf.Clamp(Mathf.RoundToInt(seconds), 0, 14400), count = count, value = value
        });
    }

    void SavePendingMetrics()
    {
        if (!analyticsConsent || analyticsPending == null) return;
        var offline = new PlayMetricBatch { events = analyticsPending.events.FindAll(metric => metric.kind != "heart") };
        if (offline.events.Count == 0) PlayerPrefs.DeleteKey(AnalyticsQueueKey);
        else PlayerPrefs.SetString(AnalyticsQueueKey, JsonUtility.ToJson(offline));
    }

    IEnumerator SendMetrics()
    {
        List<PlayMetric> pending = PendingMetrics.events;
        var batch = new PlayMetricBatch { events = pending.GetRange(0, Mathf.Min(AnalyticsBatchSize, pending.Count)) };
        string endpoint = AiProfessor.ProxyEndpoint.TrimEnd('/') + "/analytics/events";
        using (var request = new UnityWebRequest(endpoint, UnityWebRequest.kHttpVerbPOST))
        {
            analyticsRequest = request;
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(batch)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("X-AION-Client", "dugeun-campus");
            request.timeout = 8;
            yield return request.SendWebRequest();
            if (analyticsConsent && request.result == UnityWebRequest.Result.Success)
            {
                var sent = new HashSet<string>();
                foreach (var metric in batch.events) sent.Add(metric.id);
                pending.RemoveAll(metric => sent.Contains(metric.id));
            }
            analyticsSendAt = Time.realtimeSinceStartupAsDouble + (request.result == UnityWebRequest.Result.Success ? 12 : 60);
            analyticsRequest = null;
            SavePendingMetrics();
        }
    }

    AnalyticsAttempt StartMetric(string kind, int major, string mode, string item, string outcome = "start")
    {
        if (!analyticsConsent) return null;
        QueueMetric(kind, major, mode, item, outcome);
        return new AnalyticsAttempt { Major = major, Mode = mode, Item = item };
    }

    void FinishPlayMetric(ref AnalyticsAttempt attempt, string outcome)
    {
        if (attempt == null) return;
        QueueMetric("play", attempt.Major, attempt.Mode, attempt.Item, outcome, attempt.Seconds);
        attempt = null;
        FlushAnalyticsHeart();
    }

    void BeginAnalyticsStory(string outcome = "start")
    {
        FinishPlayMetric(ref analyticsStory, "abandon");
        analyticsChapter = 0;
        analyticsStory = StartMetric("play", faculty, "story", aiMode ? "AI" : "선택형", outcome);
    }

    void BeginAnalyticsTaste()
    {
        FinishPlayMetric(ref analyticsTaste, "abandon");
        analyticsTaste = StartMetric("play", tasteFaculty, "taste", "");
    }

    AnalyticsAttempt BeginAnalyticsGame(int major, string mode, string title)
    {
        if (mode == "practice") QueueMetric("play", major, mode, "", "start");
        return StartMetric("game", major, mode, title);
    }

    void FinishAnalyticsGame(ref AnalyticsAttempt attempt, string outcome)
    {
        if (attempt == null) return;
        QueueMetric("game", attempt.Major, attempt.Mode, attempt.Item, outcome, attempt.Seconds);
        if (attempt.Mode == "practice")
        {
            QueueMetric("play", attempt.Major, attempt.Mode, "", outcome == "abandon" ? "abandon" : "complete", attempt.Seconds);
            FlushAnalyticsHeart();
        }
        attempt = null;
    }

    static string AnalyticsGameOutcome(int score) => score >= 2 ? "success" : score == 1 ? "partial" : "failed";

    string AnalyticsMiniOutcome(MiniGame game)
    {
        if (!game.Done) return "abandon";
        if (game.Summary == "스킵 (정답 처리)") return "skip";
        if (game is StretchPractice stretch)
            return AnalyticsGameOutcome(stretch.PassedPoses >= 4 ? 2 : stretch.PassedPoses > 0 ? 1 : 0);
        return AnalyticsGameOutcome(game.Delta);
    }

    void ObserveAnalyticsMini()
    {
        if (!analyticsConsent) return;
        MiniGame current = miniGame ?? generalStretch;
        if (!ReferenceEquals(current, analyticsObservedMini))
        {
            if (analyticsObservedMini != null)
                FinishAnalyticsGame(ref analyticsMini, AnalyticsMiniOutcome(analyticsObservedMini));
            analyticsObservedMini = current;
            if (current != null)
            {
                bool taste = tasteOpen && practice != null;
                bool training = !taste && practice != null && !ReferenceEquals(current, generalStretch);
                int major = taste ? tasteFaculty : training ? (current is StretchPractice ? -1 : practiceFaculty) : faculty;
                analyticsMini = BeginAnalyticsGame(major, taste ? "taste" : training ? "practice" : "story", current.Title);
            }
        }
        if (current != null && current.Done && analyticsMini != null)
        {
            string outcome = AnalyticsMiniOutcome(current);
            if (outcome != "skip" && current is StretchPractice stretch)
                QueueMetric("score", analyticsMini.Major, analyticsMini.Mode, "스트레칭 성공 자세 수", "record", value: stretch.PassedPoses);
            FinishAnalyticsGame(ref analyticsMini, outcome);
        }
    }

    void ObserveAnalyticsFeature(bool open, ref bool observed, string item, int major, string mode)
    {
        if (open && !observed) QueueMetric("engagement", major, mode, item, "open");
        observed = open;
    }

    void TickAnalytics()
    {
        if (!analyticsConsent) return;
        ObserveAnalyticsMini();
        if (analyticsStory != null && scene >= 1 && scene <= 6 && analyticsChapter != scene)
        {
            analyticsChapter = scene;
            QueueMetric("chapter", analyticsStory.Major, "story", scene.ToString(), "reached");
        }

        if (menu == Menu.None)
        {
            float step = Mathf.Min(Time.unscaledDeltaTime, .25f);
            if (analyticsStory != null) analyticsStory.Seconds += step;
            if (analyticsTaste != null) analyticsTaste.Seconds += step;
            if (analyticsMini != null) analyticsMini.Seconds += step;
            if (analyticsSign != null) analyticsSign.Seconds += step;
            if (analyticsGaze != null) analyticsGaze.Seconds += step;
            if (analyticsStar != null) analyticsStar.Seconds += step;
        }

        ObserveAnalyticsFeature(majorInfoOpen, ref analyticsSawMajorInfo, "majorInfo", majorInfoFaculty, tasteOpen ? "taste" : "story");
        ObserveAnalyticsFeature(majorCompareOpen, ref analyticsSawCompare, "compare", majorInfoFaculty, tasteOpen ? "taste" : "story");
        ObserveAnalyticsFeature(fitReportOpen, ref analyticsSawFitReport, "fit", faculty, "story");
        ObserveAnalyticsFeature(tasteMapOpen, ref analyticsSawTasteMap, "map", -1, "taste");
        ObserveAnalyticsFeature(interestOpen, ref analyticsSawInterests, "interests", -1, "taste");
        if (analyticsRequest == null && Time.realtimeSinceStartupAsDouble >= analyticsSendAt && PendingMetrics.events.Count > 0)
            StartCoroutine(SendMetrics());
    }

    void StartAnalyticsSign()
    {
        FinishAnalyticsGame(ref analyticsSign, "abandon");
        analyticsSign = BeginAnalyticsGame(signEducationActive ? faculty : -1,
            signEducationActive ? "story" : "practice", "수어 지문자");
    }

    void FinishAnalyticsSign()
    {
        int right = 0, wrong = 0, near = 0, wrongAttempts = 0;
        foreach (var result in signSession.Answers)
        {
            wrongAttempts += result.WrongAttempts;
            if (result.NearMiss) near++;
            else if (result.Correct) right++;
            else wrong++;
        }
        if (right > 0) QueueMetric("round", analyticsSign.Major, analyticsSign.Mode, "수어 지문자", "right", count: right);
        if (wrong > 0) QueueMetric("round", analyticsSign.Major, analyticsSign.Mode, "수어 지문자", "wrong", count: wrong);
        if (near > 0) QueueMetric("round", analyticsSign.Major, analyticsSign.Mode, "수어 지문자", "near", count: near);
        QueueMetric("score", analyticsSign.Major, analyticsSign.Mode, "수어 판정 중 오답 시도 수", "record", value: Mathf.Min(1000, wrongAttempts));
        FinishAnalyticsGame(ref analyticsSign, wrong == 0 ? "success" : right + near > 0 ? "partial" : "failed");
    }

    void RecordAnalyticsHeart(HeartRatePacket packet, double now)
    {
        if (!analyticsHeartConsent || !packet.Ok || now < analyticsNextHeartAt || analyticsHeartCount >= 3600 ||
            double.IsNaN(packet.Bpm) || packet.Bpm < HeartRatePacket.MinBpm || packet.Bpm > HeartRatePacket.MaxBpm ||
            menu != Menu.None || (analyticsStory == null && analyticsTaste == null && analyticsMini == null &&
                analyticsSign == null && analyticsGaze == null && analyticsStar == null)) return;
        analyticsNextHeartAt = now + .75;
        analyticsHeartSum += Mathf.RoundToInt((float)packet.Bpm);
        analyticsHeartCount++;
    }

    void FlushAnalyticsHeart()
    {
        if (analyticsHeartConsent && analyticsHeartCount >= 5)
            QueueMetric("heart", -1, "all", "", "summary", count: analyticsHeartCount, value: analyticsHeartSum);
        analyticsHeartCount = analyticsHeartSum = 0;
    }

    void StopAnalyticsRuns()
    {
        if (!analyticsConsent) return;
        ObserveAnalyticsMini();
        if (analyticsObservedMini != null) FinishAnalyticsGame(ref analyticsMini, AnalyticsMiniOutcome(analyticsObservedMini));
        FinishAnalyticsGame(ref analyticsSign, "abandon");
        FinishAnalyticsGame(ref analyticsGaze, "abandon");
        FinishAnalyticsGame(ref analyticsStar, "abandon");
        FinishPlayMetric(ref analyticsStory, "abandon");
        FinishPlayMetric(ref analyticsTaste, "abandon");
        FlushAnalyticsHeart();
        analyticsObservedMini = null;
        SavePendingMetrics();
    }

    void DrawAnalyticsSettings(Rect card)
    {
        NovelUI.Label(new Rect(card.x + 44, 110, card.width - 88, 54), "플레이 통계 공유", NovelUI.Round, 26, NovelUI.Berry);
        NovelUI.Label(new Rect(card.x + 44, 175, card.width - 88, 84),
            "학과 선택, 플레이 횟수, 완료 시간, 게임 판정, 퀴즈 결과를 운영자에게 익명 통계로 공유해요.",
            NovelUI.Soft, 19, NovelUI.Plum, TextAnchor.UpperLeft);
        bool consent = analyticsConsent;
        if (NovelUI.Button(new Rect(card.x + 44, 275, card.width - 88, 52),
            consent ? "플레이 통계 공유 끄기" : "플레이 통계 공유에 동의", consent, 20))
        {
            PlayerPrefs.SetInt(AnalyticsConsentKey, consent ? 0 : 1);
            if (consent)
            {
                analyticsShareHeart = false;
                PlayerPrefs.DeleteKey(AnalyticsQueueKey);
                analyticsRequest?.Abort();
                analyticsPending?.events.Clear();
                analyticsStory = analyticsTaste = analyticsMini = analyticsSign = analyticsGaze = analyticsStar = null;
                analyticsObservedMini = null;
                analyticsHeartCount = analyticsHeartSum = 0;
            }
            else if (scene >= 1 && scene <= 6) BeginAnalyticsStory("resume");
            PlayerPrefs.Save();
        }

        NovelUI.Label(new Rect(card.x + 44, 368, card.width - 88, 46), "평균 심박수 공유", NovelUI.Round, 23, NovelUI.Berry);
        NovelUI.Label(new Rect(card.x + 44, 420, card.width - 88, 94),
            "이번 실행에서 플레이 중인 동안 워치 실측값을 합산해요. 운영자에게는 여러 플레이의 평균만 표시돼요.",
            NovelUI.Soft, 19, NovelUI.Plum, TextAnchor.UpperLeft);
        bool heart = analyticsHeartConsent;
        GUI.enabled = analyticsConsent;
        if (NovelUI.Button(new Rect(card.x + 44, 528, card.width - 88, 52),
            heart ? "평균 심박수 공유 끄기" : "평균 심박수 공유에 별도 동의", heart, 20))
        {
            analyticsShareHeart = !heart;
            if (heart)
            {
                analyticsRequest?.Abort();
                PendingMetrics.events.RemoveAll(metric => metric.kind == "heart");
                analyticsHeartCount = analyticsHeartSum = 0;
                SavePendingMetrics();
            }
            PlayerPrefs.Save();
        }
        GUI.enabled = true;
        if (NovelUI.Button(new Rect(card.x + 44, card.yMax - 74, 190, 54), "설정으로", false, 20))
            analyticsSettingsOpen = false;
    }
}