using UnityEngine;

// Physics lab minigames (3 distinct interactive modes selected by MiniGameTheme.ImpactVariant):
//   0: Cushion design calculation puzzle (Favg = mv^2 / 2d)
//   1: Real-time lens braking with live Force-Time (F-t) oscilloscope graph (J = integral F dt)
//   2: Festival ramp launch & Work-Energy balance showcase (K = 1/2 mv^2 = W = Favg * d)
public class ImpactLab : MiniGame
{
    sealed class CushionRound
    {
        public readonly string Setup;
        public readonly float Mass, Speed, StopDistance, SafeForce;
        public readonly float[] Pads;

        public CushionRound(string setup, float mass, float speed, float stopDistance, float safeForce)
        {
            Setup = setup; Mass = mass; Speed = speed; StopDistance = stopDistance; SafeForce = safeForce;
            Pads = new[] { .5f, 1f, 1.5f };
        }
    }

    sealed class BrakeRound
    {
        public readonly string Setup;
        public readonly float Mass, Speed, StopDistance, SafeForce, RampUp, RampDown;

        public BrakeRound(string setup, float mass, float speed, float stopDistance, float safeForce)
        {
            Setup = setup; Mass = mass; Speed = speed; StopDistance = stopDistance; SafeForce = safeForce;
            RampUp = safeForce * 0.88f;
            RampDown = safeForce * 1.45f;
        }
    }

    sealed class LaunchRound
    {
        public readonly string Setup;
        public readonly float Mass, StopDistance, SafeForce, MinEnergy;
        public readonly float[] Pads;

        public LaunchRound(string setup, float mass, float stopDistance, float safeForce, float minEnergy, float[] pads)
        {
            Setup = setup; Mass = mass; StopDistance = stopDistance; SafeForce = safeForce;
            MinEnergy = minEnergy; Pads = pads;
        }
    }

    enum State { Instructions, Active, Traveling, Feedback, Completed }

    // Mode 0: Cushion Design rounds
    static readonly CushionRound CushionTutorial = new CushionRound("입문 실험 · 기본 카트", 1, 4, 1.2f, 16);
    static readonly CushionRound[] BeginnerCushionRounds = {
        new CushionRound("실험 1 · 빈 카트", 1, 4, .8f, 16),
        new CushionRound("실험 2 · 장비 상자", 2, 4, 1.2f, 16),
        new CushionRound("실험 3 · 축제 준비", 2, 4, 1.5f, 12)
    };
    static readonly CushionRound[] ExperiencedCushionRounds = {
        new CushionRound("실험 1 · 빈 카트", 2, 4, .8f, 32),
        new CushionRound("실험 2 · 장비 상자", 3, 4, 1.2f, 24),
        new CushionRound("실험 3 · 축제 준비", 3, 4, 1.5f, 16)
    };

    // Mode 1: Real-Time Lens Braking rounds (balanced tension with brief grace & start ready)
    const float BrakeReadySeconds = 0.65f;
    static readonly BrakeRound BrakeTutorial = new BrakeRound("연습 · 기본 렌즈 카트", 4f, 2.3f, 6.0f, 5.1f);
    static readonly BrakeRound[] BeginnerBrakeRounds = {
        new BrakeRound("실험 1 · 표준 렌즈 상자", 4f, 2.65f, 6.0f, 5.8f),
        new BrakeRound("실험 2 · 무거운 광학 벤치", 6f, 2.5f, 5.9f, 7.5f),
        new BrakeRound("실험 3 · 빠른 렌즈 카트", 5f, 2.85f, 6.2f, 7.9f)
    };
    static readonly BrakeRound[] ExperiencedBrakeRounds = {
        new BrakeRound("광학 조 1 · 표준 렌즈 상자", 5f, 2.8f, 6.0f, 7.0f),
        new BrakeRound("광학 조 2 · 중량 프리즘 함", 7f, 2.6f, 6.0f, 8.5f),
        new BrakeRound("광학 조 3 · 정밀 렌즈 고속 시험", 6f, 3.05f, 6.4f, 9.2f)
    };

    // Mode 2: Festival Ramp Launch & Work-Energy Balance rounds
    const float GaugeMinSpeed = 1.5f, GaugeMaxSpeed = 5.5f, GaugePeriod = 2.6f;
    static readonly LaunchRound LaunchTutorial = new LaunchRound("연습 · 리허설 카트", 2f, 1.4f, 18f, 9f, new[] { .8f, 1.2f, 1.6f });
    static readonly LaunchRound[] BeginnerLaunchRounds = {
        new LaunchRound("시연 1 · 무대 첫 인사", 2f, 1.3f, 18f, 9f, new[] { .8f, 1.2f, 1.6f }),
        new LaunchRound("시연 2 · 중앙 장비 시범", 3f, 1.1f, 24f, 12f, new[] { .6f, 1.0f, 1.4f }),
        new LaunchRound("시연 3 · 축제 피날레", 4f, 1.6f, 25f, 18f, new[] { .8f, 1.2f, 1.6f })
    };
    static readonly LaunchRound[] ExperiencedLaunchRounds = {
        new LaunchRound("본 무대 1 · 재현성 검증", 2f, 1.3f, 16f, 10f, new[] { .8f, 1.2f, 1.6f }),
        new LaunchRound("본 무대 2 · 중량 카트 시연", 3f, 1.1f, 22f, 13.5f, new[] { .6f, 1.0f, 1.4f }),
        new LaunchRound("본 무대 3 · 최종 에너지 시연", 4f, 1.6f, 22f, 20f, new[] { .8f, 1.2f, 1.6f })
    };

    static readonly string[][] DefaultReplies = {
        new[] { "카트가 안전 구간을 벗어났습니다. 운동량과 stopping distance를 다시 보세요.", "절반은 안전하게 멈췄습니다. momentum이 바뀌는 시간을 생각해 보세요.", "훌륭합니다. 운동량 변화와 average force를 정확히 읽었습니다." },
        new[] { "카트가 아슬아슬했어요. 쿠션 길이에 따라 충격이 어떻게 달라지는지 다시 볼까요?", "세 번 중 일부는 성공! 다음엔 속도와 질량도 같이 살펴봐요.", "멋진 시연이었어요! 힘을 낮추는 방법을 잘 찾았네요." }
    };

    readonly int variant;
    readonly bool experienced, practice;
    readonly CushionRound[] cushionRounds;
    readonly BrakeRound[] brakeRounds;
    readonly LaunchRound[] launchRounds;
    readonly int[] padOrder = { 0, 1, 2 };

    State state = State.Instructions;
    bool tutorial = true, lastOk;
    int roundIndex, passed, selectedPad = -1;
    float stateAt, averageForce;
    string feedback = "";

    // Mode 1 (Braking) live simulation state (no per-frame allocations)
    float brakePos, brakeVel, brakeForce, brakePeak, brakeImpulse, brakeOverload, brakeReadyUntil, brakeLastTick, brakeSampleTimer;
    bool mouseBraking, keyBraking, toggleBraking;
    PhysicsBrakeOutcome brakeOutcome;
    readonly float[] forceHistory = new float[120];
    int forceHistoryCount;
    string cachedBrakeSpec = "", cachedBrakeTelem = "";
    float cachedBrakeTelemAt = -1f;
    State cachedBrakeTelemState;
    float BrakeOverloadGrace => experienced ? 0.15f : 0.22f;

    // Mode 2 (Energy Launch) state
    float launchStartAt, launchedSpeed, launchedEnergy;
    PhysicsEnergyOutcome launchOutcome;

    CushionRound CurrentCushion => tutorial ? CushionTutorial : cushionRounds[roundIndex];
    BrakeRound CurrentBrake => tutorial ? BrakeTutorial : brakeRounds[roundIndex];
    LaunchRound CurrentLaunch => tutorial ? LaunchTutorial : launchRounds[roundIndex];

    public ImpactLab(MiniGameTheme theme, int professor, bool experienced, bool practice) : base(theme)
    {
        this.experienced = experienced;
        this.practice = practice;
        variant = Mathf.Clamp(theme.ImpactVariant, 0, 2);

        cushionRounds = (CushionRound[])(experienced ? ExperiencedCushionRounds : BeginnerCushionRounds).Clone();
        brakeRounds = (BrakeRound[])(experienced ? ExperiencedBrakeRounds : BeginnerBrakeRounds).Clone();
        launchRounds = (LaunchRound[])(experienced ? ExperiencedLaunchRounds : BeginnerLaunchRounds).Clone();
        Shuffle(cushionRounds);
        Shuffle(brakeRounds);
        Shuffle(launchRounds);
        Shuffle(padOrder);
    }

    static void Shuffle<T>(T[] items)
    {
        for (int i = items.Length - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (items[i], items[j]) = (items[j], items[i]); }
    }

    public override string[][] Replies => Theme.Replies ?? DefaultReplies;

    protected override void OnSkip()
    {
        mouseBraking = keyBraking = toggleBraking = false;
        state = State.Completed;
    }

    void Begin()
    {
        tutorial = true;
        roundIndex = 0;
        passed = 0;
        StartRound();
    }

    void StartRound()
    {
        selectedPad = -1;
        feedback = "";
        mouseBraking = keyBraking = toggleBraking = false;
        Shuffle(padOrder);

        if (variant == 1)
        {
            BrakeRound r = CurrentBrake;
            brakePos = 0f;
            brakeVel = r.Speed;
            brakeForce = 0f;
            brakePeak = 0f;
            brakeImpulse = 0f;
            brakeOverload = 0f;
            brakeReadyUntil = Now + BrakeReadySeconds;
            brakeLastTick = brakeReadyUntil;
            brakeSampleTimer = 0f;
            forceHistoryCount = 0;
            brakeOutcome = PhysicsBrakeOutcome.Running;
            cachedBrakeSpec = "질량 " + r.Mass.ToString("0.#") + " kg  ·  정지선 " + r.StopDistance.ToString("0.#") + " m  ·  허용 힘 " + r.SafeForce.ToString("0.#") + " N";
            cachedBrakeTelem = "";
            cachedBrakeTelemAt = -1f;
            state = State.Active;
        }
        else if (variant == 2)
        {
            selectedPad = padOrder[0];
            launchStartAt = Now;
            launchedSpeed = GaugeMinSpeed;
            launchedEnergy = 0f;
            launchOutcome = PhysicsEnergyOutcome.Safe;
            state = State.Active;
        }
        else
        {
            state = State.Active;
        }
    }

    void Advance()
    {
        if (tutorial)
        {
            if (!lastOk) { StartRound(); return; }
            tutorial = false;
            StartRound();
            return;
        }
        roundIndex++;
        if (roundIndex >= 3)
        {
            CompleteGame();
            return;
        }
        StartRound();
    }

    void CompleteGame()
    {
        mouseBraking = keyBraking = toggleBraking = false;
        state = State.Completed;
        Done = true;
        Delta = passed == 3 ? 2 : passed > 0 ? 1 : 0;
        Summary = GetCompletedSummary();
        if (Delta == 0) ApplyFailureExplanation();
    }

    string GetModeTag() => variant == 1 ? "OPTICS BRAKE · F-t 제어"
        : variant == 2 ? "FESTIVAL LAUNCH · 에너지 시연"
        : "IMPACT LAB · 쿠션 설계";

    string GetCompletedSummary() => variant == 1
        ? "세 번의 렌즈 제동 실험 중 " + passed + "번 안전하게 멈췄어요"
        : variant == 2
            ? "세 번의 축제 에너지 시연 중 " + passed + "번 성공했어요"
            : "세 번의 카트 실험 중 " + passed + "번 안전하게 멈췄어요";

    string GetTakeaway() => variant == 1
        ? (experienced ? "J = ∫F dt = Δp  ·  피크 힘을 낮추면서 충분한 제동 시간을 확보해야 합니다."
            : "브레이크를 나눠 밟으면 충격 피크를 줄이면서 안전하게 멈출 수 있어요.")
        : variant == 2
            ? (experienced ? "K = ½mv² = W = F평균·d  ·  쿠션 길이가 허용 가능한 최대 운동에너지를 결정합니다."
                : "긴 쿠션일수록 더 큰 운동에너지를 안전하게 흡수할 수 있어요.")
            : (experienced ? "Δp = J = F평균·Δt  ·  정지 구간을 늘리면 평균힘은 줄어듭니다."
                : "운동량 변화가 같다면 멈추는 시간이 길수록 평균힘이 작아져요.");

    string GetInstructions()
    {
        if (variant == 1)
            return experienced
                ? "광학 실험 조의 실시간 제동 제어입니다. 충격량 정리 J = ∫F dt = Δp를 실시간 F-t 그래프로 검증합니다.\n브레이크를 누르면 제동력이 상승하고 떼면 하강합니다. 피크 힘이 허용 한계(F허용)를 넘지 않으면서 정지선 안에 세우세요.\n무점수 연습 뒤 세 라운드의 F-t 제어 결과를 확인합니다."
                : "렌즈 상자를 실은 카트가 달려와요! 브레이크를 눌렀다 떼며 부드럽게 멈춰 주세요.\n오래 누르면 힘이 빨간 허용선을 넘어 렌즈가 위험해지고, 너무 약하면 정지선을 넘어가요.\n먼저 연습하고 세 라운드를 해요. 클릭 유지·Space·전환 버튼 모두 쓸 수 있어요.";
        if (variant == 2)
            return experienced
                ? "축제 무대 최종 에너지 시연입니다. 일-에너지 정리 K = ½mv² = W = F평균·d를 적용합니다.\n정지선 안에서 쿠션(d)을 고른 뒤, 관객 최소 에너지(K최소)와 허용 힘(F허용)을 동시에 만족하는 속도로 발사하세요.\n무점수 연습 뒤 세 라운드의 재현성을 검증합니다."
                : "축제 무대에서 카트를 멋지고 안전하게 발사해요!\n먼저 정지선 안에 들어오는 쿠션을 고른 뒤, 움직이는 속도 게이지가 초록 구간에 올 때 발사하세요.\n너무 느리면 관객이 못 보고, 너무 빠르면 충격이 커져요. 먼저 연습부터 시작할게요!";
        return experienced
            ? "일반물리 실험 조의 완충 설계 검토입니다. p = mv, J = Δp와 등가속도 정지 model을 적용합니다.\n각 조의 계산 조건에서 F평균 = mv²/(2d)를 비교하고, 허용 힘과 정지선을 모두 만족하는 설계안을 고르세요.\n무점수 연습 뒤 세 실험 결과를 보고서 기준과 대조합니다."
            : "카트가 실험 장비를 싣고 굴러가요. 안전하게 세울 쿠션 길이를 골라 주세요.\n짧은 쿠션은 충격이 크고, 너무 긴 쿠션은 정지선을 넘어가요.\n먼저 연습하고 세 라운드를 해요. 틀려도 바로 이유를 알려드려요.";
    }

    void ApplyFailureExplanation()
    {
        if (variant == 1)
        {
            ExplainFailure(
                "3번의 렌즈 제동 실험에서 안전 정지 횟수가 0회였어요.\n브레이크를 오래 누르면 힘이 허용 한계를 넘어 렌즈가 위험해지고, 너무 약하게 밟으면 정지선을 넘어가요.",
                "힘-시간(F-t) 제동 원리 (J = ∫F dt = Δp):\n1. 브레이크를 누르고 있으면 제동력이 커지고, 떼면 빠르게 내려가요.\n2. 그래프의 초록 권장 구간(허용 힘의 55~88%)을 유지하도록 짧게 눌렀다 떼기를 반복하세요.\n3. 빨간 허용선을 넘으면 과부하 경고가 뜨니 바로 떼어 렌즈를 보호하세요."
            );
        }
        else if (variant == 2)
        {
            ExplainFailure(
                "3번의 축제 발사 시연에서 모든 조건을 맞춘 횟수가 0회였어요.\n정지선을 넘거나, 관객 최소 에너지보다 느리거나, 충격력이 허용 힘을 넘었어요.",
                "일-에너지 균형 원리 (K = ½mv² = W = F평균·d):\n1. 먼저 정지선 이하이면서 가장 긴 쿠션(d)을 고르면 허용 가능한 최대 에너지(F허용·d)가 가장 커집니다.\n2. 그다음 발사 게이지가 관객 최소 에너지 이상, 허용 힘 이하 구간을 지날 때 발사하세요."
            );
        }
        else
        {
            ExplainFailure(
                "3번의 실험 중 안전하게 멈춘 횟수가 " + passed + "회로 기준(1회 이상)에 미치지 못했어요.\n쿠션이 너무 짧아 충격력이 허용치를 넘거나, 쿠션이 너무 길어 정지선을 초과했어요.",
                "완충 설계 원리 (F평균 = mv² / 2d):\n1. 쿠션 길이(d)는 정지 가능 거리(정지 구간) 이하여야 합니다 (정지선 초과 방지).\n2. 쿠션 길이가 길어질수록 멈추는 시간이 늘어나 충격력(평균 힘)이 감소합니다.\n3. 따라서 '정지 구간 이하이면서 가장 긴 쿠션'을 선택하면 충격력을 허용치 이내로 안전하게 낮출 수 있습니다."
            );
        }
    }

    public override void Draw(GUIStyle title, GUIStyle body, GUIStyle button)
    {
        NovelUI.Card(new Rect(130, 150, 1020, 600), NovelUI.Cream, 18, NovelUI.Mint, 2);

        NovelUI.Label(new Rect(160, 166, 950, 34),
            GetModeTag() + "  ·  " + (tutorial ? "연습" : Done ? "완료" : (roundIndex + 1) + "/3 라운드") + "  ·  성공 " + passed,
            NovelUI.Round, 21, NovelUI.Berry);

        if (Done || state == State.Completed)
        {
            DrawCompleted();
            return;
        }

        if (state == State.Instructions)
        {
            DrawInstructions();
            return;
        }

        if (variant == 1) DrawBrakeMode();
        else if (variant == 2) DrawLaunchMode();
        else DrawCushionMode();
    }

    void DrawInstructions()
    {
        NovelUI.Label(new Rect(180, 245, 920, 235), GetInstructions(), NovelUI.Soft, 22, NovelUI.Berry, TextAnchor.MiddleCenter);
        if (NovelUI.Button(new Rect(440, 560, 400, 70), "연습 시작", true, 24)) Begin();
    }

    void DrawCompleted()
    {
        NovelUI.Label(new Rect(180, 225, 920, 90), Summary, NovelUI.Round, 32, NovelUI.Berry, TextAnchor.MiddleCenter);
        NovelUI.Label(new Rect(190, 315, 900, 70), GetTakeaway(), NovelUI.Soft, 22, NovelUI.Plum, TextAnchor.MiddleCenter);
    }

    // =========================================================================
    // MODE 0: CUSHION DESIGN PUZZLE (Chapter 2 · Lecture Hall)
    // =========================================================================
    void LaunchCushion(int padIndex)
    {
        selectedPad = padIndex;
        CushionRound r = CurrentCushion;
        float pad = r.Pads[padIndex];
        lastOk = PhysicsImpactRules.TryEvaluate(r.Mass, r.Speed, pad, r.StopDistance, r.SafeForce, out averageForce);
        stateAt = Now;
        state = State.Traveling;
        NovelUI.Sound?.Invoke("Select");
    }

    void FinishCushionTravel()
    {
        state = State.Feedback;
        stateAt = Now;
        CushionRound r = CurrentCushion;
        if (lastOk)
        {
            feedback = "안전 구간 안에서 멈췄어요! 평균힘 " + averageForce.ToString("0.#") + " N";
            Judge(true, new Vector2(875, 415), "안전 정지!");
            if (!tutorial) passed++;
        }
        else if (r.Pads[selectedPad] > r.StopDistance)
        {
            feedback = "쿠션이 정지선을 넘어가 장비 앞에서 멈추지 못했어요.";
            Judge(false, new Vector2(875, 415), "정지선 초과");
        }
        else
        {
            feedback = "평균힘 " + averageForce.ToString("0.#") + " N · 허용 힘 " + r.SafeForce.ToString("0.#") + " N. 더 긴 접촉 구간을 골라 보세요.";
            Judge(false, new Vector2(875, 415), "충격이 너무 커요");
        }
    }

    void DrawCushionMode()
    {
        if (state == State.Traveling && Now - stateAt >= .75f) FinishCushionTravel();

        CushionRound round = CurrentCushion;
        NovelUI.Card(new Rect(175, 214, 930, 96), Color.white, 18, NovelUI.Blush, 2);
        NovelUI.Label(new Rect(198, 224, 885, 32), tutorial ? "연습 · " + round.Setup : round.Setup, NovelUI.Round, 23, NovelUI.Berry);
        string values = "질량 " + round.Mass.ToString("0.#") + " kg   ·   속도 " + round.Speed.ToString("0.#") + " m/s   ·   허용 힘 " + round.SafeForce.ToString("0.#") + " N   ·   정지 구간 " + round.StopDistance.ToString("0.#") + " m";
        NovelUI.Label(new Rect(198, 264, 885, 34), values, NovelUI.Soft, 19, NovelUI.Plum, TextAnchor.MiddleLeft, FontStyle.Bold);

        string lesson = experienced
            ? "조별 예측 · p = mv = " + (round.Mass * round.Speed).ToString("0.#") + " kg·m/s   ·   F평균 = mv²/(2d)를 검토하세요."
            : "질량·속도가 클수록 운동량이 커요. 더 긴 접촉 구간은 평균힘을 낮춰요.";
        NovelUI.Label(new Rect(185, 320, 910, 32), lesson, NovelUI.Soft, 19, NovelUI.Plum, TextAnchor.MiddleCenter);

        DrawCushionTrack(round);

        if (state == State.Active)
        {
            NovelUI.Label(new Rect(190, 508, 900, 32), experienced ? "조별 설계 후보 중 허용 힘과 정지 구간을 만족하는 안을 선택하세요." : "안전하게 멈출 쿠션을 눌러 보세요.",
                NovelUI.Round, 20, NovelUI.Berry, TextAnchor.MiddleCenter);
            for (int i = 0; i < round.Pads.Length; i++)
            {
                float x = 210 + i * 290;
                int pad = padOrder[i];
                if (NovelUI.Button(new Rect(x, 554, 250, 66), round.Pads[pad].ToString("0.#") + " m 쿠션", false, 22)) LaunchCushion(pad);
            }
        }
        else if (state == State.Traveling)
        {
            float t = Mathf.Clamp01((Now - stateAt) / .75f);
            float x = Mathf.Lerp(250, CushionStopX(round), t);
            DrawCart(x, 397, "⚙");
        }
        else if (state == State.Feedback)
        {
            NovelUI.Label(new Rect(170, 536, 940, 56), feedback, NovelUI.Round, 23, lastOk ? NovelUI.DeepPink : NovelUI.Berry, TextAnchor.MiddleCenter);
            if (experienced)
            {
                float stopTime = 2f * round.Pads[selectedPad] / round.Speed;
                NovelUI.Label(new Rect(200, 598, 880, 30), "|Δp| = " + (round.Mass * round.Speed).ToString("0.#") + " N·s   ·   Δt ≈ " + stopTime.ToString("0.##") + " s   ·   |F평균| = " + averageForce.ToString("0.#") + " N",
                    NovelUI.Soft, 18, NovelUI.Plum, TextAnchor.MiddleCenter);
            }
            string next = tutorial ? (lastOk ? "본 실험 시작" : "연습 다시 하기") : roundIndex + 1 >= 3 ? "결과 보기" : "다음 실험";
            if (NovelUI.Button(new Rect(440, 652, 400, 64), next, true, 24)) Advance();
        }
    }

    void DrawCushionTrack(CushionRound round)
    {
        const float trackY = 430, cushionStart = 450, scale = 120;
        NovelUI.Card(new Rect(195, 362, 890, 120), NovelUI.Blush, 18, NovelUI.Pink, 1);
        NovelUI.Fill(new Rect(220, trackY, 825, 12), NovelUI.Alpha(NovelUI.Berry, .35f), 6);
        float boundary = cushionStart + round.StopDistance * scale;
        NovelUI.Fill(new Rect(boundary, 382, 5, 82), NovelUI.DeepPink, 2);
        NovelUI.Label(new Rect(boundary - 52, 366, 110, 22), "정지선", NovelUI.Soft, 15, NovelUI.DeepPink, TextAnchor.MiddleCenter);
        float pad = selectedPad >= 0 ? round.Pads[selectedPad] : 1f;
        NovelUI.Fill(new Rect(cushionStart, 413, pad * scale, 42), state == State.Feedback && lastOk ? NovelUI.Mint : NovelUI.Alpha(NovelUI.Sky, .75f), 12);
        NovelUI.Label(new Rect(cushionStart, 454, pad * scale, 22), selectedPad >= 0 ? pad.ToString("0.#") + " m 쿠션" : "쿠션 구간", NovelUI.Soft, 15, NovelUI.Berry, TextAnchor.MiddleCenter);
        if (state == State.Feedback) DrawCart(CushionStopX(round), 397, "⚙");
        else if (state != State.Traveling) DrawCart(250, 397, "⚙");
    }

    float CushionStopX(CushionRound round) => 450 + round.Pads[selectedPad] * 120 - 72;

    // =========================================================================
    // MODE 1: REAL-TIME LENS BRAKING & F-t GRAPH (Chapter 4 · Optics Lab)
    // =========================================================================
    void DrawBrakeMode()
    {
        BrakeRound r = CurrentBrake;
        Rect holdRect = new Rect(190, 560, 540, 74);

        if (state == State.Active)
        {
            HandleBrakeInput(holdRect);
            StepBrakeSimulation(r);
        }

        // Info & live telemetry strip
        NovelUI.Card(new Rect(175, 204, 930, 74), Color.white, 16, NovelUI.Blush, 2);
        NovelUI.Label(new Rect(196, 210, 440, 28), tutorial ? "연습 · " + r.Setup : r.Setup, NovelUI.Round, 21, NovelUI.Berry);
        NovelUI.Label(new Rect(630, 210, 455, 28), cachedBrakeSpec,
            NovelUI.Soft, 17, NovelUI.Plum, TextAnchor.MiddleRight, FontStyle.Bold);

        if (cachedBrakeTelem.Length == 0 || cachedBrakeTelemState != state || (state == State.Active && Now - cachedBrakeTelemAt >= 0.04f))
        {
            float remain = Mathf.Max(0f, r.StopDistance - brakePos);
            cachedBrakeTelem = "속도 " + brakeVel.ToString("0.00") + " m/s   ·   제동력 " + brakeForce.ToString("0.0") + " / " + r.SafeForce.ToString("0.#") + " N"
                + "   ·   충격량 J = " + brakeImpulse.ToString("0.0") + " / " + (r.Mass * r.Speed).ToString("0.0") + " N·s"
                + "   ·   남은 거리 " + remain.ToString("0.0") + " m";
            cachedBrakeTelemAt = Now;
            cachedBrakeTelemState = state;
        }
        NovelUI.Label(new Rect(196, 242, 888, 28), cachedBrakeTelem, NovelUI.Soft, 17, NovelUI.Berry, TextAnchor.MiddleLeft, FontStyle.Bold);

        DrawBrakeTrack(r);
        DrawForceGraph(r);

        if (state == State.Active)
        {
            bool waiting = Now < brakeReadyUntil;
            bool braking = mouseBraking || keyBraking || toggleBraking;
            Color holdColor = waiting ? NovelUI.Sky
                : braking ? (brakeForce >= r.SafeForce * .82f ? NovelUI.DeepPink : NovelUI.Mint)
                : NovelUI.Pink;
            NovelUI.Card(holdRect, holdColor, 18, NovelUI.Berry, 2);
            string holdText = waiting
                ? "준비… 곧 출발합니다! (여기에 마우스를 올려두세요)"
                : braking ? "브레이크 작동 중! (떼면 제동력 감소)" : "브레이크 밟기  (마우스 누르기 · Space)";
            NovelUI.Label(holdRect, holdText, NovelUI.Round, 21, Color.white, TextAnchor.MiddleCenter);

            if (NovelUI.Button(new Rect(755, 560, 335, 74), toggleBraking ? "전환: 브레이크 ON" : "전환: 브레이크 OFF", toggleBraking, 20))
            {
                toggleBraking = !toggleBraking;
                NovelUI.Sound?.Invoke("Toggle");
            }

            string hint = waiting
                ? "잠시 후 카트가 출발해요! 초록 권장 구간(55~88%)에 맞춰 제동하세요."
                : brakeOverload > 0f
                    ? "⚠ 과부하 위험! 지금 바로 브레이크를 떼세요! (" + Mathf.RoundToInt((1f - Mathf.Clamp01(brakeOverload / BrakeOverloadGrace)) * 100f) + "%)"
                    : brakeForce >= r.SafeForce * .82f
                        ? "⚠ 허용 힘에 가까워요! 브레이크를 살짝 떼세요!"
                        : "초록 권장 구간 안에서 눌렀다 떼며 정지선 전에 멈추세요.";
            NovelUI.Label(new Rect(190, 648, 900, 30), hint, NovelUI.Round, 19,
                (brakeOverload > 0f || brakeForce >= r.SafeForce * .82f) ? NovelUI.DeepPink : NovelUI.Plum, TextAnchor.MiddleCenter);
        }
        else if (state == State.Feedback)
        {
            NovelUI.Label(new Rect(170, 550, 940, 48), feedback, NovelUI.Round, 22, lastOk ? NovelUI.DeepPink : NovelUI.Berry, TextAnchor.MiddleCenter);
            string metrics = "|Δp| = " + (r.Mass * r.Speed).ToString("0.#") + " N·s   ·   적분 충격량 J = " + brakeImpulse.ToString("0.#") + " N·s   ·   최대 힘 " + brakePeak.ToString("0.#") + " / " + r.SafeForce.ToString("0.#") + " N   ·   정지 위치 " + brakePos.ToString("0.0") + " m";
            NovelUI.Label(new Rect(170, 602, 940, 30), metrics, NovelUI.Soft, 17, NovelUI.Plum, TextAnchor.MiddleCenter);
            string next = tutorial ? (lastOk ? "본 실험 시작" : "연습 다시 하기") : roundIndex + 1 >= 3 ? "결과 보기" : "다음 실험";
            if (NovelUI.Button(new Rect(440, 654, 400, 64), next, true, 24)) Advance();
        }
    }

    void HandleBrakeInput(Rect holdRect)
    {
        Event e = Event.current;
        if (e == null) return;
        if (e.type == EventType.MouseDown && e.button == 0 && holdRect.Contains(e.mousePosition))
        {
            mouseBraking = true;
            toggleBraking = false;
            e.Use();
        }
        else if (e.rawType == EventType.MouseUp)
        {
            mouseBraking = false;
        }
        else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Space)
        {
            keyBraking = true;
            toggleBraking = false;
            e.Use();
        }
        else if (e.type == EventType.KeyUp && e.keyCode == KeyCode.Space)
        {
            keyBraking = false;
            e.Use();
        }
    }

    void StepBrakeSimulation(BrakeRound r)
    {
        if (Now < brakeReadyUntil)
        {
            brakeLastTick = Now;
            return;
        }
        float dt = Now - brakeLastTick;
        if (dt <= 0f) return;
        brakeLastTick = Now;
        bool braking = mouseBraking || keyBraking || toggleBraking;

        float remaining = dt;
        while (remaining > 0.0001f && state == State.Active)
        {
            float step = Mathf.Min(remaining, 0.02f);
            remaining -= step;
            brakeOutcome = PhysicsImpactRules.StepBrake(
                r.Mass, r.StopDistance, r.SafeForce, r.RampUp, r.RampDown,
                braking, step, BrakeOverloadGrace,
                ref brakePos, ref brakeVel, ref brakeForce, ref brakePeak, ref brakeImpulse, ref brakeOverload);

            brakeSampleTimer += step;
            if (brakeSampleTimer >= 0.04f)
            {
                brakeSampleTimer -= 0.04f;
                RecordForceSample(brakeForce);
            }

            if (brakeOutcome != PhysicsBrakeOutcome.Running)
            {
                RecordForceSample(brakeForce);
                FinishBrakeRound(r, brakeOutcome);
                break;
            }
        }
    }

    void RecordForceSample(float force)
    {
        if (forceHistoryCount < forceHistory.Length)
        {
            forceHistory[forceHistoryCount++] = force;
        }
        else
        {
            for (int i = 1; i < forceHistory.Length; i++) forceHistory[i - 1] = forceHistory[i];
            forceHistory[forceHistory.Length - 1] = force;
        }
    }

    void FinishBrakeRound(BrakeRound r, PhysicsBrakeOutcome outcome)
    {
        mouseBraking = keyBraking = toggleBraking = false;
        state = State.Feedback;
        stateAt = Now;
        lastOk = outcome == PhysicsBrakeOutcome.SafeStop;
        if (lastOk)
        {
            feedback = brakePeak <= r.SafeForce
                ? "렌즈 무사 정지! 최대 힘 " + brakePeak.ToString("0.#") + " N (허용 " + r.SafeForce.ToString("0.#") + " N 이내)"
                : "아슬아슬하게 렌즈를 지켰어요! (최대 힘 " + brakePeak.ToString("0.#") + " N · 과부하 회피)";
            Judge(true, new Vector2(850, 340), "렌즈 보호 성공!");
            if (!tutorial) passed++;
        }
        else if (outcome == PhysicsBrakeOutcome.OverForce)
        {
            feedback = "제동력이 허용 힘(" + r.SafeForce.ToString("0.#") + " N)을 넘어 렌즈에 충격이 갔어요! 조금 일찍 떼 보세요.";
            Judge(false, new Vector2(850, 340), "허용 힘 초과!");
        }
        else
        {
            feedback = "정지선(" + r.StopDistance.ToString("0.#") + " m)을 넘어가 버렸어요! 초록 구간에서 더 꾸준히 제동해 보세요.";
            Judge(false, new Vector2(850, 340), "정지선 초과!");
        }
    }

    void DrawBrakeTrack(BrakeRound r)
    {
        const float left = 215, right = 1045, trackY = 344;
        float maxMeters = r.StopDistance + 0.8f;
        NovelUI.Card(new Rect(175, 286, 930, 94), NovelUI.Blush, 16, NovelUI.Pink, 1);
        NovelUI.Fill(new Rect(left, trackY, right - left, 10), NovelUI.Alpha(NovelUI.Berry, .35f), 5);

        float stopX = left + (r.StopDistance / maxMeters) * (right - left);
        NovelUI.Fill(new Rect(stopX, 300, 5, 68), NovelUI.DeepPink, 2);
        NovelUI.Label(new Rect(stopX - 48, 288, 100, 20), "정지선", NovelUI.Soft, 14, NovelUI.DeepPink, TextAnchor.MiddleCenter);

        float cartRight = left + Mathf.Clamp01(brakePos / maxMeters) * (right - left);
        float cartX = Mathf.Clamp(cartRight - 72f, left - 20f, right - 40f);
        DrawCart(cartX, 311, "◎");
        NovelUI.Label(new Rect(cartX - 6, 290, 84, 20), "렌즈", NovelUI.Round, 14, NovelUI.Berry, TextAnchor.MiddleCenter);
    }

    void DrawForceGraph(BrakeRound r)
    {
        Rect card = new Rect(175, 390, 930, 152);
        NovelUI.Card(card, Color.white, 16, NovelUI.Sky, 2);
        NovelUI.Label(new Rect(195, 396, 360, 24), "실시간 힘-시간 (F-t) 센서 그래프", NovelUI.Round, 17, NovelUI.Berry);

        Rect plot = new Rect(225, 424, 710, 102);
        NovelUI.Fill(plot, NovelUI.Alpha(NovelUI.Blush, .55f), 8);

        float maxY = r.SafeForce * 1.25f;
        // Recommended sweet-spot band (55% ~ 88% of SafeForce)
        float bandTop = plot.yMax - (r.SafeForce * .88f / maxY) * plot.height;
        float bandBot = plot.yMax - (r.SafeForce * .55f / maxY) * plot.height;
        NovelUI.Fill(new Rect(plot.x, bandTop, plot.width, bandBot - bandTop), NovelUI.Alpha(NovelUI.Mint, .36f), 4);

        // SafeForce red threshold line
        float limitY = plot.yMax - (r.SafeForce / maxY) * plot.height;
        NovelUI.Fill(new Rect(plot.x, limitY - 1, plot.width, 3), NovelUI.DeepPink, 1);
        NovelUI.Label(new Rect(plot.xMax + 8, limitY - 12, 155, 24), "한계 " + r.SafeForce.ToString("0.#") + " N", NovelUI.Round, 14, NovelUI.DeepPink);
        NovelUI.Label(new Rect(plot.xMax + 8, bandTop + 2, 155, 22), "권장 제동 구간", NovelUI.Soft, 13, NovelUI.Berry);
        NovelUI.Label(new Rect(182, limitY - 10, 40, 20), r.SafeForce.ToString("0"), NovelUI.Soft, 12, NovelUI.DeepPink, TextAnchor.MiddleRight);
        NovelUI.Label(new Rect(182, plot.yMax - 14, 40, 20), "0", NovelUI.Soft, 12, NovelUI.Plum, TextAnchor.MiddleRight);

        // Live F-t bars (integral area = impulse J)
        float barW = plot.width / forceHistory.Length;
        for (int i = 0; i < forceHistoryCount; i++)
        {
            float f = forceHistory[i];
            float h = Mathf.Clamp01(f / maxY) * plot.height;
            if (h < 1f) continue;
            Color c = f > r.SafeForce ? NovelUI.DeepPink
                : f >= r.SafeForce * .55f ? NovelUI.Mint
                : NovelUI.Sky;
            Box(new Rect(plot.x + i * barW, plot.yMax - h, Mathf.Max(2f, barW - 1f), h), c);
        }

        // Right-side live pressure meter
        Rect meter = new Rect(955, 424, 130, 102);
        NovelUI.Card(meter, NovelUI.Cream, 10, NovelUI.Blush, 1);
        float fillFrac = Mathf.Clamp01(brakeForce / maxY);
        float fillH = fillFrac * 68f;
        Color meterCol = brakeForce > r.SafeForce ? NovelUI.DeepPink
            : brakeForce >= r.SafeForce * .82f ? NovelUI.Lemon
            : NovelUI.Mint;
        NovelUI.Fill(new Rect(meter.x + 18, meter.y + 84 - fillH, 26, fillH), meterCol, 5);
        NovelUI.Label(new Rect(meter.x + 50, meter.y + 18, 76, 32), brakeForce.ToString("0.0"), NovelUI.Round, 22, NovelUI.Berry, TextAnchor.MiddleCenter);
        NovelUI.Label(new Rect(meter.x + 50, meter.y + 52, 76, 22), "N", NovelUI.Soft, 15, NovelUI.Plum, TextAnchor.MiddleCenter);
    }

    // =========================================================================
    // MODE 2: FESTIVAL RAMP LAUNCH & WORK-ENERGY BALANCE (Chapter 6 · Stage)
    // =========================================================================
    float CurrentGaugeSpeed()
    {
        float phase = Mathf.PingPong((Now - launchStartAt) / (GaugePeriod * .5f), 1f);
        return Mathf.Lerp(GaugeMinSpeed, GaugeMaxSpeed, phase);
    }

    void FireFestivalCart()
    {
        LaunchRound r = CurrentLaunch;
        launchedSpeed = CurrentGaugeSpeed();
        float pad = r.Pads[selectedPad];
        launchOutcome = PhysicsImpactRules.EvaluateEnergyLaunch(
            r.Mass, launchedSpeed, pad, r.StopDistance, r.SafeForce, r.MinEnergy,
            out launchedEnergy, out averageForce);
        lastOk = launchOutcome == PhysicsEnergyOutcome.Safe;
        stateAt = Now;
        state = State.Traveling;
        NovelUI.Sound?.Invoke("Select");
    }

    void FinishLaunchTravel()
    {
        state = State.Feedback;
        stateAt = Now;
        LaunchRound r = CurrentLaunch;
        if (lastOk)
        {
            feedback = "완벽한 축제 시연! K = " + launchedEnergy.ToString("0.#") + " J · 평균힘 " + averageForce.ToString("0.#") + " N";
            Judge(true, new Vector2(850, 360), "에너지 균형 성공!");
            if (!tutorial) passed++;
        }
        else if (launchOutcome == PhysicsEnergyOutcome.OverDistance)
        {
            feedback = "쿠션(" + r.Pads[selectedPad].ToString("0.#") + " m)이 정지선(" + r.StopDistance.ToString("0.#") + " m)을 넘어가요! 더 짧은 쿠션을 고르세요.";
            Judge(false, new Vector2(850, 360), "정지선 초과!");
        }
        else if (launchOutcome == PhysicsEnergyOutcome.TooSlow)
        {
            feedback = "운동에너지 " + launchedEnergy.ToString("0.#") + " J로 관객 최소 기준(" + r.MinEnergy.ToString("0.#") + " J)보다 느려요!";
            Judge(false, new Vector2(850, 360), "너무 느려요!");
        }
        else
        {
            feedback = "평균힘 " + averageForce.ToString("0.#") + " N이 허용 힘(" + r.SafeForce.ToString("0.#") + " N)을 넘었어요! 속도를 낮추거나 더 긴 쿠션을 쓰세요.";
            Judge(false, new Vector2(850, 360), "충격 과다!");
        }
    }

    void DrawLaunchMode()
    {
        if (state == State.Traveling && Now - stateAt >= 1.0f) FinishLaunchTravel();

        LaunchRound r = CurrentLaunch;
        NovelUI.Card(new Rect(175, 204, 930, 78), Color.white, 16, NovelUI.Blush, 2);
        NovelUI.Label(new Rect(196, 212, 460, 28), tutorial ? "연습 · " + r.Setup : r.Setup, NovelUI.Round, 21, NovelUI.Berry);
        NovelUI.Label(new Rect(640, 212, 445, 28),
            "정지선 " + r.StopDistance.ToString("0.#") + " m  ·  허용 힘 " + r.SafeForce.ToString("0.#") + " N",
            NovelUI.Soft, 17, NovelUI.Plum, TextAnchor.MiddleRight, FontStyle.Bold);
        NovelUI.Label(new Rect(196, 246, 888, 28),
            "질량 " + r.Mass.ToString("0.#") + " kg   ·   관객 최소 운동에너지 K ≥ " + r.MinEnergy.ToString("0.#") + " J   ·   안전 조건: K / d ≤ " + r.SafeForce.ToString("0.#") + " N",
            NovelUI.Soft, 18, NovelUI.Berry, TextAnchor.MiddleLeft, FontStyle.Bold);

        DrawLaunchTrack(r);

        if (state == State.Active)
        {
            // Step 1: Cushion selector
            NovelUI.Label(new Rect(190, 428, 320, 26), "1단계 · 완충 쿠션 선택", NovelUI.Round, 18, NovelUI.Berry);
            float chosenPad = r.Pads[selectedPad];
            float padCap = r.SafeForce * chosenPad;
            string capNote = chosenPad > r.StopDistance
                ? "⚠ 정지선(" + r.StopDistance.ToString("0.#") + " m) 초과!"
                : "선택 쿠션 최대 흡수 에너지 W최대 = F허용·d = " + padCap.ToString("0.#") + " J";
            NovelUI.Label(new Rect(500, 428, 595, 26), capNote, NovelUI.Soft, 17,
                chosenPad > r.StopDistance ? NovelUI.DeepPink : NovelUI.Plum, TextAnchor.MiddleRight, FontStyle.Bold);

            for (int i = 0; i < r.Pads.Length; i++)
            {
                int idx = padOrder[i];
                float x = 210 + i * 290;
                bool active = idx == selectedPad;
                if (NovelUI.Button(new Rect(x, 458, 250, 46), r.Pads[idx].ToString("0.#") + " m 쿠션" + (active ? " ✓" : ""), active, 19))
                {
                    selectedPad = idx;
                    NovelUI.Sound?.Invoke("Toggle");
                }
            }

            // Step 2: Launch speed gauge
            DrawLaunchGauge(r, chosenPad);

            Event e = Event.current;
            bool spacePressed = e != null && e.type == EventType.KeyDown && e.keyCode == KeyCode.Space;
            if (spacePressed) e.Use();
            if (NovelUI.Button(new Rect(410, 650, 460, 68), "카트 발사!  (클릭 · Space)", true, 24) || spacePressed)
                FireFestivalCart();
        }
        else
        {
            DrawWorkEnergyBars(r);
            if (state == State.Feedback)
            {
                NovelUI.Label(new Rect(170, 558, 940, 46), feedback, NovelUI.Round, 21, lastOk ? NovelUI.DeepPink : NovelUI.Berry, TextAnchor.MiddleCenter);
                NovelUI.Label(new Rect(170, 606, 940, 28),
                    "발사 속도 " + launchedSpeed.ToString("0.00") + " m/s   ·   운동에너지 K = " + launchedEnergy.ToString("0.#") + " J   ·   쿠션 " + r.Pads[selectedPad].ToString("0.#") + " m   ·   평균힘 " + averageForce.ToString("0.#") + " N",
                    NovelUI.Soft, 17, NovelUI.Plum, TextAnchor.MiddleCenter);
                string next = tutorial ? (lastOk ? "본 시연 시작" : "연습 다시 하기") : roundIndex + 1 >= 3 ? "결과 보기" : "다음 시연";
                if (NovelUI.Button(new Rect(440, 654, 400, 64), next, true, 24)) Advance();
            }
        }
    }

    void DrawLaunchTrack(LaunchRound r)
    {
        const float rampLeft = 200, flatLeft = 365, cushionStart = 560, trackY = 382, scale = 150;
        NovelUI.Card(new Rect(175, 290, 930, 128), NovelUI.Blush, 16, NovelUI.Pink, 1);

        // Stepped visual inclined ramp on the left
        for (int s = 0; s < 6; s++)
        {
            float frac = s / 6f;
            float rx = Mathf.Lerp(rampLeft, flatLeft, frac);
            float ry = Mathf.Lerp(326, trackY, frac);
            Box(new Rect(rx, ry, (flatLeft - rampLeft) / 6f + 2f, trackY + 10 - ry), NovelUI.Alpha(NovelUI.Berry, .22f));
        }
        NovelUI.Label(new Rect(195, 298, 120, 22), "경사 발사대", NovelUI.Soft, 14, NovelUI.Plum);
        NovelUI.Fill(new Rect(flatLeft, trackY, 690, 10), NovelUI.Alpha(NovelUI.Berry, .35f), 5);

        float boundary = cushionStart + r.StopDistance * scale;
        NovelUI.Fill(new Rect(boundary, 318, 5, 76), NovelUI.DeepPink, 2);
        NovelUI.Label(new Rect(boundary - 52, 298, 110, 20), "정지선", NovelUI.Soft, 14, NovelUI.DeepPink, TextAnchor.MiddleCenter);

        float pad = r.Pads[selectedPad];
        Color padCol = pad > r.StopDistance ? NovelUI.Alpha(NovelUI.DeepPink, .65f)
            : state == State.Feedback && lastOk ? NovelUI.Mint
            : NovelUI.Alpha(NovelUI.Sky, .75f);
        NovelUI.Fill(new Rect(cushionStart, 365, pad * scale, 40), padCol, 10);
        NovelUI.Label(new Rect(cushionStart, 400, pad * scale, 20), pad.ToString("0.#") + " m 쿠션", NovelUI.Soft, 13, NovelUI.Berry, TextAnchor.MiddleCenter);

        float cartX = rampLeft + 8f, cartY = 294f;
        if (state == State.Traveling)
        {
            float t = Mathf.Clamp01((Now - stateAt) / 1.0f);
            float endX = cushionStart + pad * scale - 72f;
            if (t < 0.35f)
            {
                float u = t / 0.35f;
                cartX = Mathf.Lerp(rampLeft + 8f, flatLeft, u);
                cartY = Mathf.Lerp(294f, trackY - 33f, u);
            }
            else
            {
                float u = (t - 0.35f) / 0.65f;
                float eased = 1f - (1f - u) * (1f - u);
                cartX = Mathf.Lerp(flatLeft, endX, eased);
                cartY = trackY - 33f;
            }
        }
        else if (state == State.Feedback)
        {
            cartX = cushionStart + pad * scale - 72f;
            cartY = trackY - 33f;
        }
        DrawCart(cartX, cartY, "★");
    }

    void DrawLaunchGauge(LaunchRound r, float chosenPad)
    {
        Rect card = new Rect(175, 514, 930, 122);
        NovelUI.Card(card, Color.white, 16, NovelUI.Sky, 2);

        float curSpeed = CurrentGaugeSpeed();
        float curEnergy = 0.5f * r.Mass * curSpeed * curSpeed;
        NovelUI.Label(new Rect(198, 522, 420, 26), "2단계 · 발사 속도 타이밍", NovelUI.Round, 18, NovelUI.Berry);
        NovelUI.Label(new Rect(600, 522, 485, 26),
            "현재 v = " + curSpeed.ToString("0.0") + " m/s   ·   K = ½mv² = " + curEnergy.ToString("0.#") + " J",
            NovelUI.Round, 18, NovelUI.DeepPink, TextAnchor.MiddleRight);

        Rect bar = new Rect(215, 562, 850, 32);
        NovelUI.Fill(bar, NovelUI.Blush, 10);

        float vMin, vMax;
        bool hasWindow = PhysicsImpactRules.TryEnergySpeedWindow(r.Mass, chosenPad, r.StopDistance, r.SafeForce, r.MinEnergy, out vMin, out vMax);
        if (hasWindow && !experienced)
        {
            float leftFrac = Mathf.Clamp01((vMin - GaugeMinSpeed) / (GaugeMaxSpeed - GaugeMinSpeed));
            float rightFrac = Mathf.Clamp01((vMax - GaugeMinSpeed) / (GaugeMaxSpeed - GaugeMinSpeed));
            if (rightFrac > leftFrac)
                NovelUI.Fill(new Rect(bar.x + leftFrac * bar.width, bar.y, (rightFrac - leftFrac) * bar.width, bar.height), NovelUI.Mint, 8);
        }
        else if (hasWindow && experienced)
        {
            // Experienced mode shows subtle numeric range markers without painting the answer band
            float minX = bar.x + Mathf.Clamp01((vMin - GaugeMinSpeed) / (GaugeMaxSpeed - GaugeMinSpeed)) * bar.width;
            float maxX = bar.x + Mathf.Clamp01((vMax - GaugeMinSpeed) / (GaugeMaxSpeed - GaugeMinSpeed)) * bar.width;
            Box(new Rect(minX, bar.y, 2, bar.height), NovelUI.Alpha(NovelUI.Plum, .55f));
            Box(new Rect(maxX, bar.y, 2, bar.height), NovelUI.Alpha(NovelUI.DeepPink, .55f));
        }

        // Tick labels (2, 3, 4, 5 m/s)
        for (int s = 2; s <= 5; s++)
        {
            float tx = bar.x + ((s - GaugeMinSpeed) / (GaugeMaxSpeed - GaugeMinSpeed)) * bar.width;
            Box(new Rect(tx, bar.y + bar.height, 2, 7), NovelUI.Plum);
            NovelUI.Label(new Rect(tx - 24, bar.y + bar.height + 6, 48, 20), s + " m/s", NovelUI.Soft, 13, NovelUI.Plum, TextAnchor.MiddleCenter);
        }

        // Moving pointer needle
        float needleX = bar.x + Mathf.Clamp01((curSpeed - GaugeMinSpeed) / (GaugeMaxSpeed - GaugeMinSpeed)) * bar.width;
        NovelUI.Fill(new Rect(needleX - 5, bar.y - 6, 10, bar.height + 12), NovelUI.DeepPink, 4);
    }

    void DrawWorkEnergyBars(LaunchRound r)
    {
        Rect card = new Rect(175, 434, 930, 112);
        NovelUI.Card(card, Color.white, 16, NovelUI.Sky, 2);

        float t = state == State.Traveling ? Mathf.Clamp01((Now - stateAt) / 1.0f) : 1f;
        float absorb = t < 0.35f ? 0f : Mathf.Clamp01((t - 0.35f) / 0.65f);
        float maxScale = Mathf.Max(launchedEnergy, r.SafeForce * r.Pads[selectedPad], r.MinEnergy) * 1.15f;

        float remK = launchedEnergy * (1f - absorb);
        float doneW = launchedEnergy * absorb;

        NovelUI.Label(new Rect(195, 444, 210, 26), "운동에너지 K (½mv²)", NovelUI.Round, 16, NovelUI.Berry);
        NovelUI.Fill(new Rect(415, 446, 520, 24), NovelUI.Blush, 8);
        NovelUI.Fill(new Rect(415, 446, 520f * Mathf.Clamp01(remK / maxScale), 24), NovelUI.Sky, 8);
        NovelUI.Label(new Rect(945, 444, 145, 26), remK.ToString("0.#") + " J", NovelUI.Soft, 16, NovelUI.Berry);

        NovelUI.Label(new Rect(195, 486, 210, 26), "완충재가 한 일 W (F·d)", NovelUI.Round, 16, NovelUI.Berry);
        NovelUI.Fill(new Rect(415, 488, 520, 24), NovelUI.Blush, 8);
        Color workCol = launchOutcome == PhysicsEnergyOutcome.Safe ? NovelUI.Mint : NovelUI.DeepPink;
        NovelUI.Fill(new Rect(415, 488, 520f * Mathf.Clamp01(doneW / maxScale), 24), workCol, 8);
        NovelUI.Label(new Rect(945, 486, 145, 26), doneW.ToString("0.#") + " J", NovelUI.Soft, 16, NovelUI.Berry);

        // Reference limit markers on Work bar
        float minX = 415 + 520f * Mathf.Clamp01(r.MinEnergy / maxScale);
        float maxX = 415 + 520f * Mathf.Clamp01((r.SafeForce * r.Pads[selectedPad]) / maxScale);
        Box(new Rect(minX, 484, 3, 32), NovelUI.Plum);
        Box(new Rect(maxX, 484, 3, 32), NovelUI.DeepPink);
        NovelUI.Label(new Rect(415, 516, 520, 20), "기준선: 최소 " + r.MinEnergy.ToString("0.#") + " J  |  최대 허용 " + (r.SafeForce * r.Pads[selectedPad]).ToString("0.#") + " J",
            NovelUI.Soft, 13, NovelUI.Plum, TextAnchor.MiddleCenter);
    }

    void DrawCart(float x, float y, string badge)
    {
        NovelUI.Card(new Rect(x, y, 72, 38), new Color(.31f, .57f, .78f), 9, NovelUI.Berry, 2);
        NovelUI.Fill(new Rect(x + 10, y + 35, 16, 15), NovelUI.Berry, 8);
        NovelUI.Fill(new Rect(x + 48, y + 35, 16, 15), NovelUI.Berry, 8);
        NovelUI.Label(new Rect(x + 8, y + 2, 56, 30), badge, NovelUI.Round, 20, Color.white, TextAnchor.MiddleCenter);
    }
}
