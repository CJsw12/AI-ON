$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$cs = "using System;`nusing System.Reflection;`n" + (Get-Content (Join-Path $repo 'Assets/Scripts/NovelAudio.cs') -Raw -Encoding UTF8)
# Windows PowerShell's in-memory C# compiler predates these syntax-only C# 7 forms.
$cs = $cs.Replace('public bool Speaking => speaking != null;', 'public bool Speaking { get { return speaking != null; } }')
$cs = $cs.Replace('if (leveledCache.TryGetValue(id, out AudioClip cached))', 'AudioClip cached; if (leveledCache.TryGetValue(id, out cached))')
$cs = $cs.Replace('if (!clips.TryGetValue(sound, out AudioClip clip))', 'AudioClip clip; if (!clips.TryGetValue(sound, out clip))')
$stubs = @'
namespace UnityEngine
{
    public class Object
    {
        public int DestroyCalls;
        public bool DestroyedWhileAttached;
        public static void Destroy(Object value)
        {
            if (value == null) return;
            var clip = value as AudioClip;
            if (clip != null && AudioSource.Last != null && AudioSource.Last.clip == clip) clip.DestroyedWhileAttached = true;
            value.DestroyCalls++;
        }
    }
    public class GameObject { public T AddComponent<T>() where T : new() { return new T(); } }
    public class Coroutine
    {
        public IEnumerator Routine;
        public Coroutine(IEnumerator routine) { Routine = routine; }
    }
    public class MonoBehaviour : Object
    {
        public GameObject gameObject = new GameObject();
        protected Coroutine StartCoroutine(IEnumerator routine)
        {
            var coroutine = new Coroutine(routine);
            routine.MoveNext();
            return coroutine;
        }
        protected void StopCoroutine(Coroutine coroutine) { if (coroutine != null) coroutine.Routine = null; }
    }
    public class AudioClip : Object
    {
        static int nextId;
        readonly int id = ++nextId;
        public int samples, channels, frequency, GetDataCalls;
        public float SampleValue = .1f;
        public AudioClip(int sampleCount, int channelCount, int hz) { samples = sampleCount; channels = channelCount; frequency = hz; }
        public int GetInstanceID() { return id; }
        public bool GetData(float[] data, int offset)
        {
            GetDataCalls++;
            for (int i = 0; i < data.Length; i++) data[i] = SampleValue;
            return true;
        }
        public bool SetData(float[] data, int offset) { return true; }
        public static AudioClip Create(string name, int sampleCount, int channelCount, int hz, bool stream) { return new AudioClip(sampleCount, channelCount, hz); }
    }
    public class AudioSource
    {
        public static AudioSource Last;
        AudioClip current;
        public AudioSource() { Last = this; }
        public bool playOnAwake, loop, isPlaying;
        public float volume, spatialBlend;
        public AudioClip clip { get { return current; } set { current = value; } }
        public void Stop() { isPlaying = false; }
        public void Play() { isPlaying = true; }
        public void PlayOneShot(AudioClip clip, float volume) { }
    }
    public static class Mathf
    {
        public static float Min(float a, float b) { return Math.Min(a, b); }
        public static float Min(float a, float b, float c) { return Math.Min(a, Math.Min(b, c)); }
        public static float Max(float a, float b) { return Math.Max(a, b); }
        public static float Abs(float value) { return Math.Abs(value); }
        public static float MoveTowards(float current, float target, float maxDelta) { return Math.Abs(target - current) <= maxDelta ? target : current + Math.Sign(target - current) * maxDelta; }
    }
    public static class Time { public static float unscaledDeltaTime = .016f; }
    public class WaitForSecondsRealtime { public WaitForSecondsRealtime(float seconds) { } }
    public static class Resources
    {
        public static T Load<T>(string path) where T : class { return null; }
        public static void UnloadAsset(Object asset) { }
    }
    public static class Debug { public static void LogWarning(string message) { } }
}
public static class GameSettings { public static float Music = 1, Voice = 1, Sfx = 1; }
public static class NovelAudioChecks
{
    static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    static WeakReference PlayUnadjustedAndStop(NovelAudio audio, UnityEngine.AudioSource voice)
    {
        var clip = new UnityEngine.AudioClip(4, 1, 44100);
        clip.SampleValue = .5f;
        audio.Speak(new List<UnityEngine.AudioClip> { clip });
        Require(voice.clip == clip && clip.GetDataCalls == 1, "unadjusted source should play unchanged");
        audio.Speak(new List<UnityEngine.AudioClip> { clip });
        Require(voice.clip == clip && clip.GetDataCalls == 1, "unadjusted result should be cached without another sample scan");
        var weak = new WeakReference(clip);
        audio.StopVoice();
        Require(clip.DestroyCalls == 0, "unadjusted source must not be destroyed");
        return weak;
    }
    public static void Run()
    {
        var audio = new NovelAudio();
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(NovelAudio).GetMethod("Awake", flags).Invoke(audio, null);
        var voice = (UnityEngine.AudioSource)typeof(NovelAudio).GetField("voice", flags).GetValue(audio);
        var small = new UnityEngine.AudioClip(4, 1, 44100);
        audio.Speak(new List<UnityEngine.AudioClip> { small });
        var adjusted = voice.clip;
        Require(adjusted != null && adjusted != small, "quiet voice should keep its corrected clip");
        audio.Speak(new List<UnityEngine.AudioClip> { small });
        Require(voice.clip == adjusted && small.GetDataCalls == 1, "under-budget correction should be reused");

        var unadjusted = PlayUnadjustedAndStop(audio, voice);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Require(!unadjusted.IsAlive, "unadjusted cache must not retain the source asset");

        // One stereo clip just beyond the 32 MiB float-sample budget.
        var large = new UnityEngine.AudioClip(4 * 1024 * 1024 + 1, 2, 44100);
        audio.Speak(new List<UnityEngine.AudioClip> { large });
        var largeAdjusted = voice.clip;
        Require(largeAdjusted != null && largeAdjusted != large, "large voice should be corrected before playback");
        var tts = new UnityEngine.AudioClip(4, 1, 44100);
        audio.SpeakTransient(tts);
        Require(adjusted.DestroyCalls == 1 && largeAdjusted.DestroyCalls == 1, "over-budget corrected clips should be released after stopping playback");
        Require(!adjusted.DestroyedWhileAttached && !largeAdjusted.DestroyedWhileAttached, "corrected clips must be detached before destruction");
        Require(small.DestroyCalls == 0 && large.DestroyCalls == 0, "source resource clips must not be destroyed");
        Require(voice.clip == tts && tts.DestroyCalls == 0, "eviction must preserve the new TTS clip");
        audio.StopVoice();
        Require(tts.DestroyCalls == 1 && voice.clip == null, "stopping should release the TTS clip exactly once");
        audio.Speak(new List<UnityEngine.AudioClip> { small });
        var replay = voice.clip;
        Require(replay != null && replay != adjusted && replay != small && small.GetDataCalls == 2,
            "캐시 정리 후 같은 대사를 재생하면 보정본을 다시 만들어야 합니다.");
        audio.Speak(new List<UnityEngine.AudioClip> { small });
        Require(voice.clip == replay && small.GetDataCalls == 2, "새 보정본을 재사용해야 합니다.");
        typeof(NovelAudio).GetMethod("OnDestroy", flags).Invoke(audio, null);
        Require(replay.DestroyCalls == 1 && !replay.DestroyedWhileAttached, "새 보정본도 분리 후 한 번만 해제해야 합니다.");
        Require(adjusted.DestroyCalls == 1 && largeAdjusted.DestroyCalls == 1 && tts.DestroyCalls == 1, "cleanup must not double-destroy released clips");

        var interrupted = new NovelAudio();
        typeof(NovelAudio).GetMethod("Awake", flags).Invoke(interrupted, null);
        var pending = new UnityEngine.AudioClip(4, 1, 44100);
        interrupted.SpeakTransient(pending);
        typeof(NovelAudio).GetField("voice", flags).SetValue(interrupted, null);
        typeof(NovelAudio).GetMethod("OnDestroy", flags).Invoke(interrupted, null);
        Require(pending.DestroyCalls == 1, "음성 출력이 먼저 사라져도 합성 음성을 해제해야 합니다.");
    }
}
'@
Add-Type -TypeDefinition ($cs + "`n" + $stubs) -ErrorAction Stop
[NovelAudioChecks]::Run()
Write-Host 'NovelAudio cache reuse, budget eviction, source ownership and TTS cleanup passed'
