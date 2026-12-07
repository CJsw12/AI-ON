using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// 학과 맛보기 (about five minutes per department, for booths and quick comparison): pick a department → a short
// introduction → its own minigame in non-major mode → one multiple-choice problem → a result with the 학과 정보 card,
// "another department", and a 결과지 QR covering every department tasted this session. Nothing here touches
// affection, endings, saves or the fit report; the minigame runs through the practice host (practice != null).
public partial class GameController
{
    enum TasteStep { Pick, Intro, Quiz, Result }
    sealed class TasteRecord { public string Department; public int Stars; public bool Skipped, QuizRight; public int Interest = -1; }

    bool tasteOpen;
    TasteStep tasteStep;
    int tasteFaculty, tasteCollege, tasteStars, tastePick = -1;
    bool tasteSkipped;
    MiniGameTheme tasteTheme;
    Quiz tasteQuiz;
    readonly List<TasteRecord> tasteRecords = new List<TasteRecord>();
    bool tasteMapOpen;
    int tasteMapSelected;
    Vector2 tasteMapScroll;
    readonly HashSet<string> tasteMapRecommendations = new HashSet<string>();
    string tasteMapRecommendationSource;

    void OpenTasteMap()
    {
        tasteMapOpen = true;
        tasteMapScroll = Vector2.zero;
        tasteMapSelected = Mathf.Clamp(tasteFaculty, 0, Stories.All.Length - 1);
        tasteMapRecommendations.Clear();
        tasteMapRecommendationSource = null;
        // Prefer the selected department's saved report; otherwise use the first available one.
        var report = ReadComparisonReport(tasteMapSelected);
        if (report == null) for (int j = 0; j < Stories.All.Length; j++)
        {
            report = ReadComparisonReport(j);
            if (report != null) break;
        }
        if (report?.Recommendations != null)
        {
            tasteMapRecommendationSource = report.Major;
            foreach (string name in report.Recommendations) tasteMapRecommendations.Add(name);
        }
        novelAudio.Play("Select");
    }

    string MapStatus(int index)
    {
        bool tasted = tasteRecords.Exists(r => r.Department == Stories.All[index].Name);
        return MapCompleted(index) ? (tasted ? "맛보기 · 스토리 완료" : "스토리 완료") : tasted ? "맛보기 완료" : "아직 미체험";
    }
    void DrawTasteMap()
    {
        Rect panel = new Rect(65, 30, 1150, 840);
        NovelUI.Card(panel, NovelUI.Cream, 30, NovelUI.Pink);
        int count = 0;
        for (int j = 0; j < Stories.All.Length; j++)
            if (MapCompleted(j) || tasteRecords.Exists(r => r.Department == Stories.All[j].Name)) count++;
        NovelUI.Label(new Rect(100, 48, 1080, 50), "나의 학과 체험 지도 · " + count + " / " + Stories.All.Length + "곳", NovelUI.Round, 30, NovelUI.Berry, TextAnchor.MiddleCenter);
        NovelUI.Label(new Rect(100, 105, 1080, 45), "학부별 학과를 눌러 다음 체험을 골라요. 맛보기는 이번 실행, 스토리 완료는 저장된 엔딩 기록이에요.", NovelUI.Soft, 18, NovelUI.Plum, TextAnchor.MiddleCenter);
        Rect view = new Rect(95, 165, 1090, 440);
        float rows = Mathf.Ceil(Stories.Colleges.Length / 2f);
        int maxDepartments = 0;
        for (int c = 0; c < Stories.Colleges.Length; c++) maxDepartments = Mathf.Max(maxDepartments, Stories.In(c).Length);
        float groupHeight = 60 + maxDepartments * 62;
        tasteMapScroll = GUI.BeginScrollView(view, tasteMapScroll, new Rect(0, 0, 1060, rows * (groupHeight + 20)));
        for (int c = 0; c < Stories.Colleges.Length; c++)
        {
            Rect group = new Rect((c % 2) * 540, (c / 2) * (groupHeight + 20), 520, groupHeight);
            NovelUI.Card(group, Color.white, 20, NovelUI.Blush, 2);
            NovelUI.Label(new Rect(group.x + 20, group.y + 10, 480, 35), Stories.Colleges[c], NovelUI.Round, 22, NovelUI.Berry);
            int[] departments = Stories.In(c);
            for (int k = 0; k < departments.Length; k++)
            {
                int index = departments[k];
                string name = Stories.All[index].Name;
                string label = name + " · " + MapStatus(index) + (tasteMapRecommendations.Contains(name) ? " · 추천" : "");
                if (NovelUI.Button(new Rect(group.x + 15, group.y + 52 + k * 62, 490, 54), label, tasteMapSelected == index, 18))
                { tasteMapSelected = index; novelAudio.Play("Toggle"); }
            }
        }
        GUI.EndScrollView();
        string selectedName = Stories.All[tasteMapSelected].Name;
        NovelUI.Label(new Rect(115, 620, 1050, 38), selectedName + " · " + MapStatus(tasteMapSelected), NovelUI.Round, 24, NovelUI.Berry, TextAnchor.MiddleCenter);
        string recommendation = tasteMapRecommendationSource == null ? "저장된 궁합 리포트가 생기면 다음 탐색 학과도 표시해요." : tasteMapRecommendationSource + " 궁합 리포트의 탐색 추천이에요. 적성이나 학과 순위를 뜻하지 않아요.";
        NovelUI.Label(new Rect(115, 663, 1050, 42), recommendation, NovelUI.Soft, 17, NovelUI.Plum, TextAnchor.MiddleCenter);
        if (NovelUI.Button(new Rect(135, 725, 290, 55), "이 학과 맛보기", true, 21)) { tasteMapOpen = false; BeginTaste(tasteMapSelected); }
        if (NovelUI.Button(new Rect(495, 725, 290, 55), "학과 정보 · 비교", false, 21)) OpenMajorInfo(tasteMapSelected);
        if (NovelUI.Button(new Rect(855, 725, 290, 55), "맛보기 목록으로", false, 21) || Pressed(KeyCode.Escape)) { tasteMapOpen = false; tasteStep = TasteStep.Pick; }
    }

    void OpenTaste()
    {
        novelAudio.Play("Select");
        tasteOpen = true;
        tasteMapOpen = false;
        interestOpen = false;
        tasteStep = TasteStep.Pick;
        tasteCollege = titleCollege;
    }

    void CloseTaste()
    {
        FinishPlayMetric(ref analyticsTaste, "abandon");
        novelAudio.Play("Back");
        tasteOpen = false;
    }

    /// <summary>The department's own minigame (not the shared cards/timing/coffee), or its first minigame.</summary>
    static MiniGameTheme TasteGame(Story story)
    {
        MiniGameTheme first = null;
        foreach (Slot slot in story.Slots)
        {
            if (slot.Game == null) continue;
            if (first == null) first = slot.Game;
            MiniGameKind k = slot.Game.Kind;
            if (k != MiniGameKind.Cards && k != MiniGameKind.Timing && k != MiniGameKind.Coffee) return slot.Game;
        }
        return first;
    }

    /// <summary>The first multiple-choice problem (the beginners' version), so it can be answered in a few seconds.</summary>
    static Quiz TasteQuizFor(Story story)
    {
        foreach (Slot slot in story.Slots)
            if (slot.Minor != null && slot.Minor.Options != null && slot.Minor.Options.Length >= 2) return slot.Minor;
        return null;
    }

    void BeginTaste(int facultyIndex)
    {
        novelAudio.Play("Select");
        tasteFaculty = facultyIndex;
        Story story = Stories.All[facultyIndex];
        tasteTheme = TasteGame(story);
        tasteQuiz = TasteQuizFor(story);
        tastePick = -1;
        tasteStars = 0;
        tasteSkipped = false;
        tasteStep = TasteStep.Intro;
    }

    void StartTasteGame()
    {
        BeginAnalyticsTaste();
        if (tasteTheme == null) { tasteStep = TasteStep.Quiz; return; }
        novelAudio.Play("Select");
        practice = tasteTheme;
        MiniGame.Easy = true;   // non-major experience: slower clock, intro card, hints
        miniGame = MiniGames.Create(tasteTheme, 0, true, false);
    }

    /// <summary>Called instead of the practice menu when the minigame is closed or finished during a taste run.</summary>
    void FinishTasteGame()
    {
        if (miniGame != null)
        {
            tasteStars = miniGame.Done ? Mathf.Clamp(miniGame.Delta, 0, 2) : 0;
            tasteSkipped = !miniGame.Done || miniGame.Summary == "스킵 (정답 처리)";
            if (miniGame is StretchPractice stretchGame) stretchGame.Release();
        }
        novelAudio.StopVoice();
        practice = null;
        miniGame = null;
        tasteStep = tasteQuiz != null ? TasteStep.Quiz : TasteStep.Result;
        if (tasteQuiz == null) RecordTaste();
    }

    void RecordTaste()
    {
        if (tasteQuiz != null && tastePick >= 0)
            QueueMetric("quiz", tasteFaculty, "taste", "맛보기 문제", tastePick == tasteQuiz.Answer ? "right" : "wrong");
        FinishPlayMetric(ref analyticsTaste, "complete");
        string department = Stories.All[tasteFaculty].Name;
        int previousInterest = tasteRecords.Find(r => r.Department == department)?.Interest ?? -1;
        tasteRecords.RemoveAll(r => r.Department == department);
        tasteRecords.Add(new TasteRecord
        {
            Department = department, Stars = tasteStars, Skipped = tasteSkipped, Interest = previousInterest,
            QuizRight = tasteQuiz != null && tastePick == tasteQuiz.Answer,
        });
    }

    string TasteResultText()
    {
        var b = new StringBuilder();
        b.Append("[두근두근 캠퍼스 학과 맛보기]\n").Append(DateTime.Now.ToString("yyyy-MM-dd")).Append('\n');
        foreach (TasteRecord r in tasteRecords)
            b.Append("• ").Append(r.Department).Append(": 미니게임 ").Append(r.Skipped ? "건너뜀" : new string('★', r.Stars + 1) + new string('☆', 2 - r.Stars))
             .Append(" · 문제 ").Append(r.QuizRight ? "정답" : "오답").Append('\n');
        string latestDepartment = tasteRecords.Count > 0 ? tasteRecords[tasteRecords.Count - 1].Department : null;
        var link = MajorInfo.CollegeLink(latestDepartment);
        b.Append(link.Label).Append(": ").Append(link.Url);
        return b.ToString();
    }

    void DrawTaste()
    {
        Dreamy(.5f);
        if (interestOpen) { DrawInterestCheck(); return; }
        if (tasteMapOpen) { DrawTasteMap(); return; }
        Rect card = new Rect(170, 60, 940, 780);
        NovelUI.Card(card, NovelUI.Alpha(NovelUI.Cream, .97f), 34, NovelUI.Pink);
        switch (tasteStep)
        {
            case TasteStep.Pick: DrawTastePick(card); break;
            case TasteStep.Intro: DrawTasteIntro(card); break;
            case TasteStep.Quiz: DrawTasteQuiz(card); break;
            default: DrawTasteResult(card); break;
        }
    }

    void DrawTastePick(Rect card)
    {
        NovelUI.Label(new Rect(card.x, card.y + 26, card.width, 46), "학과 맛보기", NovelUI.Round, 34, NovelUI.Berry, TextAnchor.MiddleCenter);
        NovelUI.Label(new Rect(card.x, card.y + 76, card.width, 30), "학과마다 약 5분 · 소개 → 그 학과 미니게임 → 문제 1개 → 학과 정보", NovelUI.Soft, 19, NovelUI.Plum, TextAnchor.MiddleCenter, FontStyle.Bold);
        int college = NovelUI.Segmented(new Rect(card.x + 90, card.y + 124, card.width - 180, 48), Stories.Colleges, tasteCollege, 18);
        if (college != tasteCollege) { novelAudio.Play("Toggle"); tasteCollege = college; }
        int[] faculties = Stories.In(tasteCollege);
        for (int i = 0; i < faculties.Length; i++)
        {
            Story story = Stories.All[faculties[i]];
            Rect row = new Rect(card.x + 140, card.y + 196 + i * 74, card.width - 280, 60);
            bool tasted = tasteRecords.Exists(r => r.Department == story.Name);
            if (NovelUI.Button(row, story.Name + (tasted ? "  ✓" : ""), false, 23)) { BeginTaste(faculties[i]); return; }
        }
        if (tasteRecords.Count > 0 && NovelUI.Button(new Rect(card.center.x - 150, card.yMax - 150, 300, 56), "맛본 학과 결과지 QR", false, 20))
            OpenResultQr("학과 맛보기 결과지", TasteResultText());
        if (NovelUI.Button(new Rect(card.x + 30, card.yMax - 76, 150, 50), "타이틀로", false, 20)) CloseTaste();
        if (NovelUI.Button(new Rect(card.xMax - 290, card.yMax - 76, 250, 50), "학과 체험 지도", true, 20)) OpenTasteMap();
        if (NovelUI.Button(new Rect(card.center.x - 125, card.yMax - 76, 250, 50), "전공 관심도 체크", false, 20)) OpenInterestCheck();
    }

    void DrawTasteIntro(Rect card)
    {
        Story story = Stories.All[tasteFaculty];
        NovelUI.Label(new Rect(card.x, card.y + 26, card.width, 46), story.Name + " 맛보기", NovelUI.Round, 34, NovelUI.Berry, TextAnchor.MiddleCenter);
        string summary = MajorInfo.TryGet(story.Name, out MajorInfo.Entry info) ? info.Summary : story.Tag;
        NovelUI.Label(new Rect(card.x + 70, card.y + 100, card.width - 140, 80), summary, NovelUI.Soft, 23, NovelUI.Plum, TextAnchor.MiddleCenter, FontStyle.Bold);

        string game = tasteTheme != null ? tasteTheme.Title : "(미니게임 준비 중)";
        string[] steps = { "① 학과 미니게임 · " + game, "② 이 학과 1학년이 푸는 문제 1개", "③ 결과와 학과 정보(진로·과목) 보기" };
        for (int i = 0; i < steps.Length; i++)
        {
            Rect row = new Rect(card.x + 120, card.y + 210 + i * 84, card.width - 240, 70);
            NovelUI.Card(row, Color.white, 18, NovelUI.Blush, 2);
            NovelUI.Label(new Rect(row.x + 24, row.y, row.width - 48, row.height), steps[i], NovelUI.Round, 21, NovelUI.Berry, TextAnchor.MiddleLeft);
        }
        NovelUI.Label(new Rect(card.x, card.y + 480, card.width, 30), "비전공자 모드로 진행돼요 · 호감도와 엔딩에는 반영되지 않아요", NovelUI.Soft, 17, NovelUI.Plum, TextAnchor.MiddleCenter);
        if (NovelUI.Button(new Rect(card.center.x - 170, card.y + 560, 340, 72), "맛보기 시작", true, 26)) StartTasteGame();
        if (NovelUI.Button(new Rect(card.x + 30, card.yMax - 76, 150, 50), "이전", false, 20)) { novelAudio.Play("Back"); tasteStep = TasteStep.Pick; }
    }

    void DrawTasteQuiz(Rect card)
    {
        Story story = Stories.All[tasteFaculty];
        NovelUI.Label(new Rect(card.x, card.y + 26, card.width, 46), story.Name + " · 1학년 문제", NovelUI.Round, 32, NovelUI.Berry, TextAnchor.MiddleCenter);
        NovelUI.Label(new Rect(card.x + 70, card.y + 96, card.width - 140, 110), tasteQuiz.Prompt, NovelUI.Soft, 24, NovelUI.Berry, TextAnchor.MiddleCenter, FontStyle.Bold);
        bool answered = tastePick >= 0;
        for (int i = 0; i < tasteQuiz.Options.Length; i++)
        {
            Rect row = new Rect(card.x + 110, card.y + 230 + i * 78, card.width - 220, 64);
            bool right = i == tasteQuiz.Answer, picked = i == tastePick;
            if (answered)
            {
                NovelUI.Card(row, right ? NovelUI.Mint : picked ? NovelUI.Pink : Color.white, 18, NovelUI.Blush, 2);
                NovelUI.Label(new Rect(row.x + 22, row.y, row.width - 44, row.height), (right ? "✓ " : picked ? "✗ " : "") + tasteQuiz.Options[i], NovelUI.Round, 20, NovelUI.Berry, TextAnchor.MiddleLeft);
            }
            else if (NovelUI.Button(row, tasteQuiz.Options[i], false, 20)) { tastePick = i; novelAudio.Play(right ? "Up" : "Down"); RecordTaste(); }
        }
        if (!answered) return;
        // The professor's reply explains the answer (strict professor's wording).
        string reply = tasteQuiz.Replies != null && tasteQuiz.Replies.Length > 0 && tastePick < tasteQuiz.Replies[0].Length ? tasteQuiz.Replies[0][tastePick] : "";
        NovelUI.Label(new Rect(card.x + 90, card.y + 236 + tasteQuiz.Options.Length * 78, card.width - 180, 110), reply, NovelUI.Soft, 19, NovelUI.Plum, TextAnchor.UpperCenter);
        if (NovelUI.Button(new Rect(card.center.x - 150, card.yMax - 90, 300, 62), "결과 보기", true, 23)) { novelAudio.Play("Select"); tasteStep = TasteStep.Result; }
    }

    void DrawTasteResult(Rect card)
    {
        Story story = Stories.All[tasteFaculty];
        NovelUI.Label(new Rect(card.x, card.y + 26, card.width, 46), story.Name + " 맛보기 결과", NovelUI.Round, 34, NovelUI.Berry, TextAnchor.MiddleCenter);
        string game = tasteSkipped ? "건너뜀" : new string('★', tasteStars + 1) + new string('☆', 2 - tasteStars);
        string quiz = tasteQuiz == null ? "없음" : tastePick == tasteQuiz.Answer ? "정답" : "오답";
        NovelUI.Label(new Rect(card.x, card.y + 110, card.width, 50), "미니게임 " + game + "   ·   문제 " + quiz, NovelUI.Round, 28, NovelUI.DeepPink, TextAnchor.MiddleCenter);
        // Once the student has given their own 소감, the same space shows other players' totals (local demo server).
        TasteRecord mine = tasteRecords.Find(r => r.Department == story.Name);
        string peer = mine != null && mine.Interest >= 0 ? PeerStatsText(tasteFaculty) : null;
        NovelUI.Label(new Rect(card.x + 80, card.y + 180, card.width - 160, 90), peer ?? "이 학과가 무엇을 배우고 졸업 후 어떤 일을 하는지 학과 정보에서 확인해 보세요.\n다른 학과도 맛보고 비교해 보면 나에게 맞는 학과를 찾기 쉬워요.",
            NovelUI.Soft, peer != null ? 19 : 20, peer != null ? NovelUI.Berry : NovelUI.Plum, TextAnchor.MiddleCenter, peer != null ? FontStyle.Bold : FontStyle.Normal);
        if (NovelUI.Button(new Rect(card.center.x - 200, card.y + 300, 400, 64), "학과 정보 보기", true, 24)) OpenMajorInfo(tasteFaculty);
        if (NovelUI.Button(new Rect(card.center.x - 200, card.y + 380, 400, 64), "다른 학과 맛보기", false, 24)) { novelAudio.Play("Select"); tasteStep = TasteStep.Pick; }
        if (NovelUI.Button(new Rect(card.center.x - 200, card.y + 460, 400, 64), "맛본 학과 결과지 QR (" + tasteRecords.Count + "곳)", false, 22))
            OpenResultQr("학과 맛보기 결과지", TasteResultText());
        if (NovelUI.Button(new Rect(card.center.x - 200, card.y + 540, 400, 60), "학과 체험 지도", false, 22)) OpenTasteMap();
        DrawTasteInterestFeedback(card);
        if (NovelUI.Button(new Rect(card.x + 30, card.yMax - 76, 150, 50), "타이틀로", false, 20)) CloseTaste();
        if (PeerStatsPageAvailable && NovelUI.Button(new Rect(card.x + 200, card.yMax - 76, 240, 50), "다른 체험자 통계", false, 19)) OpenPeerStatsPage();
    }
}
