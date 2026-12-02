using System;
using System.Threading.Tasks;
using UnityEngine;

public partial class GameController
{
    FitRun fitRun = new FitRun();
    MajorFitReport fitReport;
    bool fitReportOpen, fitReportFromGallery, fitGameSkipped;
    Task<AiProfessor.Result> fitCommentPending;
    Vector2 fitStudyScroll, fitReasonsScroll, fitStyleScroll;
    float fitLineStartedAt;
    bool fitLineComplete, fitSummary, fitSceneActive;
    string[] fitLines;
    int fitLineIndex, fitCommentStart;
    [Serializable] class FitSave { public long Ticks; public FitRun Run; }
    static string FitReportKey(int index) { return "AION.FitReport." + index; }
    static string FitSaveKey(int slot) { return "AION.FitRun." + slot; }
    void ResetFitRun() { fitRun = new FitRun(); fitReport = null; fitReportOpen = fitReportFromGallery = fitGameSkipped = false; fitCommentPending = null; }
    void SaveFitRun(int slot, GameSave.Data data)
    {
        if(data == null) return;
        PlayerPrefs.SetString(FitSaveKey(slot), JsonUtility.ToJson(new FitSave { Ticks = data.SavedAt.Ticks, Run = fitRun }));
        PlayerPrefs.Save();
    }
    void LoadFitRun(int slot, GameSave.Data data)
    {
        try { var save = JsonUtility.FromJson<FitSave>(PlayerPrefs.GetString(FitSaveKey(slot), "")); if(save != null && save.Ticks == data.SavedAt.Ticks && save.Run != null) fitRun = save.Run; }
        catch (Exception) { fitRun = new FitRun(); }
    }
    void OpenFitReport()
    {
        bool[] played = new bool[Stories.All.Length];
        for(int j=0;j<played.Length;j++) played[j] = EndingBook.Count(j,0)+EndingBook.Count(j,1)>0;
        fitReport = MajorFitReport.Build(fitRun, MajorFitData.Find(S.Name), affection, questions, teamwork, interest, solo, played, professor);
        fitReport.Faculty = faculty; fitReport.Professor = professor;
        fitReportOpen = true; fitReportFromGallery = false; StartFitPresentation(false);
        PlayerPrefs.SetString(FitReportKey(faculty), JsonUtility.ToJson(fitReport)); PlayerPrefs.Save();
        if(aiMode && AiProfessor.Supported)
        {
            string[] choices = MajorFitReport.Comments(fitReport.LevelIndex, fitReport.StyleIndex, professor);
            fitCommentPending = AiProfessor.Ask("다음 문구 중 하나의 번호만 ASCII 숫자로 답하세요. 새 문구를 만들지 마세요.", "1. " + choices[0] + "\n2. " + choices[1]);
        }
    }
    void OpenSavedFitReport(int index)
    {
        try { fitReport = JsonUtility.FromJson<MajorFitReport>(PlayerPrefs.GetString(FitReportKey(index), "")); } catch(Exception) { fitReport = null; }
        if(fitReport == null || fitReport.Recommendations == null || fitReport.Recommendations.Length < 2) { ShowToast("저장된 리포트를 읽을 수 없어요"); return; }
        // 예전 저장에는 학과·교수 필드가 없으므로 도감에서 고른 학과와 기본 교수 0을 쓴다.
        fitReport.Faculty = index;
        fitReport.Professor = Mathf.Clamp(fitReport.Professor, 0, Stories.All[index].Professors.Length - 1);
        fitReportOpen = true; fitReportFromGallery = true; fitCommentPending = null; StartFitPresentation(true); menu = Menu.None;
    }
    void StartFitPresentation(bool summary)
    {
        fitStudyScroll = fitReasonsScroll = fitStyleScroll = Vector2.zero;
        fitSummary = summary; fitLineIndex = 0; fitLineStartedAt = Time.unscaledTime; fitLineComplete = false;
        fitLines = MajorFitReport.ConsultationLines(fitReport, out fitCommentStart);
        novelAudio.StopVoice();
    }
    void PollFitComment()
    {
        if(fitCommentPending == null || !fitCommentPending.IsCompleted) return;
        var pending = fitCommentPending; fitCommentPending = null;
        if(pending.IsCanceled || pending.IsFaulted || pending.Result.Error != null) return;
        string comment = MajorFitReport.PickComment(fitReport.LevelIndex, fitReport.StyleIndex, fitReport.Professor, fitReport.Major, pending.Result.Text);
        if (!fitSummary && fitLineIndex >= fitCommentStart) return;
        fitReport.Comment = comment;
        fitLines = MajorFitReport.ConsultationLines(fitReport, out fitCommentStart);
        PlayerPrefs.SetString(FitReportKey(fitReport.Faculty), JsonUtility.ToJson(fitReport)); PlayerPrefs.Save();
    }
    void FitText(Rect area, string text, int size = 19)
    {
        NovelUI.Label(area, text ?? "", NovelUI.Soft, size, NovelUI.Berry, TextAnchor.UpperLeft, FontStyle.Bold);
    }
    void FitScroll(Rect area, string text, ref Vector2 scroll, int size = 17)
    {
        float width = area.width - 24;
        float height = Mathf.Max(area.height, NovelUI.Height(text, NovelUI.Soft, size, width) + 8);
        scroll = GUI.BeginScrollView(area, scroll, new Rect(0, 0, width, height));
        FitText(new Rect(0, 0, width, height), text, size);
        GUI.EndScrollView();
    }
    void DrawFitReport()
    {
        PollFitComment();
        if (!fitSummary) { DrawFitConsultation(); return; }
        GUI.matrix = Canvas;
        NovelUI.Fill(new Rect(0,0,1280,900), NovelUI.Cream, 0);
        NovelUI.Label(new Rect(80,20,1120,55), fitReport.Major + " · 학과 궁합 리포트", NovelUI.Round, 30, NovelUI.Berry, TextAnchor.MiddleCenter);
        Rect a=new Rect(70,95,550,225), b=new Rect(660,95,550,225), c=new Rect(70,335,550,235), d=new Rect(660,335,550,235);
        NovelUI.Card(a,Color.white,24,NovelUI.Pink); NovelUI.Card(b,Color.white,24,NovelUI.Pink); NovelUI.Card(c,Color.white,24,NovelUI.Pink); NovelUI.Card(d,Color.white,24,NovelUI.Pink);
        FitText(new Rect(a.x+20,a.y+12,510,36),"이 과와의 궁합 · " + fitReport.Level,22);
        FitScroll(new Rect(a.x+20,a.y+54,510,154),String.Join("\n",fitReport.Reasons),ref fitReasonsScroll,19);
        FitText(new Rect(b.x+20,b.y+12,510,36),"나의 공부 스타일 · " + fitReport.Style,22);
        FitScroll(new Rect(b.x+20,b.y+56,510,150),fitReport.StyleTip,ref fitStyleScroll,19);
        FitText(new Rect(c.x+20,c.y+12,510,36),"더 공부하면 좋은 것",22);
        FitScroll(new Rect(c.x+20,c.y+52,510,166),"• " + String.Join("\n• ",fitReport.Study),ref fitStudyScroll,19);
        FitText(new Rect(d.x+20,d.y+12,510,36),fitReport.LevelIndex==2?"비슷한 학과":"이런 학과는 어때요?",22);
        for(int j=0;j<2;j++) if(NovelUI.Button(new Rect(d.x+25,d.y+58+j*70,500,58),fitReport.Recommendations[j],false,19)) { string name=fitReport.Recommendations[j]; int index=Array.FindIndex(Stories.All, story => story.Name==name); if(index>=0) { ResetRun(); faculty=index; titleCollege=Stories.CollegeOf(index); entryStep=1; menu=Menu.None; } return; }
        FitText(new Rect(100,635,1080,70),"게임 속 선택으로 본 참고용이에요. 실제 진로는 학과 설명회·교수님·선배와 꼭 이야기해 보세요.",19);
        if(NovelUI.Button(new Rect(70,780,250,58),"다시 듣기",false,21)) { StartFitPresentation(false); }
        if(NovelUI.Button(new Rect(365,780,250,58),"결과지 QR",false,21)) { OpenResultQr(fitReport.Major + " · 체험 결과지", FitResultText(fitReport)); return; }
        if(NovelUI.Button(new Rect(660,780,250,58),"엔딩 도감",false,21)) { fitReportOpen=false; fitCommentPending=null; if(!fitReportFromGallery) { galleryFaculty=fitReport.Faculty; galleryCollege=Stories.CollegeOf(fitReport.Faculty); galleryProfessor=fitReport.Professor; } menu=Menu.Gallery; menuAt=Time.unscaledTime; }
        if(NovelUI.Button(new Rect(955,780,250,58),"타이틀",true,21)) { ResetRun(); menu=Menu.None; }
    }
    void DrawFitConsultation()
    {
        int oldFaculty = faculty, oldProfessor = professor, oldScene = scene, oldStage = choiceStage, oldLine = dialogueIndex;
        bool oldResult = showResult;
        faculty = fitReport.Faculty; professor = fitReport.Professor; scene = 7; choiceStage = dialogueIndex = 0; showResult = true; fitSceneActive = true;
        try
        {
            DrawScene(); GUI.matrix = Canvas;
            string line = fitLines[fitLineIndex];
            int shown = fitLineComplete ? line.Length : Mathf.Clamp(Mathf.FloorToInt((Time.unscaledTime-fitLineStartedAt)*GameSettings.LettersPerSecond),0,line.Length);
            Rect box = DrawDialogueBox(ProfessorName, line, line.Substring(0,shown), false, false, false);
            if (shown == line.Length) NovelUI.Heart(new Rect(box.xMax-58,box.yMax-46,28,28),NovelUI.DeepPink);
            bool pressed = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Space || Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            if (GUI.Button(box, GUIContent.none, GUIStyle.none) || pressed)
            {
                if (pressed) Event.current.Use();
                if (shown < line.Length) fitLineComplete = true;
                else if (++fitLineIndex >= fitLines.Length) { fitSummary = true; novelAudio.StopVoice(); }
                else
                {
                    fitLineComplete = false; fitLineStartedAt = Time.unscaledTime;
                    if (fitLineIndex == fitCommentStart) novelAudio.Speak(ProfessorVoice.Clips(S.Professors[professor].Voice, fitReport.Comment));
                }
            }
        }
        finally { fitSceneActive = false; faculty = oldFaculty; professor = oldProfessor; scene = oldScene; choiceStage = oldStage; dialogueIndex = oldLine; showResult = oldResult; }
    }
}
