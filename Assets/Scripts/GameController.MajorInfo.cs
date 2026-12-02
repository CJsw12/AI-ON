using UnityEngine;

// 학과 정보 카드: main courses, related licences, careers, helpful high-school subjects and who it suits
// (MajorInfo), with the official source and a QR code to its page. Opened from the experience-level step after
// picking a department and from the ending screen.
public partial class GameController
{
    bool majorInfoOpen;
    int majorInfoFaculty;
    Texture2D majorInfoQr;
    bool majorCompareOpen;
    bool MapCompleted(int index) => EndingBook.Count(index, 0) + EndingBook.Count(index, 1) > 0;
    int compareLeft, compareRight;
    Vector2 compareLeftScroll, compareRightScroll;
    MajorFitReport compareLeftReport, compareRightReport;

    void OpenMajorInfo(int facultyIndex)
    {
        if (!MajorInfo.TryGet(Stories.All[facultyIndex].Name, out MajorInfo.Entry info)) { ShowToast("학과 정보를 준비 중이에요"); return; }
        novelAudio.Play("Select");
        majorInfoFaculty = facultyIndex;
        majorInfoOpen = true;
        CloseMajorInfoQr();
        if (!string.IsNullOrEmpty(info.Url)) majorInfoQr = MakeQr(info.Url);
    }

    void CloseMajorInfo()
    {
        novelAudio.Play("Back");
        majorInfoOpen = false;
        majorCompareOpen = false;
        CloseMajorInfoQr();
    }

    void CloseMajorInfoQr()
    {
        if (majorInfoQr != null) { Destroy(majorInfoQr); majorInfoQr = null; }
    }

    /// <summary>A black-on-white QR texture (point-filtered so it stays sharp when scaled), or null if encoding fails.</summary>
    static Texture2D MakeQr(string text, QRCoder.QRCodeGenerator.ECCLevel level = QRCoder.QRCodeGenerator.ECCLevel.M)
    {
        try
        {
            using (var data = QRCoder.QRCodeGenerator.GenerateQrCode(text, level))
            {
                int n = data.ModuleMatrix.Count;
                var qr = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                        pixels[(n - 1 - y) * n + x] = data.ModuleMatrix[y][x] ? new Color32(0, 0, 0, 255) : new Color32(255, 255, 255, 255);
                qr.SetPixels32(pixels);
                qr.Apply(false, true);
                return qr;
            }
        }
        catch (System.Exception e) { Debug.LogWarning("[major info] QR failed: " + e.Message); return null; }
    }

    void DrawMajorInfo()
    {
        if (majorCompareOpen) { DrawMajorComparison(); return; }
        Story story = Stories.All[majorInfoFaculty];
        if (!MajorInfo.TryGet(story.Name, out MajorInfo.Entry info)) { majorInfoOpen = false; return; }
        Dreamy(.55f);
        Rect card = new Rect(120, 30, 1040, 840);
        NovelUI.Card(card, NovelUI.Alpha(NovelUI.Cream, .97f), 30, NovelUI.Pink);
        NovelUI.Label(new Rect(card.x, card.y + 18, card.width, 46), story.Name + " · 학과 정보", NovelUI.Round, 32, NovelUI.Berry, TextAnchor.MiddleCenter);
        NovelUI.Label(new Rect(card.x + 60, card.y + 66, card.width - 120, 56), info.Summary, NovelUI.Soft, 21, NovelUI.Plum, TextAnchor.MiddleCenter, FontStyle.Bold);

        // Left: main courses and related licences. Right: careers, high-school subjects, who it suits.
        // The source lists courses without years, so no year-by-year plan is shown.
        float left = card.x + 50, right = card.x + 545, top = card.y + 130;
        DrawMajorInfoSection(new Rect(left, top, 450, 200), "이런 과목을 배워요 (주요 교과목)", info.Courses);
        DrawMajorInfoSection(new Rect(left, top + 210, 450, 216), "관련 자격", info.Licenses);
        DrawMajorInfoSection(new Rect(right, top, 450, 150), "졸업 후 이런 일을 해요", info.Careers);
        DrawMajorInfoSection(new Rect(right, top + 160, 450, 120), "고등학교 때 도움이 되는 과목", info.HighSchool);
        DrawMajorInfoSection(new Rect(right, top + 290, 450, 136), "이런 사람에게 잘 맞아요", info.FitFor);

        // Source and "find out more": the official page as a QR code, with a search phrase when the QR can't be used.
        Rect more = new Rect(left, card.y + 572, card.width - 100, 168);
        NovelUI.Card(more, Color.white, 16, NovelUI.Mint, 2);
        float textWidth = more.width - (majorInfoQr != null ? 200 : 40);
        NovelUI.Label(new Rect(more.x + 20, more.y + 12, textWidth, 30), "더 알아보기", NovelUI.Round, 20, NovelUI.DeepPink);
        string sourceLine = string.IsNullOrEmpty(info.Source) ? "출처: 일반적인 대학 교육과정 안내" : "출처: " + info.Source;
        string searchLine = string.IsNullOrEmpty(info.Search) ? "" : "\n휴대폰으로 QR을 찍거나, 검색창에 '" + info.Search + "'를 검색해 보세요.";
        NovelUI.Label(new Rect(more.x + 20, more.y + 46, textWidth, 70), sourceLine + searchLine, NovelUI.Soft, 16, NovelUI.Berry);
        NovelUI.Label(new Rect(more.x + 20, more.y + 122, textWidth, 36),
            "※ 전국 대학을 아우르는 안내예요. 대학마다 교과목과 진로는 다를 수 있어요.", NovelUI.Soft, 15, NovelUI.Plum);
        if (majorInfoQr != null)
        {
            Rect qr = new Rect(more.xMax - 160, more.y + 10, 148, 148);
            NovelUI.Fill(qr, Color.white, 6);
            GUI.DrawTexture(new Rect(qr.x + 6, qr.y + 6, qr.width - 12, qr.height - 12), majorInfoQr, ScaleMode.ScaleToFit, false);
        }

        if (NovelUI.Button(new Rect(card.center.x - 290, card.yMax - 82, 280, 60), "다른 학과와 비교", false, 22))
        {
            compareLeft = majorInfoFaculty;
            compareRight = (compareLeft + 1) % Stories.All.Length;
            compareLeftScroll = compareRightScroll = Vector2.zero;
            RefreshComparison();
            majorCompareOpen = true;
        }
        if (NovelUI.Button(new Rect(card.center.x + 20, card.yMax - 82, 260, 60), "닫기", true, 22)
            || Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            CloseMajorInfo();
    }

    MajorFitReport ReadComparisonReport(int index)
    {
        if (fitReport != null && fitReport.Major == Stories.All[index].Name) return fitReport;
        try
        {
            var report = JsonUtility.FromJson<MajorFitReport>(PlayerPrefs.GetString(FitReportKey(index), ""));
            return report != null && report.Major == Stories.All[index].Name ? report : null;
        }
        catch (System.Exception) { return null; }
    }
    void RefreshComparison()
    {
        compareLeftReport = ReadComparisonReport(compareLeft);
        compareRightReport = ReadComparisonReport(compareRight);
    }
    void ChangeComparison(ref int selected, int other, int direction, ref Vector2 scroll)
    {
        if (Stories.All.Length < 2) return;
        do { selected = (selected + direction + Stories.All.Length) % Stories.All.Length; } while (selected == other);
        scroll = Vector2.zero;
        RefreshComparison();
        novelAudio.Play("Toggle");
    }
    void DrawMajorComparison()
    {
        Dreamy(.55f);
        NovelUI.Card(new Rect(60, 30, 1160, 840), NovelUI.Cream, 30, NovelUI.Pink);
        NovelUI.Label(new Rect(100, 45, 1080, 50), "학과 비교 · 나에게 궁금한 두 학과", NovelUI.Round, 30, NovelUI.Berry, TextAnchor.MiddleCenter);
        NovelUI.Label(new Rect(100, 100, 1080, 40), "양쪽 화살표로 학과를 바꿔 보세요. 각 카드 안에서 스크롤할 수 있어요.", NovelUI.Soft, 18, NovelUI.Plum, TextAnchor.MiddleCenter);
        DrawComparisonColumn(new Rect(90, 155, 530, 565), ref compareLeft, compareRight, ref compareLeftScroll, compareLeftReport);
        DrawComparisonColumn(new Rect(660, 155, 530, 565), ref compareRight, compareLeft, ref compareRightScroll, compareRightReport);
        NovelUI.Label(new Rect(105, 735, 1070, 52), "궁합은 게임 속 체험을 바탕으로 한 참고 정보예요. 맛보기는 이번 실행 기록이며, 주요 과목과 진로는 대학마다 달라요.", NovelUI.Soft, 17, NovelUI.Plum, TextAnchor.MiddleCenter);
        if (NovelUI.Button(new Rect(490, 795, 300, 52), "학과 정보로 돌아가기", true, 21) || Pressed(KeyCode.Escape)) majorCompareOpen = false;
    }
    void DrawComparisonColumn(Rect card, ref int index, int other, ref Vector2 scroll, MajorFitReport report)
    {
        NovelUI.Card(card, Color.white, 20, NovelUI.Blush, 2);
        if (NovelUI.Button(new Rect(card.x + 12, card.y + 12, 54, 45), "◀", false, 20)) ChangeComparison(ref index, other, -1, ref scroll);
        NovelUI.Label(new Rect(card.x + 72, card.y + 10, card.width - 144, 48), Stories.All[index].Name, NovelUI.Round, 25, NovelUI.Berry, TextAnchor.MiddleCenter);
        if (NovelUI.Button(new Rect(card.xMax - 66, card.y + 12, 54, 45), "▶", false, 20)) ChangeComparison(ref index, other, 1, ref scroll);
        // Resolve again after a selection change so the heading and result always agree.
        report = index == compareLeft ? compareLeftReport : compareRightReport;
        MajorInfo.TryGet(Stories.All[index].Name, out MajorInfo.Entry info);
        string department = Stories.All[index].Name;
        TasteRecord taste = tasteRecords.Find(r => r.Department == department);
        string result = "스토리 체험: " + (EndingBook.Count(index, 0) + EndingBook.Count(index, 1) > 0 ? "엔딩 도달" : "완료 기록 없음");
        result += "\n궁합: " + (report == null ? "저장된 리포트 없음" : report.Level + "\n학습 스타일: " + report.Style);
        result += "\n맛보기: " + (taste == null ? "체험 기록 없음" : (taste.Skipped ? "미니게임 건너뜀" : "미니게임 " + new string('★', taste.Stars + 1)) + " · 문제 " + (taste.QuizRight ? "정답" : "오답"));
        string text = "[내 체험 기록]\n" + result + "\n\n[무엇을 배우나요?]\n" + (info?.Summary ?? "학과 정보를 준비 중이에요.")
            + "\n\n[주요 과목]\n" + info?.Courses + "\n\n[졸업 후 진로]\n" + info?.Careers
            + "\n\n[도움이 되는 고교 과목]\n" + info?.HighSchool + "\n\n[이런 활동을 좋아한다면]\n" + info?.FitFor + "\n\n[출처]\n" + info?.Source;
        FitScroll(new Rect(card.x + 20, card.y + 75, card.width - 40, card.height - 95), text, ref scroll, 19);
    }

    static void DrawMajorInfoSection(Rect r, string heading, string text)
    {
        NovelUI.Card(r, Color.white, 16, NovelUI.Blush, 2);
        NovelUI.Label(new Rect(r.x + 18, r.y + 10, r.width - 36, 30), heading, NovelUI.Round, 20, NovelUI.DeepPink);
        NovelUI.Label(new Rect(r.x + 18, r.y + 44, r.width - 36, r.height - 52), text, NovelUI.Soft, 18, NovelUI.Berry);
    }
}
