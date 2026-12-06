using UnityEngine;
using UnitEye;

public partial class GameController
{
    enum GeneralClassPhase { None, Introduction, Stretching, Closing }
    GeneralClassPhase generalClassPhase;
    bool generalEducationCompleted, generalEducationWebcam;
    int generalClosingLine, generalPassedPoses;
    StretchPractice generalStretch;
    int signClassPage;
    bool GeneralEducationActive => generalClassPhase != GeneralClassPhase.None || (signEducationActive && !handProbeOpen);
    static readonly MiniGameTheme GeneralStretchTheme = new MiniGameTheme {
        Title = "교양 · 몸과 움직임", Place = "CampusExterior", Note = "공통 교양 수업 · 스트레칭 체험"
    };

    void BeginGeneralEducation()
    {
        CancelStoryDictation();
        novelAudio.StopVoice();
        skip = false;
        ResetEyeContactProgress();
        generalEducationWebcam = eyeContactTrackingEnabled;
        generalClassPhase = GeneralClassPhase.Introduction;
        generalClosingLine = generalPassedPoses = 0;
    }

    void StartGeneralStretch()
    {
        generalStretch = new StretchPractice(GeneralStretchTheme, 0);
        IGazeRecordingSource camera = gazeTracker != null ? gazeTracker.Provider as IGazeRecordingSource : null;
        generalStretch.ConfigureForStory(generalEducationWebcam, camera);
        generalClassPhase = GeneralClassPhase.Stretching;
        novelAudio.Play("Select");
    }

    void ResetGeneralEducation()
    {
        generalStretch?.Release();
        generalStretch = null;
        generalClassPhase = GeneralClassPhase.None;
        generalEducationCompleted = generalEducationWebcam = false;
        generalClosingLine = generalPassedPoses = 0;
    }

    void FinishGeneralEducation()
    {
        generalEducationCompleted = true;
        generalClassPhase = GeneralClassPhase.None;
        generalStretch?.Release();
        generalStretch = null;
        ResetEyeContactProgress();
        novelAudio.Play("Chapter");
        ShowToast("교양 체험 참여를 기록했어요");
    }

    void DrawGeneralEducation()
    {
        if (signEducationActive) { DrawSignClassCard(); return; }
        eyeContactFaceDrawn = false;
        eyeContactFaceFrame = -1;
        GUI.matrix = Canvas;
        Texture2D background = Load("CampusExterior");
        if (background != null) GUI.DrawTexture(new Rect(0, 0, 1280, 900), background, ScaleMode.ScaleAndCrop);
        NovelUI.Tint(new Color(.15f, .08f, .13f, .35f));
        if (generalClassPhase == GeneralClassPhase.Stretching)
        {
            NovelUI.Card(new Rect(60, 40, 1160, 830), new Color(.22f, .09f, .16f, .97f), 36, NovelUI.Pink, 2);
            NovelUI.Pill(100, 58, 44, "교양 수업", NovelUI.Mint, NovelUI.Berry, 20);
            NovelUI.Label(new Rect(290, 58, 800, 44), "몸과 움직임 · 서진호 교수", NovelUI.Round, 26, NovelUI.Cream);
            generalStretch.Render(NovelUI.MiniTitle, NovelUI.MiniBody, NovelUI.MiniButton);
            ObserveAnalyticsMini();
            if (generalStretch.Done && NovelUI.Button(new Rect(940, 790, 250, 50), "수업 마무리", true, 21))
            {
                generalPassedPoses = generalStretch.PassedPoses;
                generalStretch.Release();
                generalClassPhase = GeneralClassPhase.Closing;
                generalClosingLine = 0;
            }
            if (NovelUI.IconButton(new Rect(1228, 10, 44, 44), "IconSettings", null)) OpenMenu(Menu.Settings);
            return;
        }

        bool closing = generalClassPhase == GeneralClassPhase.Closing;
        NovelUI.Card(new Rect(110, 95, 1060, 700), NovelUI.Alpha(NovelUI.Cream, .98f), 34, NovelUI.Pink, 3);
        NovelUI.Pill(150, 125, 42, "공통 교양 · 몸과 움직임", NovelUI.Mint, NovelUI.Berry, 21);
        Texture2D portrait = Load("ProfessorSeoHappyTransparent");
        if (portrait != null) DrawPortraitInFrame(new Rect(145, 200, 350, 460), portrait, .48f, .39f);
        NovelUI.Label(new Rect(165, 670, 310, 42), "서진호 교수 · 체육학과", NovelUI.Round, 23, NovelUI.Berry, TextAnchor.MiddleCenter);
        NovelUI.Label(new Rect(535, 211, 570, 50), closing ? "오늘의 교양 수업을 마치며" : "중간고사 뒤, 함께 몸 풀기", NovelUI.Round, 30, NovelUI.Berry);
        string text;
        if (!closing)
            text = "전공 수업을 마친 뒤, 공통 교양 수업에 모였다.\n\n서진호 교수: 오래 앉아 공부했지? 오늘은 몸과 움직임 수업이다. 내가 먼저 시범을 보일 테니, 무리하지 말고 따라 해 보자.\n\n양팔 뻗기 · 옆구리 양쪽 · 가슴 열기를 차례로 경험해요.";
        else if (generalClosingLine == 0)
            text = generalPassedPoses == 4 ? "서진호 교수: 잘했다. 양쪽을 고르게 움직이고, 호흡도 기억해 둬. 오래 공부할수록 중간에 몸을 돌아보는 습관이 중요하다."
                : "서진호 교수: 수고했다. 오늘 잘 안 된 자세도 괜찮다. 무리하지 않는 범위에서 천천히 익혀 봐. 네 몸의 신호를 먼저 살펴보자.";
        else if (generalClosingLine == 1)
            text = "동기: 전공 수업만 듣다가 이렇게 같이 움직이니까 느낌이 다르네.\n\n나: 다음 수업 전에 잠깐 몸을 풀어 봐도 좋겠다.\n\n우리는 짐을 챙겨 다시 각자의 전공 수업으로 향했다.";
        else
            text = "교양 체험 참여를 기록했어요.\n\n몸과 움직임 · 기초 스트레칭\n담당 교수: 서진호 교수\n\n참여 기록은 학과 호감도·전공 성적과 별도로 남아요.";
        NovelUI.Label(new Rect(535, 285, 570, 285), text, NovelUI.Soft, 24, NovelUI.Berry, TextAnchor.UpperLeft);
        if (!closing)
            NovelUI.Pill(535, 603, 38, generalEducationWebcam ? "선택한 방식 · 웹캠으로 따라 하기" : "선택한 방식 · 마우스로 자세 만들기", NovelUI.Blush, NovelUI.Berry, 19);
        else NovelUI.Label(new Rect(535, 614, 570, 35), (generalClosingLine + 1) + " / 3", NovelUI.Soft, 20, NovelUI.Plum);
        if (NovelUI.Button(new Rect(660, 700, 390, 60), !closing ? "교양 수업 시작" : generalClosingLine < 2 ? "다음" : "전공 이야기로 돌아가기", true, 23))
        {
            if (!closing) StartGeneralStretch();
            else if (generalClosingLine < 2) generalClosingLine++;
            else FinishGeneralEducation();
        }
        if (NovelUI.IconButton(new Rect(1228, 10, 44, 44), "IconSettings", null)) OpenMenu(Menu.Settings);
    }

    void DrawSignClassCard()
    {
        GUI.matrix = Canvas;
        Texture2D background = Load("CampusExterior");
        if (background != null) GUI.DrawTexture(new Rect(0, 0, 1280, 900), background, ScaleMode.ScaleAndCrop);
        NovelUI.Tint(new Color(.15f, .08f, .13f, .35f));
        NovelUI.Card(new Rect(110, 95, 1060, 700), NovelUI.Alpha(NovelUI.Cream, .98f), 34, NovelUI.Pink, 3);
        NovelUI.Pill(155, 130, 42, "공통 교양 · 소통과 공감", NovelUI.Mint, NovelUI.Berry, 21);
        NovelUI.Label(new Rect(170, 215, 940, 60), signClassPage == 0 ? "손으로 만나는 새로운 소통" : "오늘의 교양 수업을 마치며", NovelUI.Round, 32, NovelUI.Berry);
        string text = signClassPage == 0
            ? "2장 수업을 마친 뒤, 동기들과 공통 교양 강의실에 모였다.\n\n교양 강사: 오늘은 손 모양으로 한글 자모를 표현하는 지문자를 만나 볼게요. 지문자는 수어의 일부이며, 수어에는 고유한 문법과 다양한 표현이 있어요.\n\n예시를 살펴보고 손 모양을 하나씩 따라 해 보세요. 빠르게 맞히기보다 새로운 소통 방식을 경험하는 시간이에요."
            : signClassPage == 1
            ? "교양 강사: 수고했어요. 잘 안 된 모양이 있어도 괜찮아요. 손의 방향과 손가락 모양을 주의 깊게 살펴본 경험이 중요해요.\n\n동기: 같은 손인데 모양을 정확히 전하려니 생각보다 어렵네.\n\n나: 상대방이 알아볼 수 있도록 표현하는 것도 소통의 한 부분이구나."
            : "소통과 공감 · 수어 지문자 체험을 마쳤어요.\n\n오늘의 배움: 지문자로 한글 자모를 표현하고, 상대방의 표현을 주의 깊게 살펴보기.\n\n이번 활동은 수어 입문 체험이며 전공 성적이나 호감도에 반영되지 않아요.\n\n우리는 다음 전공 수업을 들으러 강의실을 나섰다.";
        NovelUI.Label(new Rect(175, 305, 925, 310), text, NovelUI.Soft, 24, NovelUI.Berry, TextAnchor.UpperLeft);
        if (signClassPage == 0) NovelUI.Label(new Rect(175, 625, 920, 35), "웹캠으로 손을 따라 해요. 연결이 어려우면 안내를 확인하고 수업을 마칠 수 있어요.", NovelUI.Soft, 18, NovelUI.Plum);
        if (NovelUI.Button(new Rect(660, 700, 390, 60), signClassPage == 0 ? "수어 교양 체험 시작" : signClassPage == 1 ? "오늘의 배움 정리" : "3장 이야기로 돌아가기", true, 23))
        {
            if (signClassPage == 0)
            {
                if (!gazeUseIphone && (gazeObject != null || requestingCamera)) StopWebcamTracking();
                StartHandProbe();
            }
            else if (signClassPage == 1) signClassPage++;
            else
            {
                signEducationActive = false;
                signEducationCompleted = true;
                ResetEyeContactProgress();
                novelAudio.Play("Chapter");
                ShowToast("수어 교양 체험 참여를 기록했어요");
            }
        }
        if (NovelUI.IconButton(new Rect(1228, 10, 44, 44), "IconSettings", null)) OpenMenu(Menu.Settings);
    }
}
