using UnityEngine;

// A minigame that replaces one of the twelve fixed choices. Non-majors play the same game with a slower clock (Easy).
// Drawn on the 1280x900 canvas; GameController shows the professor's reply once Done.
// Each faculty plays the same three games with its own words (MiniGameTheme).
public abstract class MiniGame
{
    public bool Done;
    public int Delta;            // Affection change, 0 to 2.
    public string Summary;
    string failureReason, failureCorrection;
    public string LastFailureReason { get; private set; }
    public string LastFailureCorrection { get; private set; }
    public bool Reviewing => failureReason != null;
    protected void ExplainFailure(string reason, string correction)
    {
        failureReason = reason;
        failureCorrection = correction;
        LastFailureReason = reason;
        LastFailureCorrection = correction;
    }
    void CloseReview() { failureReason = failureCorrection = null; }

    void DrawReview(GUIStyle button)
    {
        NovelUI.Card(new Rect(130, 150, 1020, 600), new Color(.08f, .1f, .15f), 18, NovelUI.Mint, 2);
        NovelUI.Label(new Rect(170, 175, 940, 40), "잠깐 복습 · 다음에는 이렇게 해 봐요", NovelUI.Round, 26, NovelUI.Mint);
        NovelUI.Label(new Rect(170, 240, 940, 35), "왜 틀렸을까요?", NovelUI.Round, 23, NovelUI.Pink);
        NovelUI.Label(new Rect(170, 285, 940, 130), failureReason, NovelUI.Soft, 22, NovelUI.Cream);
        NovelUI.Label(new Rect(170, 435, 940, 35), "어떻게 고칠까요?", NovelUI.Round, 23, NovelUI.Lemon);
        int correctionSize = NovelUI.Height(failureCorrection, NovelUI.Soft, 22, 940) > 180 ? 20 : 22;
        NovelUI.Label(new Rect(170, 480, 940, 180), failureCorrection, NovelUI.Soft, correctionSize, NovelUI.Cream);
        if (GUI.Button(new Rect(440, 675, 400, 55), "확인했어요 · 계속하기", button)) CloseReview();
    }
    protected readonly MiniGameTheme Theme;
    // Whether this run is a major's (experienced). Both launch sites set Easy (= non-major) right before creating the game,
    // so it is read once here and usable in every constructor. Majors get a slightly harder rule per game (2026-12-02).
    protected readonly bool Major = !Easy;
    protected MiniGame(MiniGameTheme theme) { Theme = theme; }

    /// <summary>A small "전공자 모드 · …" / "비전공자 모드" tag for a game's start screen, so the difference is visible.</summary>
    protected void DrawModeTag(float x, float y, string majorRule)
    {
        NovelUI.Pill(x, y, 32, Major ? "전공자 모드 · " + majorRule : "비전공자 모드 · 시간이 넉넉해요", Major ? NovelUI.Pink : NovelUI.Mint, NovelUI.Berry, 17);
    }
    public string Title => Theme.Title;
    public abstract string[][] Replies { get; }   // [professor][Delta]; use Theme.Replies when the faculty sets it.
    // Whether the result counts toward the chapter's ending stat.
    public virtual bool CountsForStat => Delta > 0;
    // Subclasses with async tasks, timers, or custom stat flags override this to clean up on skip.
    protected virtual void OnSkip() { }
    public void SkipAsCorrect()
    {
        OnSkip();
        CloseReview();
        sparks?.Clear();
        floaters?.Clear();
        Delta = 2;
        Summary = "스킵 (정답 처리)";
        Done = true;
    }
    public abstract void Draw(GUIStyle title, GUIStyle body, GUIStyle button);

    // Minigame clock in seconds. It stands still while a menu (settings) is open, so use it instead of Time.unscaledTime.
    public static float Now { get; private set; }
    // Beginner (non-major) runs play every minigame a quarter slower: more time on every timer, slower notes.
    public static bool Easy;
    // Game seconds shown as real seconds, so a beginner's countdown and times read true.
    protected static float Real(float gameSeconds) => Easy ? gameSeconds / .75f : gameSeconds;
    public static void Tick(float seconds) { if (!introShowing) Now += Easy ? seconds * .75f : seconds; }

    // ---- 학과 체험 (non-majors): an intro card before the game and a "real classes" line after it ----
    // The game clock stands still while the intro card is up, so timers that start with the game are not eaten.
    static bool introShowing;
    bool introDone;
    protected virtual string DefaultIntro => null;
    protected virtual string DefaultOutro => null;
    string IntroText => Theme.Intro ?? DefaultIntro;
    string OutroText => Theme.Outro ?? DefaultOutro;

    void DrawIntro(GUIStyle button)
    {
        NovelUI.Card(new Rect(130, 150, 1020, 600), NovelUI.Cream, 18, NovelUI.Mint, 2);
        NovelUI.Label(new Rect(170, 185, 940, 44), "이 학과에서는요", NovelUI.Round, 30, NovelUI.Berry, TextAnchor.MiddleCenter);
        NovelUI.Label(new Rect(200, 260, 880, 220), IntroText, NovelUI.Soft, 25, NovelUI.Plum, TextAnchor.MiddleCenter);
        NovelUI.Fill(new Rect(430, 500, 420, 36), NovelUI.Mint, 18);
        NovelUI.Label(new Rect(430, 500, 420, 36), "비전공자 모드 · 시간이 넉넉하고 힌트가 함께 나와요", NovelUI.Round, 17, NovelUI.Berry, TextAnchor.MiddleCenter);
        if (GUI.Button(new Rect(440, 600, 400, 72), "체험 시작", button)) introDone = true;
    }

    void DrawOutro()
    {
        Rect r = new Rect(170, 655, 940, 80);
        NovelUI.Card(r, NovelUI.Alpha(Color.white, .95f), 14, NovelUI.Mint, 2);
        NovelUI.Label(new Rect(r.x + 20, r.y + 6, r.width - 40, 26), "실제 수업에서는", NovelUI.Round, 17, NovelUI.Berry);
        NovelUI.Label(new Rect(r.x + 20, r.y + 32, r.width - 40, 44), OutroText, NovelUI.Soft, 17, NovelUI.Plum);
    }

    static GUIStyle face;
    protected static GUIStyle Face(GUIStyle body)
    {
        if (face == null) face = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, fontSize = 20 };
        return face;
    }
    protected static void Box(Rect rect, Color color)
    {
        GUI.color = color; GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = Color.white;
    }

    // Feedback effects shared by every game: confetti bursts, floating text, screen shake and a star result.
    class Spark { public Vector2 At, Velocity; public Color Color; public float Born; }
    class Floater { public string Text; public Vector2 At; public Color Color; public float Born; }
    readonly System.Collections.Generic.List<Spark> sparks = new System.Collections.Generic.List<Spark>();
    readonly System.Collections.Generic.List<Floater> floaters = new System.Collections.Generic.List<Floater>();
    float shakeAt = -10, doneAt = -1;

    static readonly Color[] BurstColors = { NovelUI.Pink, NovelUI.Lemon, NovelUI.Mint, NovelUI.Sky, Color.white };

    protected void Burst(Vector2 at, int count = 24)
    {
        if (!GameSettings.Effects) return;
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0, Mathf.PI * 2), speed = Random.Range(120f, 420f);
            sparks.Add(new Spark { At = at, Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) - .6f) * speed, Color = BurstColors[i % BurstColors.Length], Born = Now });
        }
    }
    protected void Popup(string text, Vector2 at, Color color) => floaters.Add(new Floater { Text = text, At = at, Color = color, Born = Now });
    protected void Shake() => shakeAt = Now;
    // Right or wrong in one call: sound, text and either confetti or a shake.
    protected void Judge(bool good, Vector2 at, string text = null)
    {
        NovelUI.Sound?.Invoke(good ? "Game/Correct|Up" : "Game/Wrong|Down");
        Popup(text ?? (good ? "좋아요!" : "앗!"), at, good ? NovelUI.Mint : NovelUI.DeepPink);
        if (good) Burst(at); else Shake();
    }

    // Games whose finished board stays on screen turn the star row off.
    protected virtual bool ShowStars => true;

    // Called by the host instead of Draw.
    public void Render(GUIStyle title, GUIStyle body, GUIStyle button)
    {
        Matrix4x4 saved = GUI.matrix;
        bool intro = !Major && !introDone && !Done && !string.IsNullOrEmpty(IntroText);
        introShowing = intro;
        if (intro) { DrawIntro(button); return; }
        if (Reviewing) { DrawReview(button); return; }
        float shake = Now - shakeAt;
        if (shake < .35f && GameSettings.Effects) GUI.matrix = saved * Matrix4x4.Translate(new Vector3(Mathf.Sin(shake * 90) * 10 * (1 - shake / .35f), 0, 0));
        Draw(title, body, button);
        GUI.matrix = saved;
        if (Reviewing) { DrawReview(button); return; }
        if (Done && doneAt < 0) { doneAt = Now; NovelUI.Sound?.Invoke(Delta == 2 ? "Game/Win|Unlock" : "Chapter"); if (Delta == 2) Burst(new Vector2(640, 460), 60); }
        if (Done && ShowStars) DrawStars();
        if (Done && ShowStars && !Major && !string.IsNullOrEmpty(OutroText) && Now - doneAt > 1.2f) DrawOutro();
        DrawEffects();
    }

    void DrawStars()
    {
        for (int i = 0; i < 3; i++)
        {
            float t = Mathf.Clamp01((Now - doneAt - .3f - i * .25f) / .25f);
            if (t <= 0) continue;
            bool lit = i <= Delta;
            float size = 70 * (1 + .4f * Mathf.Sin(t * Mathf.PI));
            NovelUI.Label(new Rect(520 + i * 120 - 40, 470 - size / 2, 140, size + 10), "★", NovelUI.Round, Mathf.RoundToInt(size), lit ? NovelUI.Lemon : NovelUI.Alpha(Color.white, .2f), TextAnchor.MiddleCenter);
        }
    }

    void DrawEffects()
    {
        if (sparks.Count == 0 && floaters.Count == 0) return;
        float now = Now;
        for (int i = sparks.Count - 1; i >= 0; i--) if (now - sparks[i].Born > 1.1f) sparks.RemoveAt(i);
        for (int i = floaters.Count - 1; i >= 0; i--) if (now - floaters[i].Born > 1f) floaters.RemoveAt(i);
        foreach (var s in sparks)
        {
            float t = now - s.Born;
            Vector2 p = s.At + s.Velocity * t + new Vector2(0, 500) * t * t;
            NovelUI.Fill(new Rect(p.x - 5, p.y - 5, 10, 10), NovelUI.Alpha(s.Color, 1 - t / 1.1f), 5);
        }
        foreach (var f in floaters)
        {
            float t = now - f.Born;
            NovelUI.Label(new Rect(f.At.x - 200, f.At.y - 30 - t * 60, 400, 50), f.Text, NovelUI.Round, 30, NovelUI.Alpha(f.Color, 1 - t), TextAnchor.MiddleCenter);
        }
    }
}

public enum MiniGameKind { Cards, Timing, Coffee, BugHunt, CircuitProbe, PriceTag, Rhythm, Route, Cashier, Tray, Molecule, Indicator, Microscope, BasePair, Stroop, Observation, Chord, Mixer, ImpactLab, Lecture }

// One faculty's words for a minigame. Fields left null keep the game's own AI-SW text.
public class MiniGameTheme
{
    public MiniGameKind Kind;
    public string Title;
    public string Place, Note;     // Background picture and the line shown in the practice menu.
    public string[][] Replies;     // [professor][Delta]
    public string[,] Pairs;        // Cards: six { term, meaning }.
    // Timing: the panel header, the code or rule line, how the counter is shown ("i = {0}"),
    // the line under the counter, the stop button, the instructions, the three level names and the verdicts.
    public string Header, Rule, Counter, Running, Button, Instructions, Hit, Near, Miss;
    public string[] Levels;
    public string[] Customers;     // Coffee: who places the second and third orders (default 동기).
    public int ImpactVariant;      // ImpactLab scenario set: 0 demo, 1 lab, 2 festival.
    // Non-majors (학과 체험): what this department does with this activity, shown on a card before the game, and how it
    // continues in real classes, shown after. Null falls back to the game's default text (MiniGame.DefaultIntro/Outro).
    public string Intro, Outro;
}

public static class MiniGames
{
    public static MiniGame Create(MiniGameTheme theme, int professor, bool practice = false, bool experienced = false)
    {
        switch (theme.Kind) {
            case MiniGameKind.Cards: return new CardMatch(theme);
            case MiniGameKind.Timing: return new LoopTiming(theme);
            case MiniGameKind.BugHunt: return new BugHunt(theme, experienced);
            case MiniGameKind.CircuitProbe: return new CircuitProbe(theme, experienced);
            case MiniGameKind.PriceTag: return new PriceTag(theme);
            case MiniGameKind.Rhythm: return new StretchRhythm(theme);
            case MiniGameKind.Route: return new RobotRoute(theme);
            case MiniGameKind.Cashier: return new ChangeMaker(theme);
            case MiniGameKind.Tray: return new PlateBalance(theme);
            case MiniGameKind.Molecule: return experienced ? (MiniGame)new BondDesigner(theme, professor) : new MoleculeBuilder(theme);
            case MiniGameKind.Indicator: return new IndicatorTest(theme);
            case MiniGameKind.Microscope: return new MicroscopeFocus(theme, experienced);
            case MiniGameKind.BasePair: return new BasePairing(theme);
            case MiniGameKind.Stroop: return new StroopTest(theme);
            case MiniGameKind.Observation: return new BehaviorCoding(theme);
            case MiniGameKind.Chord: return new ChordProgression(theme);
            case MiniGameKind.Mixer: return new MixingBoard(theme);
            case MiniGameKind.ImpactLab: return new ImpactLab(theme, professor, experienced, practice);
            case MiniGameKind.Lecture: return new Lecture(theme, professor, experienced);
            default: return new CoffeeOrder(professor, theme, practice);
        }
    }
}
