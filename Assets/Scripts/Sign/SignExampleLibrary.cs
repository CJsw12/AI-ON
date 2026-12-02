using System;
using System.Collections.Generic;

[Serializable]
public sealed class SignExampleFrame
{
    public double t;
    public string handedness;
    public float[] landmarks;
}

[Serializable]
public sealed class SignExample
{
    public string label, video;
    public float fps;
    public int width, height;
    public double duration;
    public SignExampleFrame[] frames;

    public SignExampleFrame FrameAt(double seconds)
    {
        if (frames == null || frames.Length == 0 || double.IsNaN(seconds) || seconds < 0 || seconds > duration) return null;
        int lo = 0, hi = frames.Length - 1;
        if (seconds < frames[0].t) return null;
        while (lo < hi) { int mid = (lo + hi + 1) / 2; if (frames[mid].t <= seconds) lo = mid; else hi = mid - 1; }
        return frames[lo];
    }
    public bool HandRange(out double start, out double end)
    {
        start = end = 0; bool found = false;
        if (frames == null) return false;
        foreach (var frame in frames)
            if (frame != null && frame.landmarks != null && frame.landmarks.Length == 63)
            { if (!found) start = frame.t; end = frame.t; found = true; }
        return found;
    }
    // The hand frame nearest the middle of the hand range: shown while the video has no hand on screen.
    public SignExampleFrame Representative()
    {
        double start, end; if (!HandRange(out start, out end)) return null;
        SignExampleFrame best = null; double mid = (start + end) / 2, gap = double.MaxValue;
        foreach (var frame in frames)
            if (frame != null && frame.landmarks != null && frame.landmarks.Length == 63 && Math.Abs(frame.t - mid) < gap) { best = frame; gap = Math.Abs(frame.t - mid); }
        return best;
    }
}

public sealed class SignExampleLibrary
{
    readonly Dictionary<string, SignExample> examples = new Dictionary<string, SignExample>();
    public const string FingerGuide = "1지 검지 · 2지 중지 · 3지 약지 · 4지 소지 · 5지 엄지";
    public static string Description(string label)
    {
        switch (label)
        {
            case "ㅂ": return "오른 주먹의 1·2·3·4지를 펴서 붙여 손바닥이 밖으로 손끝이 위로 향하게 세운다.";
            case "ㅇ": return "손바닥이 밖으로 향하게 펴서 세운 오른손의 1·5지 끝을 맞대어 동그라미를 만들어 보인다.";
            case "ㅎ": return "오른 주먹의 5지를 펴서 바닥이 밖으로 향하게 세운다.";
            case "ㄹ": return "오른 주먹의 1·2·3지를 펴서 벌려 손끝이 왼쪽으로 손등이 밖으로 향하게 한다.";
            case "ㅅ": return "오른 주먹의 1·2지를 펴서 벌려 등이 밖으로 끝이 아래로 향하게 한다.";
            default: return null;
        }
    }
    public void Register(string label, string videoFile, SignExample example)
    {
        if (string.IsNullOrEmpty(label) || string.IsNullOrEmpty(videoFile) || example == null) throw new ArgumentException("예시 정보가 없습니다.");
        example.label = label; example.video = videoFile; examples[label] = example;
    }
    public SignExample Get(string label) { SignExample value; return label != null && examples.TryGetValue(label, out value) ? value : null; }
    public bool HasVideo(string label) { return Get(label) != null; }
}
