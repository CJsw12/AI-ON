using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// 결과지 QR: the player's results as plain text inside a QR code, so a phone camera shows (and can copy or share)
// them with no server or internet. Opened from the fit report and from the 학과 맛보기 result screen.
public partial class GameController
{
    bool resultQrOpen;
    string resultQrTitle, resultQrText;
    Texture2D resultQrTexture;
    const int ResultQrMaxBytes = 900;   // keeps the code coarse enough to scan off a screen

    void OpenResultQr(string title, string text)
    {
        CloseResultQrTexture();
        resultQrTitle = title;
        resultQrText = FitQrText(text);
        resultQrTexture = MakeQr(resultQrText, QRCoder.QRCodeGenerator.ECCLevel.L);
        if (resultQrTexture == null) { ShowToast("결과지 QR을 만들지 못했어요"); return; }
        novelAudio.Play("Select");
        resultQrOpen = true;
    }

    void CloseResultQrTexture()
    {
        if (resultQrTexture != null) { Destroy(resultQrTexture); resultQrTexture = null; }
    }

    /// <summary>Drops whole lines from the end (keeping the first and last) until the UTF-8 text fits the QR budget.</summary>
    static string FitQrText(string text)
    {
        var lines = new List<string>(text.Split('\n'));
        while (lines.Count > 2 && Encoding.UTF8.GetByteCount(string.Join("\n", lines)) > ResultQrMaxBytes) lines.RemoveAt(lines.Count - 2);
        string joined = string.Join("\n", lines);
        while (Encoding.UTF8.GetByteCount(joined) > ResultQrMaxBytes) joined = joined.Substring(0, joined.Length - 1);
        return joined;
    }

    static string Clip(string text, int max) => string.IsNullOrEmpty(text) || text.Length <= max ? text ?? "" : text.Substring(0, max - 1) + "…";

    /// <summary>The fit report as a short result sheet.</summary>
    string FitResultText(MajorFitReport r)
    {
        var b = new StringBuilder();
        b.Append("[두근두근 캠퍼스 학과 체험 결과]\n");
        b.Append(DateTime.Now.ToString("yyyy-MM-dd")).Append('\n');
        b.Append("체험 학과: ").Append(r.Major).Append('\n');
        b.Append("이 과와의 궁합: ").Append(r.Level).Append('\n');
        b.Append("나의 공부 스타일: ").Append(r.Style).Append('\n');
        if (r.QuizTotal > 0) b.Append("전공 문제: ").Append(r.QuizTotal).Append("개 중 ").Append(r.QuizCorrect).Append("개 정답\n");
        if (r.Recommendations != null && r.Recommendations.Length >= 2)
            b.Append(r.LevelIndex == 2 ? "비슷한 학과: " : "추천 학과: ").Append(r.Recommendations[0]).Append(", ").Append(r.Recommendations[1]).Append('\n');
        if (r.Study != null)
            for (int i = 0; i < r.Study.Length && i < 2; i++) b.Append("복습: ").Append(Clip(r.Study[i], 48)).Append('\n');
        if (MajorInfo.TryGet(r.Major, out MajorInfo.Entry info) && !string.IsNullOrEmpty(info.Url)) b.Append("학과 정보: ").Append(info.Url);
        else b.Append("학과 정보: 커리어넷에서 학과 이름을 검색해 보세요");
        return b.ToString();
    }

    void DrawResultQr()
    {
        Dreamy(.6f);
        Rect card = new Rect(120, 50, 1040, 800);
        NovelUI.Card(card, NovelUI.Alpha(NovelUI.Cream, .97f), 30, NovelUI.Pink);
        NovelUI.Label(new Rect(card.x, card.y + 22, card.width, 46), resultQrTitle, NovelUI.Round, 32, NovelUI.Berry, TextAnchor.MiddleCenter);
        NovelUI.Label(new Rect(card.x, card.y + 70, card.width, 30), "휴대폰 카메라로 찍으면 결과가 글로 보여요. 복사하거나 메모에 저장해 두세요.", NovelUI.Soft, 18, NovelUI.Plum, TextAnchor.MiddleCenter, FontStyle.Bold);

        Rect text = new Rect(card.x + 50, card.y + 120, 520, 560);
        NovelUI.Card(text, Color.white, 18, NovelUI.Blush, 2);
        NovelUI.Label(new Rect(text.x + 22, text.y + 18, text.width - 44, text.height - 36), resultQrText, NovelUI.Soft, 18, NovelUI.Berry);

        Rect qr = new Rect(card.xMax - 470, card.y + 120, 420, 420);
        NovelUI.Fill(qr, Color.white, 10);
        if (resultQrTexture != null) GUI.DrawTexture(new Rect(qr.x + 14, qr.y + 14, qr.width - 28, qr.height - 28), resultQrTexture, ScaleMode.ScaleToFit, false);
        NovelUI.Label(new Rect(qr.x, qr.yMax + 14, qr.width, 60), "인터넷 연결 없이도 읽혀요.\n개인 정보(이름·연락처)는 담지 않아요.", NovelUI.Soft, 16, NovelUI.Plum, TextAnchor.UpperCenter);

        if (NovelUI.Button(new Rect(card.center.x - 130, card.yMax - 90, 260, 60), "닫기", true, 22)
            || Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
        {
            novelAudio.Play("Back");
            resultQrOpen = false;
            CloseResultQrTexture();
        }
    }
}
