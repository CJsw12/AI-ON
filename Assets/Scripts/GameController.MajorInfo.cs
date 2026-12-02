using UnityEngine;

// 학과 정보 카드: main courses, related licences, careers, helpful high-school subjects and who it suits
// (MajorInfo), with the official source and a QR code to its page. Opened from the experience-level step after
// picking a department and from the ending screen.
public partial class GameController
{
    bool majorInfoOpen;
    int majorInfoFaculty;
    Texture2D majorInfoQr;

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

        if (NovelUI.Button(new Rect(card.center.x - 130, card.yMax - 82, 260, 60), "닫기", true, 22)
            || Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            CloseMajorInfo();
    }

    static void DrawMajorInfoSection(Rect r, string heading, string text)
    {
        NovelUI.Card(r, Color.white, 16, NovelUI.Blush, 2);
        NovelUI.Label(new Rect(r.x + 18, r.y + 10, r.width - 36, 30), heading, NovelUI.Round, 20, NovelUI.DeepPink);
        NovelUI.Label(new Rect(r.x + 18, r.y + 44, r.width - 36, r.height - 52), text, NovelUI.Soft, 18, NovelUI.Berry);
    }
}
