using System.Collections;
using System.Reflection;
using UnitEye;
using UnityEngine;

public partial class GameController
{
    bool gazeTestOpen;
    bool gazeUseIphone;
    GameObject gazeObject;
    HomulerGaze gazeTracker;
    HomulerGazeCalibration gazeCalibration;
    int webcamSamplesThisSecond, webcamRate;
    float webcamRateSince;
    string gazeStatus = "웹캠 시작을 눌러 주세요.";
    long lastGazeSequence;
    float lastGazeAt;
    bool requestingCamera;
    Coroutine gazeCameraRequest;

    bool GazeCalibrationActive => gazeTestOpen && gazeCalibration != null && gazeCalibration.enabled;

    // EyeMU reads only the two eye crops, so looking down (eyelids cover the iris) and to the far sides is weak.
    // The ensemble adds ResNet-34's whole-face gaze direction, which keeps working there, at about twice the cost.
    // The screen fit's ray-to-screen feature needs ResNet-34's angles, so the gaze test always runs this model.
    const GazeBackbone WebcamModel = GazeBackbone.EyeMUPlusResNet34;

    // The regular gaze test keeps its two-step flow; story preparation uses only the screen fit.
    bool webcamBaseDone, webcamBaseRunning, webcamBaseSeenActive;

    void TickWebcamBaseCalibration()
    {
        if (!webcamBaseRunning) return;
        if (GazeCalibrationActive) { webcamBaseSeenActive = true; return; }
        if (!webcamBaseSeenActive) return;
        webcamBaseRunning = webcamBaseSeenActive = false;
        string message = gazeCalibration != null ? gazeCalibration.ReturnMessage ?? "" : "";
        webcamBaseDone = message.Length > 0 && !message.StartsWith("Cancelled") && !message.StartsWith("Calibration training failed");
        webcamFitStatus = eyeContactPreparationMode
            ? webcamBaseDone ? "웹캠 추적 준비가 끝났어요." : "웹캠 추적 준비에 실패했어요. 다시 해 주세요."
            : webcamBaseDone ? "1번 보정 완료 · 이제 2번 화면 맞춤을 해 주세요." : "1번 보정이 끝나지 않았어요. 다시 해 주세요.";
    }

    void OpenGazeTest()
    {
        gazeTestOpen = true;
        eyeContactPreparationMode = false;
        gazeUseIphone = PlayerPrefs.GetInt(EyeContactDevicePref, 0) == 1;
        gazeStatus = "웹캠 시작을 눌러 주세요.";
    }

    void CloseGazeTest()
    {
        CloseGazeLab();
        // A story gaze event borrowed this screen: keep the camera and the story's eye-contact session running.
        if (storyGazeSession && eyeContactSessionActive) { gazeTestOpen = false; return; }
        gazeTestOpen = false;
        eyeContactSessionActive = false;
        dodgeAfterCalibration = matchAfterCalibration = false;
        StopEyeMatchGame();
        StopWebcamTracking();
        StopIPhoneGaze();
    }

    void StopWebcamTracking()
    {
        if (!gazeUseIphone) CloseGazeLab();
        if (!gazeUseIphone) StopStarGame();
        if (gazeCameraRequest != null) StopCoroutine(gazeCameraRequest);
        gazeCameraRequest = null;
        requestingCamera = false;
        if (gazeObject != null) Destroy(gazeObject);
        gazeObject = null;
        gazeTracker = null;
        gazeCalibration = null;
        webcamBaseDone = webcamBaseRunning = webcamBaseSeenActive = false;
        CancelWebcamFit();
    }

    IEnumerator StartGazeCamera()
    {
        requestingCamera = true;
        gazeStatus = "카메라 권한 확인 중...";
        yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
        if (!gazeTestOpen && !photoCaptureOpen) { requestingCamera = false; yield break; }
        if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
        {
            gazeStatus = "카메라 권한이 없어요. Windows 카메라 권한을 확인해 주세요.";
            requestingCamera = false;
            yield break;
        }
        if (WebCamTexture.devices.Length == 0)
        {
            gazeStatus = "웹캠을 찾지 못했어요. 카메라 연결을 확인해 주세요.";
            requestingCamera = false;
            yield break;
        }
        GameObject prefab = Resources.Load<GameObject>("GazeTest/UnitEye");
        if (prefab == null)
        {
            gazeStatus = "시선 추적 리소스를 찾지 못했어요.";
            requestingCamera = false;
            yield break;
        }
        gazeObject = Instantiate(prefab);
        gazeObject.SetActive(false);
        gazeObject.transform.SetParent(transform, false);
        gazeTracker = gazeObject.GetComponent<HomulerGaze>();
        gazeCalibration = gazeObject.AddComponent<HomulerGazeCalibration>();
        gazeCalibration.enabled = false;
        gazeCalibration.autoAdvanceRounds = true;
        gazeCalibration.quickPresets = true;          // ~30 s; the 16-point screen fit refines it   // no click per round; returns by itself after training
        var field = typeof(HomulerGaze).GetField("_calibrationScript", BindingFlags.NonPublic | BindingFlags.Instance);
        if (gazeTracker == null || field == null)
        {
            Destroy(gazeObject);
            gazeObject = null;
            gazeTracker = null;
            gazeCalibration = null;
            gazeStatus = "시선 추적 초기화에 실패했어요.";
            requestingCamera = false;
            yield break;
        }
        field.SetValue(gazeTracker, gazeCalibration);
        if (gazeTracker.CSVLogger != null) gazeTracker.CSVLogger.enabled = false;
        gazeTracker.drawDot = false;
        gazeTracker.showEyes = false;
        gazeTracker.showGazeUI = false;
        gazeTracker.showFaceMesh = false;
        // Drift correction learns from things the player certainly looked at (the star game reports each star).
        // Click anchors stay off: menu clicks here are often made without looking at the button.
        gazeTracker.onlineDriftCorrection = true;
        gazeTracker.clickAnchors = false;
        // A long half-closure while looking down is not a blink; the fit layer holds the pointer for real blinks.
        gazeTracker.maxBlinkHoldSeconds = BlinkMaxSeconds;
        lastGazeSequence = 0;
        lastGazeAt = -100;
        // Sync readback stalls the main thread on the GPU every camera frame (ResNet34 + EyeMU), which shows as
        // stutter. Async readback publishes one camera frame later but keeps the game smooth. Must be set before
        // Start builds the provider.
        typeof(HomulerGaze).GetField("_asyncGpuReadback", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(gazeTracker, true);
        gazeObject.SetActive(true);
        gazeStatus = "웹캠을 준비하고 있어요...";
        requestingCamera = false;
        webcamRate = webcamSamplesThisSecond = 0;
        webcamRateSince = Time.unscaledTime;
        yield return null;   // HomulerGaze.Start builds the provider first
        // Taking the player's photo needs only the face mesh, so it runs the lightest gaze model.
        GazeBackbone backbone = gazeTestOpen ? WebcamModel : GazeBackbone.EyeMU;
        if (gazeTracker != null && gazeTracker.GazeBackbone != backbone) gazeTracker.SetBackbone(backbone);
        if (gazeTestOpen && !webcamFitting) TryLoadWebcamHeadEyeCalibration();
    }


    void UpdateGazeTest()
    {
        UpdateIPhoneGaze();
        UpdateWebcamGaze();
        TickStarGame();
        TickDodgeGame();
        TickEyeMatchGame();
        TraceIPhoneGaze();
        UpdateEyeContactTracking();
        TickGazeLab();
    }

    void UpdateWebcamGaze()
    {
        if (gazeUseIphone) return;
        if ((!gazeTestOpen && !eyeContactSessionActive) || gazeTracker == null) return;
        if (!gazeTracker.enabled) { gazeStatus = "추적 시작에 실패했어요. Unity Console을 확인해 주세요."; return; }
        if (!GazeCalibrationActive && gazeTracker.Provider != null) gazeTracker.Provider.SetRendering(false);
        if (gazeTracker.GazeSampleSequence != lastGazeSequence)
        {
            webcamSamplesThisSecond += (int)(gazeTracker.GazeSampleSequence - lastGazeSequence);
            lastGazeSequence = gazeTracker.GazeSampleSequence;
            lastGazeAt = Time.unscaledTime;
            if (!GazeCalibrationActive && gazeTracker.Provider != null) OnWebcamSample();
        }
        TickWebcamBaseCalibration();
        TickWebcamFit();
        TickWebcamRecording();
        Vector2 rawGaze = WebcamRawCanvasGaze;
        if (!WebcamFitOnlyGaze || IsFiniteWebcamPoint(rawGaze))
            webcamRawShown = webcamRawHold.Filter(rawGaze, Time.unscaledTime);
        else
            webcamRawHold.Reset();
        if (Time.unscaledTime - webcamRateSince >= 1f)
        {
            webcamRate = webcamSamplesThisSecond;
            webcamSamplesThisSecond = 0;
            webcamRateSince = Time.unscaledTime;
        }
        gazeStatus = !gazeTracker.IsUserPresent ? "얼굴이 보이도록 웹캠을 바라봐 주세요. 카메라 연결도 확인해 주세요." :
            Time.unscaledTime - lastGazeAt > 2f ? "시선 데이터를 기다리고 있어요." : "얼굴 인식 중 · 보정 후 시선 위치를 확인하세요.";
    }

    void DrawGazeTest()
    {
        if (gazeLabOpen) { DrawGazeLab(); return; }
        if (GazeCalibrationActive)
        {
            GUI.matrix = Matrix4x4.identity;
            return;
        }
        if (gazeUseIphone && iphoneCalibrating)
        {
            DrawIPhoneCalibrationScreen();
            return;
        }
        if (gazeUseIphone && iphoneVerticalDiagnostic)
        {
            DrawIPhoneVerticalDiagnostic();
            return;
        }
        if (!gazeUseIphone && webcamFitting)
        {
            DrawWebcamFitScreen();   // sets its own matrix
            return;
        }
        if (!gazeUseIphone && webcamRecording)
        {
            DrawWebcamRecordScreen();   // sets its own matrix
            return;
        }
        GUI.matrix = Canvas;
        NovelUI.Fill(new Rect(0, 0, 1280, 900), NovelUI.Cream, 0);
        if (StarScreenOpen)
        {
            DrawStarGame();   // has its own buttons
            return;
        }
        if (MatchScreenOpen)
        {
            DrawEyeMatchGame();   // has its own buttons
            return;
        }
        if (DodgeScreenOpen)
        {
            DrawDodgeGame();   // has its own buttons
            return;
        }
        NovelUI.Label(new Rect(0, 18, 1280, 55), eyeContactPreparationMode ? "시선 추적 준비 (선택)" : "시선 추적 테스트", NovelUI.Round, 32, NovelUI.Berry, TextAnchor.MiddleCenter);
        if (!eyeContactPreparationMode && NovelUI.Button(new Rect(1010, 26, 230, 42), "움직이는 공 · 로그", false, 18)) OpenGazeLab();
        bool chooseIphone = gazeUseIphone;
        if (NovelUI.Button(new Rect(390, 91, 230, 48), "노트북 웹캠", !gazeUseIphone, 19)) chooseIphone = false;
        if (NovelUI.Button(new Rect(660, 91, 230, 48), "iPhone 추적", gazeUseIphone, 19)) chooseIphone = true;
        if (chooseIphone != gazeUseIphone)
        {
            if (chooseIphone) StopWebcamTracking();
            else StopIPhoneGaze();
            gazeUseIphone = chooseIphone;
            PlayerPrefs.SetInt(EyeContactDevicePref, gazeUseIphone ? 1 : 0);
            PlayerPrefs.Save();
        }
        if (gazeUseIphone)
        {
            DrawIPhoneGazePanel();
        }
        else
        {
            NovelUI.Label(new Rect(50, 146, 1180, 38), gazeStatus, NovelUI.Soft, 21, NovelUI.Plum, TextAnchor.MiddleCenter, FontStyle.Bold);
            const string webcamInstruction = "시선 보정은 자세를 몇 번 바꿔 가며 고개와 눈으로 점을 보는 방식이에요(약 1분).";
            NovelUI.Label(new Rect(50, 184, 1180, 42), webcamInstruction, NovelUI.Soft, 17, NovelUI.Berry, TextAnchor.MiddleCenter);
            if (gazeTracker == null)
            {
                GUI.enabled = !requestingCamera;
                string startLabel = HasSavedWebcamCalibration ? "웹캠 시작 (저장된 보정 적용)" : "웹캠 시작";
                if (NovelUI.Button(new Rect(440, 245, 400, 62), startLabel, true, 24)) gazeCameraRequest = StartCoroutine(StartGazeCamera());
                GUI.enabled = true;
            }
            else
            {
                bool tracking = gazeTracker.IsUserPresent && Time.unscaledTime - lastGazeAt < 2f;
                GUI.enabled = tracking;
                // One calibration across several postures (GameController.WebcamFit); UnitEye's own calibration is not used.
                // Head + eyes across postures (HeadEyePointer, with the head position term) and an accuracy readout.
                string fitButtonLabel = webcamFitted ? "시선 보정 다시" : "시선 보정 (고개+눈 · 약 1분)";
                if (NovelUI.Button(new Rect(440, 238, 400, 58), fitButtonLabel, !webcamFitted, 22)) BeginWebcamFit();
                if (HasSavedWebcamCalibration)
                {
                    bool prevEnabled = GUI.enabled;
                    GUI.enabled = true;
                    if (NovelUI.Button(new Rect(860, 244, 170, 46), "저장 지우기", false, 18)) ClearSavedWebcamCalibration();
                    GUI.enabled = prevEnabled;
                }
                string fitPrompt = eyeContactPreparationMode
                    ? "시선 보정을 마치면 시선 추적 준비가 끝나요."
                    : "시선 보정을 하면 시선 게임을 할 수 있어요.";
                NovelUI.Label(new Rect(140, 304, 1000, 54), webcamFitted || webcamFitStatus.Length > 0 ? webcamFitStatus
                    : fitPrompt, NovelUI.Soft, 16,
                    webcamFitted ? NovelUI.Mint : NovelUI.Plum, TextAnchor.MiddleCenter, webcamFitted ? FontStyle.Bold : FontStyle.Normal);
                GUI.enabled = tracking && webcamFitted;
                if (NovelUI.Button(new Rect(140, 380, 320, 58), "시선 별잡기", webcamFitted, 23)) StartStarGame();
                if (NovelUI.Button(new Rect(480, 380, 320, 58), "눈빛 피하기", webcamFitted, 23)) StartGazeDodge();
                if (NovelUI.Button(new Rect(820, 380, 320, 58), "눈빛 맞추기", webcamFitted, 23)) StartGazeEyeMatch();
                // The accuracy check scores whichever pointer is active (head+eye or the research eye-only fit).
                if (!eyeContactPreparationMode && NovelUI.Button(new Rect(230, 452, 400, 52), "정확도 검사 (자세 바꿔서)", false, 20)) BeginWebcamCheck();
                GUI.enabled = tracking;
                if (!eyeContactPreparationMode && Debug.isDebugBuild && NovelUI.Button(new Rect(650, 452, 400, 52), "자세별 기록 (연구용)", false, 20)) BeginWebcamRecording();                GUI.enabled = true;

                string speed = webcamRate > 0 ? $"정밀 모델 · 초당 {webcamRate}번 측정 · 지연 {Mathf.RoundToInt(gazeTracker.MeasuredLatencySeconds * 1000f)}ms" : "측정 속도 확인 중";
                string advice = webcamRate > 0 && webcamRate < 12 ? " · 느리면 다른 프로그램을 닫아 보세요" : "";
                NovelUI.Label(new Rect(140, 582, 1000, 28), $"{speed}{advice}", NovelUI.Soft, 15, NovelUI.Plum, TextAnchor.MiddleCenter);

                if (tracking && lastGazeSequence > 0 && (!webcamFitted || webcamMarkerValid) &&
                    (!eyeContactPreparationMode || webcamFitted || IsFiniteWebcamPoint(WebcamRawCanvasGaze)))
                {
                    Vector2 point = WebcamCanvasGaze;
                    if (point.x >= 0 && point.x <= 1280 && point.y >= 0 && point.y <= 900)
                        NovelUI.Fill(new Rect(point.x - 14, point.y - 14, 28, 28), NovelUI.DeepPink, 14);
                }
            }
        }
        if (dodgeAfterCalibration)
        {
            NovelUI.Card(new Rect(250, 836, 590, 44), NovelUI.Alpha(Color.white, .92f), 22, NovelUI.Alpha(NovelUI.DeepPink, .4f));
            string waitMessage = gazeUseIphone ? "화면 보정이 끝나면 눈빛 피하기가 바로 시작돼요"
                : HasSavedWebcamCalibration ? "웹캠을 시작하면 저장된 보정으로 눈빛 피하기가 바로 시작돼요"
                : "1·2번 보정이 끝나면 눈빛 피하기가 바로 시작돼요";
            NovelUI.Label(new Rect(250, 836, 590, 44), waitMessage, NovelUI.Round, 19, NovelUI.DeepPink, TextAnchor.MiddleCenter);
        }
        if (eyeContactPreparationMode)
        {
            NovelUI.Label(new Rect(390, 777, 500, 34), "카메라 없이도 스토리와 전공 미니게임을 즐길 수 있어요.", NovelUI.Soft, 17, NovelUI.Plum, TextAnchor.MiddleCenter);
            if (NovelUI.Button(new Rect(440, 820, 400, 52), "시선 추적 없이 계속", true, 22))
            {
                ContinueWithoutEyeTracking();
                return;
            }
        }
        if (NovelUI.Button(new Rect(40, 820, 180, 52), eyeContactPreparationMode ? "준비 취소" : "돌아가기", false, 21))
        {
            if (eyeContactPreparationMode) CancelEyeContactPreparation();
            else CloseGazeTest();
        }
    }
}
