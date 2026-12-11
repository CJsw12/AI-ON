using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public partial class GameController
{
    const string AnalyticsConsentKey = "AION.Analytics.Consent";
    const string AnalyticsQueueKey = "AION.Analytics.Pending";
    static readonly Encoding AnalyticsEncoding = new UTF8Encoding(false);

    [Serializable] sealed class PlayMetric
    {
        public string id, day, kind, mode, item, outcome;
        public int major, seconds, count, value;
    }

    [Serializable] sealed class PlayMetricBatch
    {
        public List<PlayMetric> events = new List<PlayMetric>();
    }

    // ---- Local demo upload (Tools/PlayAnalytics/local-admin.mjs) ----
    // Only with consent AND the local-demo switch on. Metrics are saved to the monthly file first, then queued here and
    // posted with their own IDs, so a retry or a restart never counts anything twice on the server.
    const string AnalyticsUploadKey = "AION.Analytics.LocalUpload";
    const string AnalyticsOutboxKey = "AION.Analytics.Outbox";
    const string AnalyticsPcKey = "AION.Analytics.PcLabel";
    const string AnalyticsServerKey = "AION.Analytics.Server";     // "127.0.0.1:8790" or a same-router "192.168.x.x:8790"
    const string AnalyticsVenueKey = "AION.Analytics.VenueKey";    // the server's 행사 전송 키 (LAN mode)
    const string AnalyticsDefaultServer = "127.0.0.1:8790";
    const int AnalyticsUploadBatch = 200, AnalyticsOutboxLimit = 2000;

    /// <summary>Where play records go: "http://host:port" for this PC or a private (same-router) IPv4 address, or the
    /// team's own relay (AiProfessor.ProxyEndpoint + "/analytics", Server/ai-proxy/analytics.mjs). Anything else is null:
    /// the game never sends play records to any other internet address.</summary>
    static string AnalyticsServerBase
    {
        get
        {
            string text = PlayerPrefs.GetString(AnalyticsServerKey, AnalyticsDefaultServer).Trim();
            if (IsAnalyticsOnline(text)) return AiProfessor.ProxyEndpoint + "/analytics";
            if (text.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) text = text.Substring(7);
            text = text.TrimEnd('/');
            int colon = text.LastIndexOf(':');
            string host = colon > 0 ? text.Substring(0, colon) : text;
            int port = 8790;
            if (colon > 0 && (!int.TryParse(text.Substring(colon + 1), out port) || port < 1 || port > 65535)) return null;
            if (host != "localhost" && !IsPrivateIPv4(host)) return null;
            return "http://" + host + ":" + port;
        }
    }

    /// <summary>"온라인", or the relay's own https address (with or without /analytics).</summary>
    static bool IsAnalyticsOnline(string text)
    {
        if (AiProfessor.ProxyEndpoint == "") return false;
        text = text.Trim().TrimEnd('/');
        if (text.EndsWith("/analytics", StringComparison.OrdinalIgnoreCase)) text = text.Substring(0, text.Length - 10);
        return text == "온라인" || string.Equals(text, AiProfessor.ProxyEndpoint, StringComparison.OrdinalIgnoreCase);
    }

    static bool IsPrivateIPv4(string host)
    {
        string[] parts = host.Split('.');
        if (parts.Length != 4) return false;
        var n = new int[4];
        for (int i = 0; i < 4; i++) if (!int.TryParse(parts[i], out n[i]) || n[i] < 0 || n[i] > 255) return false;
        return n[0] == 127 || n[0] == 10 || (n[0] == 192 && n[1] == 168) || (n[0] == 172 && n[1] >= 16 && n[1] <= 31);
    }

    [Serializable] sealed class PlayMetricUpload
    {
        public string pc;
        public List<PlayMetric> events = new List<PlayMetric>();
    }

    PlayMetricBatch analyticsOutbox;
    UnityEngine.Networking.UnityWebRequest analyticsUploadRequest;
    readonly HashSet<string> analyticsUploadIds = new HashSet<string>();
    double analyticsNextUploadAt;
    string analyticsUploadStatus = "";
    bool analyticsUploadCached, analyticsUploadLoaded;
    bool analyticsUpload
    {
        get
        {
            if (!analyticsConsent) return false;
            if (!analyticsUploadLoaded) { analyticsUploadLoaded = true; analyticsUploadCached = PlayerPrefs.GetInt(AnalyticsUploadKey, 0) == 1; }
            return analyticsUploadCached;
        }
    }

    PlayMetricBatch AnalyticsOutbox
    {
        get
        {
            if (analyticsOutbox != null) return analyticsOutbox;
            try { analyticsOutbox = JsonUtility.FromJson<PlayMetricBatch>(PlayerPrefs.GetString(AnalyticsOutboxKey, "")); }
            catch (ArgumentException) { }
            if (analyticsOutbox?.events == null) analyticsOutbox = new PlayMetricBatch();
            return analyticsOutbox;
        }
    }

    static string AnalyticsPcLabel
    {
        get
        {
            string label = PlayerPrefs.GetString(AnalyticsPcKey, "");
            if (label.Length == 0) { label = "PC-" + Guid.NewGuid().ToString("N").Substring(0, 6); PlayerPrefs.SetString(AnalyticsPcKey, label); }
            return label;
        }
    }

    void SaveAnalyticsOutbox()
    {
        if (AnalyticsOutbox.events.Count == 0) PlayerPrefs.DeleteKey(AnalyticsOutboxKey);
        else PlayerPrefs.SetString(AnalyticsOutboxKey, JsonUtility.ToJson(AnalyticsOutbox));
    }

    void ClearAnalyticsUpload()
    {
        analyticsUploadRequest?.Abort();
        analyticsUploadRequest?.Dispose();
        analyticsUploadRequest = null;
        analyticsUploadIds.Clear();
        AnalyticsOutbox.events.Clear();
        SaveAnalyticsOutbox();
        analyticsUploadStatus = "";
    }

    /// <summary>Posts waiting metrics to the local demo server; on failure keeps them and retries in 30 s.</summary>
    void TickAnalyticsUpload()
    {
        double now = Time.realtimeSinceStartupAsDouble;
        if (analyticsUploadRequest != null)
        {
            if (!analyticsUploadRequest.isDone) return;
            bool ok = analyticsUploadRequest.result == UnityEngine.Networking.UnityWebRequest.Result.Success && analyticsUploadRequest.responseCode == 200;
            if (ok)
            {
                // The server answers 200 even for records it rejects or already has: either way they are done.
                AnalyticsOutbox.events.RemoveAll(metric => analyticsUploadIds.Contains(metric.id));
                SaveAnalyticsOutbox();
                analyticsUploadStatus = "시연 서버 전송 완료 · 대기 " + AnalyticsOutbox.events.Count + "건";
                analyticsNextUploadAt = now + 2;
            }
            else
            {
                analyticsUploadStatus = (analyticsUploadRequest.responseCode == 401 ? "전송 키가 맞지 않아요" : "시연 서버에 연결하지 못했어요") +
                    " · " + AnalyticsOutbox.events.Count + "건 보관 중, 30초 뒤 다시 보내요";
                analyticsNextUploadAt = now + 30;
            }
            analyticsUploadRequest.Dispose();
            analyticsUploadRequest = null;
            analyticsUploadIds.Clear();
            return;
        }
        if (!analyticsUpload || now < analyticsNextUploadAt || AnalyticsOutbox.events.Count == 0) return;
        string server = AnalyticsServerBase;
        if (server == null)
        {
            analyticsUploadStatus = "서버 주소가 이 PC나 같은 공유기 주소가 아니라서 보내지 않았어요.";
            analyticsNextUploadAt = now + 30;
            return;
        }
        var upload = new PlayMetricUpload { pc = AnalyticsPcLabel };
        for (int i = 0; i < AnalyticsOutbox.events.Count && i < AnalyticsUploadBatch; i++)
        {
            upload.events.Add(AnalyticsOutbox.events[i]);
            analyticsUploadIds.Add(AnalyticsOutbox.events[i].id);
        }
        analyticsUploadRequest = new UnityEngine.Networking.UnityWebRequest(server + "/api/events", "POST")
        {
            uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(AnalyticsEncoding.GetBytes(JsonUtility.ToJson(upload))),
            downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer(),
            timeout = 5,
        };
        analyticsUploadRequest.SetRequestHeader("Content-Type", "application/json");
        string venueKey = PlayerPrefs.GetString(AnalyticsVenueKey, "").Trim();
        if (venueKey.Length > 0) analyticsUploadRequest.SetRequestHeader("X-AION-Key", venueKey);
        try { analyticsUploadRequest.SendWebRequest(); }
        catch (InvalidOperationException)
        {
            // Player Settings → "Allow downloads over HTTP" must not be "Not allowed", or only localhost works.
            analyticsUploadRequest.Dispose();
            analyticsUploadRequest = null;
            analyticsUploadIds.Clear();
            analyticsUploadStatus = "이 빌드는 HTTP 전송이 막혀 있어요 (Player Settings 확인)";
            analyticsNextUploadAt = Time.realtimeSinceStartupAsDouble + 30;
        }
    }

    sealed class AnalyticsAttempt
    {
        public int Major;
        public string Mode, Item;
        public float Seconds;
    }

    PlayMetricBatch analyticsPending;
    readonly object analyticsFileLock = new object();
    Task<bool> analyticsSaveTask;
    List<PlayMetric> analyticsInFlight;
    double analyticsSaveAt, analyticsNextHeartAt;
    bool analyticsSaveFailed;
    static string AnalyticsFolder => Path.Combine(Application.persistentDataPath, "PlayAnalytics");
    bool analyticsSettingsOpen, analyticsShareHeart;
    bool analyticsConsentCached, analyticsConsentLoaded;
    bool analyticsConsent
    {
        get
        {
            if (!analyticsConsentLoaded) { analyticsConsentLoaded = true; analyticsConsentCached = PlayerPrefs.GetInt(AnalyticsConsentKey, 0) == 1; }
            return analyticsConsentCached;
        }
    }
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
        // ponytail: keep recent metrics in memory if the local disk is unavailable.
        if (events.Count >= 480) events.RemoveAt(0);
        events.Add(new PlayMetric {
            id = Guid.NewGuid().ToString("N"), day = DateTime.UtcNow.AddHours(9).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            kind = kind, major = major, mode = mode, item = item ?? "", outcome = outcome,
            seconds = Mathf.Clamp(Mathf.RoundToInt(seconds), 0, 14400), count = count, value = value
        });
    }

    void PollAnalyticsSave()
    {
        if (analyticsSaveTask == null || !analyticsSaveTask.IsCompleted) return;
        bool ok = !analyticsSaveTask.IsFaulted && !analyticsSaveTask.IsCanceled && analyticsSaveTask.Result;
        analyticsSaveTask = null;
        var batch = analyticsInFlight;
        analyticsInFlight = null;
        if (batch == null) return;
        if (ok) CommitAnalyticsSaved(batch);
        else RollbackAnalyticsSaved(batch);
    }

    void CommitAnalyticsSaved(List<PlayMetric> batch)
    {
        if (analyticsUpload)
        {
            // Saved locally first; the same records (same IDs) then wait for the local demo server.
            var outbox = AnalyticsOutbox.events;
            outbox.AddRange(batch);
            if (outbox.Count > AnalyticsOutboxLimit) outbox.RemoveRange(0, outbox.Count - AnalyticsOutboxLimit);
            SaveAnalyticsOutbox();
        }
        if (PendingMetrics.events.Count == 0) PlayerPrefs.DeleteKey(AnalyticsQueueKey);
        analyticsSaveFailed = false;
    }

    void RollbackAnalyticsSaved(List<PlayMetric> batch)
    {
        var events = PendingMetrics.events;
        batch.AddRange(events);
        if (batch.Count > 480) batch.RemoveRange(0, batch.Count - 480);
        events.Clear();
        events.AddRange(batch);
        analyticsSaveFailed = true;
    }

    void SavePendingMetrics(bool sync = false)
    {
        PollAnalyticsSave();
        if (analyticsSaveTask != null)
        {
            if (!sync) return;
            analyticsSaveTask.GetAwaiter().GetResult();
            PollAnalyticsSave();
        }
        if (!analyticsConsent || analyticsPending == null || analyticsPending.events.Count == 0) return;
        string folder = AnalyticsFolder;
        string month = DateTime.UtcNow.AddHours(9).ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);
        string filePath = Path.Combine(folder, "play-" + month + ".jsonl");
        var batch = new List<PlayMetric>(analyticsPending.events);
        analyticsPending.events.Clear();
        var lines = new StringBuilder();
        // Separate a previous interrupted write from the first complete line of this batch.
        lines.Append('\n');
        foreach (var metric in batch) lines.Append(JsonUtility.ToJson(metric)).Append('\n');
        string text = lines.ToString();

        if (sync)
        {
            try
            {
                lock (analyticsFileLock)
                {
                    Directory.CreateDirectory(folder);
                    File.AppendAllText(filePath, text, AnalyticsEncoding);
                }
                CommitAnalyticsSaved(batch);
            }
            catch (IOException) { RollbackAnalyticsSaved(batch); }
            catch (UnauthorizedAccessException) { RollbackAnalyticsSaved(batch); }
            return;
        }

        analyticsInFlight = batch;
        analyticsSaveTask = Task.Run(() =>
        {
            try
            {
                lock (analyticsFileLock)
                {
                    Directory.CreateDirectory(folder);
                    File.AppendAllText(filePath, text, AnalyticsEncoding);
                }
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        });
    }

    void OpenAnalyticsFolder()
    {
        if (analyticsConsent)
        {
            FlushAnalyticsHeart();
            _ = PendingMetrics;
            SavePendingMetrics(true);
        }
        try
        {
            Directory.CreateDirectory(AnalyticsFolder);
            Application.OpenURL(new Uri(AnalyticsFolder + Path.DirectorySeparatorChar).AbsoluteUri);
        }
        catch (IOException) { analyticsSaveFailed = true; }
        catch (UnauthorizedAccessException) { analyticsSaveFailed = true; }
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

    void QueueAnalyticsRounds(AnalyticsAttempt attempt, int right, int wrong)
    {
        if (right > 0) QueueMetric("round", attempt.Major, attempt.Mode, attempt.Item, "right", count: right);
        if (wrong > 0) QueueMetric("round", attempt.Major, attempt.Mode, attempt.Item, "wrong", count: wrong);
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
            if (outcome != "skip")
            {
                switch (current)
                {
                    case BugHunt bugs:
                        QueueAnalyticsRounds(analyticsMini, bugs.CorrectRounds, bugs.IncorrectRounds);
                        break;
                    case CircuitProbe circuit:
                        QueueAnalyticsRounds(analyticsMini, circuit.CorrectRounds, circuit.IncorrectRounds);
                        break;
                    case StroopTest stroop:
                        QueueAnalyticsRounds(analyticsMini, stroop.CorrectRounds, stroop.IncorrectRounds);
                        break;
                    case CardMatch cards:
                        QueueAnalyticsRounds(analyticsMini, cards.CorrectRounds, cards.IncorrectRounds);
                        break;
                    case StretchPractice stretch:
                        QueueMetric("score", analyticsMini.Major, analyticsMini.Mode, "스트레칭 성공 자세 수", "record", value: stretch.PassedPoses);
                        break;
                }
            }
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
        PollAnalyticsSave();
        FlushTasteRating(false);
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
        if (Time.realtimeSinceStartupAsDouble >= analyticsSaveAt && PendingMetrics.events.Count > 0)
        {
            analyticsSaveAt = Time.realtimeSinceStartupAsDouble + 5;
            SavePendingMetrics();
        }
        TickAnalyticsUpload();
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
        FlushTasteRating(true);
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
        SavePendingMetrics(true);
    }

    void DrawAnalyticsSettings(Rect card)
    {
        if (analyticsServerOpen) { DrawAnalyticsServerSettings(card); return; }
        NovelUI.Label(new Rect(card.x + 44, 110, card.width - 88, 54), "플레이 통계 기록", NovelUI.Round, 26, NovelUI.Berry);
        NovelUI.Label(new Rect(card.x + 44, 175, card.width - 88, 84),
            "학과 선택, 플레이 시간, 게임 판정, 퀴즈 결과를 이 PC에 기록해요. 운영자는 기록 파일을 모아 합산할 수 있어요.",
            NovelUI.Soft, 19, NovelUI.Plum, TextAnchor.UpperLeft);
        bool consent = analyticsConsent;
        if (NovelUI.Button(new Rect(card.x + 44, 275, card.width - 88, 52),
            consent ? "플레이 통계 기록 끄기" : "플레이 통계 기록에 동의", consent, 20))
        {
            analyticsConsentLoaded = true;
            analyticsConsentCached = !consent;
            PlayerPrefs.SetInt(AnalyticsConsentKey, analyticsConsentCached ? 1 : 0);
            if (consent)
            {
                analyticsShareHeart = false;
                PlayerPrefs.DeleteKey(AnalyticsQueueKey);
                analyticsPending?.events.Clear();
                analyticsStory = analyticsTaste = analyticsMini = analyticsSign = analyticsGaze = analyticsStar = null;
                analyticsObservedMini = null;
                analyticsHeartCount = analyticsHeartSum = 0;
                analyticsUploadLoaded = true;
                analyticsUploadCached = false;
                PlayerPrefs.SetInt(AnalyticsUploadKey, 0);
                ClearAnalyticsUpload();
            }
            else if (scene >= 1 && scene <= 6) BeginAnalyticsStory("resume");
            PlayerPrefs.Save();
        }

        NovelUI.Label(new Rect(card.x + 44, 368, card.width - 88, 46), "평균 심박수 기록", NovelUI.Round, 23, NovelUI.Berry);
        NovelUI.Label(new Rect(card.x + 44, 420, card.width - 88, 94),
            "이번 실행 동안 워치 실측값의 합계와 횟수를 로컬 통계 파일에 기록해요. 대시보드는 여러 플레이의 평균을 표시해요.",
            NovelUI.Soft, 19, NovelUI.Plum, TextAnchor.UpperLeft);
        bool heart = analyticsHeartConsent;
        GUI.enabled = analyticsConsent;
        if (NovelUI.Button(new Rect(card.x + 44, 528, card.width - 88, 52),
            heart ? "평균 심박수 기록 끄기" : "평균 심박수 기록에 별도 동의", heart, 20))
        {
            analyticsShareHeart = !heart;
            if (heart)
            {
                PendingMetrics.events.RemoveAll(metric => metric.kind == "heart");
                analyticsHeartCount = analyticsHeartSum = 0;
                SavePendingMetrics(true);
            }
            PlayerPrefs.Save();
        }
        GUI.enabled = true;
        if (analyticsSaveFailed)
            NovelUI.Label(new Rect(card.x + 44, 602, card.width - 88, 44), "통계 파일 저장을 다시 시도하고 있어요.",
                NovelUI.Soft, 17, NovelUI.DeepPink);
        if (NovelUI.Button(new Rect(card.x + 44, 660, card.width - 88, 52), "통계 기록 폴더 열기", false, 20))
            OpenAnalyticsFolder();

        // Local demo (this PC or the same router): its own page, see DrawAnalyticsServerSettings.
        GUI.enabled = analyticsConsent;
        if (NovelUI.Button(new Rect(card.x + 44, 724, card.width - 88, 48),
            "시연 서버 설정 (자동 전송 · " + (analyticsUpload ? "켜짐" : "꺼짐") + ")", analyticsUpload, 18))
            analyticsServerOpen = true;
        GUI.enabled = true;
        if (analyticsUpload)
            NovelUI.Label(new Rect(card.x + 250, card.yMax - 74, card.width - 294, 54),
                AnalyticsPcLabel + " · " + (analyticsUploadStatus.Length > 0 ? analyticsUploadStatus : "대기 " + AnalyticsOutbox.events.Count + "건"),
                NovelUI.Soft, 15, NovelUI.Plum, TextAnchor.MiddleLeft);
        if (NovelUI.Button(new Rect(card.x + 44, card.yMax - 74, 190, 54), "설정으로", false, 20))
            analyticsSettingsOpen = analyticsServerOpen = false;
    }

    // ---- 시연 서버 설정: on/off, server address (this PC or same router), venue key, status, student page QR ----
    bool analyticsServerOpen;
    string analyticsServerField, analyticsKeyField;
    Texture2D analyticsStatsQr;
    string analyticsStatsQrFor;
    static GUIStyle s_AnalyticsFieldStyle;

    string AnalyticsField(Rect rect, string value, int max)
    {
        if (s_AnalyticsFieldStyle == null)
        {
            s_AnalyticsFieldStyle = new GUIStyle(NovelUI.Input) { fontSize = 19, padding = new RectOffset(18, 18, 0, 0), border = new RectOffset() };
            s_AnalyticsFieldStyle.normal.background = s_AnalyticsFieldStyle.focused.background = s_AnalyticsFieldStyle.hover.background = null;
        }
        NovelUI.Card(rect, NovelUI.Cream, rect.height / 2, NovelUI.Pink);
        GUI.skin.settings.cursorColor = NovelUI.DeepPink;
        return GUI.TextField(rect, value, max, s_AnalyticsFieldStyle);
    }

    void DrawAnalyticsServerSettings(Rect card)
    {
        float x = card.x + 44, w = card.width - 88;
        NovelUI.Label(new Rect(x, 100, w, 50), "시연 서버 설정", NovelUI.Round, 26, NovelUI.Berry);
        NovelUI.Label(new Rect(x, 150, w, 84),
            "이 PC의 서버(127.0.0.1:8790), 같은 공유기의 운영 PC 서버, 또는 팀 온라인 서버(aion-ai-proxy)로 이름 없는 플레이 기록을 자동으로 보내요. 다른 인터넷 주소로는 보내지 않아요.",
            NovelUI.Soft, 18, NovelUI.Plum, TextAnchor.UpperLeft);

        bool upload = analyticsUpload;
        if (NovelUI.Button(new Rect(x, 238, w, 50), upload ? "자동 전송 끄기" : "자동 전송 켜기", upload, 20))
        {
            analyticsUploadLoaded = true;
            analyticsUploadCached = !upload;
            PlayerPrefs.SetInt(AnalyticsUploadKey, analyticsUploadCached ? 1 : 0);
            if (upload) ClearAnalyticsUpload();
            else { analyticsNextUploadAt = 0; analyticsUploadStatus = "전송을 켰어요"; }
            PlayerPrefs.Save();
        }

        analyticsServerField ??= PlayerPrefs.GetString(AnalyticsServerKey, AnalyticsDefaultServer);
        analyticsKeyField ??= PlayerPrefs.GetString(AnalyticsVenueKey, "");
        NovelUI.Label(new Rect(x, 304, w, 30), "서버 주소 (온라인, 192.168.0.10:8790 같은 공유기 주소, 이 PC는 127.0.0.1:8790)", NovelUI.Soft, 17, NovelUI.Berry);
        string server = AnalyticsField(new Rect(x, 336, w - 250, 48), analyticsServerField, 80);
        if (NovelUI.Button(new Rect(x + w - 240, 336, 115, 48), "온라인", IsAnalyticsOnline(server), 18)) { server = "온라인"; GUIUtility.keyboardControl = 0; }
        if (NovelUI.Button(new Rect(x + w - 115, 336, 115, 48), "이 PC", server.Trim() == AnalyticsDefaultServer, 18)) { server = AnalyticsDefaultServer; GUIUtility.keyboardControl = 0; }
        NovelUI.Label(new Rect(x, 396, w, 30), "전송 키 (온라인·같은 공유기 서버의 키, 이 PC만이면 비워 둬요)", NovelUI.Soft, 17, NovelUI.Berry);
        string key = AnalyticsField(new Rect(x, 428, w, 48), analyticsKeyField, 64);
        if (server != analyticsServerField || key != analyticsKeyField)
        {
            analyticsServerField = server; analyticsKeyField = key;
            PlayerPrefs.SetString(AnalyticsServerKey, server.Trim());
            PlayerPrefs.SetString(AnalyticsVenueKey, key.Trim());
            PlayerPrefs.Save();
            analyticsNextUploadAt = 0;   // try the new address right away
        }

        string serverBase = AnalyticsServerBase;
        string status = serverBase == null ? "온라인, 이 PC(127.0.0.1), 같은 공유기 주소(192.168.x.x, 10.x.x.x, 172.16~31.x.x)만 쓸 수 있어요."
            : !upload ? "자동 전송이 꺼져 있어요."
            : AnalyticsPcLabel + " · " + (analyticsUploadStatus.Length > 0 ? analyticsUploadStatus : "대기 " + AnalyticsOutbox.events.Count + "건");
        NovelUI.Label(new Rect(x, 488, w, 50), status, NovelUI.Soft, 17, serverBase == null ? NovelUI.DeepPink : NovelUI.Plum, TextAnchor.UpperLeft);

        // Students' phones on the same router open the public totals page (/stats); a loopback address would not reach them.
        bool reachable = serverBase != null && !serverBase.Contains("://127.") && !serverBase.Contains("://localhost");
        if (reachable)
        {
            string url = serverBase + "/stats";
            if (analyticsStatsQrFor != url)
            {
                if (analyticsStatsQr != null) Destroy(analyticsStatsQr);
                analyticsStatsQr = MakeQr(url);
                analyticsStatsQrFor = url;
            }
            if (analyticsStatsQr != null)
            {
                Rect qr = new Rect(x, 548, 170, 170);
                NovelUI.Fill(qr, Color.white, 8);
                GUI.DrawTexture(new Rect(qr.x + 8, qr.y + 8, qr.width - 16, qr.height - 16), analyticsStatsQr, ScaleMode.ScaleToFit, false);
                NovelUI.Label(new Rect(x + 190, 560, w - 190, 150),
                    "학생 휴대폰으로 찍으면 '다른 체험자들은?' 통계 페이지가 열려요.\n" + url + (serverBase.StartsWith("https://") ? "\n인터넷이 되는 곳이면 어디서든 열려요." : "\n휴대폰도 같은 공유기(Wi-Fi)에 연결돼 있어야 해요."),
                    NovelUI.Soft, 16, NovelUI.Plum, TextAnchor.UpperLeft);
            }
        }
        if (NovelUI.Button(new Rect(x, card.yMax - 74, 190, 54), "통계 설정으로", false, 20)) analyticsServerOpen = false;
    }
}