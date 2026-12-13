using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Background music per mood plus one-shot UI sounds. Volumes follow GameSettings.
// UI sounds live in Resources/Audio/Ui/<Name>.wav (Advance, Back, Select, Open, Close, Toggle, Hover,
// Save, Load, Up, Down, Unlock, Chapter); replacing a file with the same name swaps the sound.
public class NovelAudio : MonoBehaviour
{
    const float MusicLevel = .4f, EffectsLevel = .4f, VoiceLevel = 1f;
    // 예산을 넘으면 대사 전환 뒤 보정본 캐시를 비웁니다. float 샘플 기준 8,388,608개는 약 32 MiB입니다.
    const long MaxLeveledVoiceSamples = 8L * 1024 * 1024;
    AudioSource music, effects, voice;
    string current;
    Coroutine transition, speaking;
    AudioClip transientVoice;
    readonly Dictionary<int, AudioClip> leveledCache = new Dictionary<int, AudioClip>();
    readonly List<AudioClip> ownedLeveledClips = new List<AudioClip>();
    long leveledVoiceSamples;
    float fade;   // 0..1 crossfade between moods, multiplied by the music volume setting.
    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    void Awake()
    {
        music = gameObject.AddComponent<AudioSource>();
        effects = gameObject.AddComponent<AudioSource>();
        voice = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = effects.playOnAwake = voice.playOnAwake = false;
        music.loop = true;
        music.spatialBlend = effects.spatialBlend = voice.spatialBlend = 0;
        music.volume = 0;
    }

    void Update()
    {
        music.volume = fade * MusicLevel * GameSettings.Music;
        voice.volume = VoiceLevel * GameSettings.Voice;
    }

    // A professor's spoken line: the clips play one after another, and a new line cuts the old one off.
    public bool Speaking => speaking != null;
    public void Speak(List<AudioClip> lines)
    {
        StopVoice();
        if (lines != null && lines.Count > 0 && GameSettings.Voice > 0)
        {
            var adjusted = new List<AudioClip>(lines.Count);
            foreach (var clip in lines) adjusted.Add(LevelVoice(clip));
            speaking = StartCoroutine(SpeakAll(adjusted));
        }
    }
    public void StopVoice()
    {
        if (speaking != null) StopCoroutine(speaking);
        speaking = null;
        voice.Stop();
        ReleaseTransientVoice();
        voice.clip = null;
        if (leveledVoiceSamples > MaxLeveledVoiceSamples) ReleaseLeveledCache();
    }
    // Runtime TTS clips belong to this player, unlike Resources clips, and are already leveled on decode.
    public void SpeakTransient(AudioClip clip)
    {
        StopVoice();
        if (clip != null && GameSettings.Voice > 0)
        {
            transientVoice = clip;
            speaking = StartCoroutine(SpeakAll(new List<AudioClip> { clip }));
        }
        else if (clip != null)
        {
            Destroy(clip);
        }
    }
    void ReleaseTransientVoice()
    {
        if (transientVoice == null) return;
        if (voice != null && voice.clip == transientVoice) voice.clip = null;
        Destroy(transientVoice);
        transientVoice = null;
    }
    AudioClip LevelVoice(AudioClip clip)
    {
        if (clip == null || clip.samples < 1) return clip;
        int id = clip.GetInstanceID();
        if (leveledCache.TryGetValue(id, out AudioClip cached)) return cached != null ? cached : clip;
        var data = new float[clip.samples * clip.channels];
        if (!clip.GetData(data, 0)) return clip;
        double squares = 0;
        float peak = 0;
        foreach (float sample in data) { squares += sample * sample; peak = Mathf.Max(peak, Mathf.Abs(sample)); }
        if (peak < .00001f) { leveledCache[id] = null; return clip; }
        double rms = System.Math.Sqrt(squares / data.Length);
        // Only a modest lift for quiet speech, with headroom for decoded OGG peaks.
        float gain = Mathf.Min(1.5f, Mathf.Max(1f, (float)(.1122 / rms)), .89125f / peak);
        if (Mathf.Abs(gain - 1) < .02f) { leveledCache[id] = null; return clip; }
        for (int i = 0; i < data.Length; i++) data[i] *= gain;
        var adjusted = AudioClip.Create("Leveled professor voice", clip.samples, clip.channels, clip.frequency, false);
        adjusted.SetData(data, 0);
        leveledCache[id] = adjusted;
        ownedLeveledClips.Add(adjusted);
        leveledVoiceSamples += data.Length;
        return adjusted;
    }
    void ReleaseLeveledCache()
    {
        foreach (var clip in ownedLeveledClips)
        {
            if (clip != null) Destroy(clip);
        }
        ownedLeveledClips.Clear();
        leveledCache.Clear();
        leveledVoiceSamples = 0;
    }
    void OnDestroy()
    {
        if (voice != null) StopVoice();
        else ReleaseTransientVoice();
        ReleaseLeveledCache();
    }
    IEnumerator SpeakAll(List<AudioClip> lines)
    {
        for (int i = 0; i < lines.Count; i++)
        {
            if (i > 0) yield return new WaitForSecondsRealtime(.15f);
            voice.clip = lines[i];
            voice.Play();
            while (voice.isPlaying) yield return null;
        }
        speaking = null;
        ReleaseTransientVoice();
    }

    public void SetMood(string mood)
    {
        if (current == mood) return;
        current = mood;
        if (transition != null) StopCoroutine(transition);
        transition = StartCoroutine(ChangeMusic(mood));
    }

    IEnumerator ChangeMusic(string mood)
    {
        while (fade > 0)
        {
            fade = Mathf.MoveTowards(fade, 0, Time.unscaledDeltaTime * 1.5f);
            yield return null;
        }
        music.Stop();
        AudioClip old = music.clip;
        music.clip = Resources.Load<AudioClip>("Audio/" + mood);
        if (old != null && old != music.clip) Resources.UnloadAsset(old);
        if (music.clip == null) { Debug.LogWarning("Missing music: " + mood); yield break; }
        music.Play();
        while (fade < 1)
        {
            fade = Mathf.MoveTowards(fade, 1, Time.unscaledDeltaTime);
            yield return null;
        }
    }

    public void Play(string sound)
    {
        // "A|B" plays A, or B when A has no file yet.
        if (!clips.TryGetValue(sound, out AudioClip clip))
        {
            foreach (string name in sound.Split('|'))
                if ((clip = Resources.Load<AudioClip>("Audio/Ui/" + name) ?? Resources.Load<AudioClip>("Audio/" + name)) != null) break;
            clips[sound] = clip;
        }
        if (clip == null) return;
        float level = sound == "Hover" ? .35f : 1;
        effects.PlayOneShot(clip, level * EffectsLevel * GameSettings.Sfx);
    }
}
