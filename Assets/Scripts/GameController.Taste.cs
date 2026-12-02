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
    sealed class TasteRecord { public string Department; public int Stars; public bool Skipped, QuizRight; }

    bool tasteOpen;
    TasteStep tasteStep;
    int tasteFaculty, tasteCollege, tasteStars, tastePick = -1;
    bool tasteSkipped;
    MiniGameTheme tasteTheme;
    Quiz tasteQuiz;
    readonly List<TasteRecord> tasteRecords = new List<TasteRecord>();

    void OpenTaste()
    {
        novelAudio.Play("Select");
        tasteOpen = true;
        tasteStep = TasteStep.Pick;
        tasteCollege = titleCollege;
    }

    void CloseTaste()
    {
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
        tasteRecords.RemoveAll(r => r.Department == Stories.All[tasteFaculty].Name);
        tasteRecords.Add(new TasteRecord
        {
            Department = Stories.All[tasteFaculty].Name, Stars = tasteStars, Skipped = tasteSkipped,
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
        TasteRecord last = tasteRecords.Count > 0 ? tasteRecords[tasteRecords.Count - 1] : null;
        if (last != null && MajorInfo.TryGet(last.Department, out MajorInfo.Entry info) && !string.IsNullOrEmpty(info.Url))
            b.Append(last.Department).Append(" 정보: ").Append(info.Url);
        else b.Append("학과 정보: 커리어넷에서 학과 이름을 검색해 보세요");
        return b.ToString();
    }

    void DrawTaste()
    {
        Dreamy(.5f);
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
        NovelUI.Label(new Rect(card.x + 80, card.y + 180, card.width - 160, 90), "이 학과가 무엇을 배우고 졸업 후 어떤 일을 하는지 학과 정보에서 확인해 보세요.\n다른 학과도 맛보고 비교해 보면 나에게 맞는 학과를 찾기 쉬워요.", NovelUI.Soft, 20, NovelUI.Plum, TextAnchor.MiddleCenter);
        if (NovelUI.Button(new Rect(card.center.x - 200, card.y + 300, 400, 64), "학과 정보 보기", true, 24)) OpenMajorInfo(tasteFaculty);
        if (NovelUI.Button(new Rect(card.center.x - 200, card.y + 380, 400, 64), "다른 학과 맛보기", false, 24)) { novelAudio.Play("Select"); tasteStep = TasteStep.Pick; }
        if (NovelUI.Button(new Rect(card.center.x - 200, card.y + 460, 400, 64), "맛본 학과 결과지 QR (" + tasteRecords.Count + "곳)", false, 22))
            OpenResultQr("학과 맛보기 결과지", TasteResultText());
        if (NovelUI.Button(new Rect(card.x + 30, card.yMax - 76, 150, 50), "타이틀로", false, 20)) CloseTaste();
    }
}
