using UnityEngine;

public enum Sfx { GravitySwitch, GlassBreak, Death, UiClick, BlackHole, WhiteHole, SpikeDeath, Air, Shoot, KillCell }
public enum VolumeChannel { Master, Music, Sfx }

public class AudioManager : MonoBehaviour
{
    const string PrefPrefix = "GravityBoots.Volume.";

    static AudioManager instance;
    AudioLibrary library;
    AudioSource musicSource;
    AudioSource sfxSource;
    AudioSource stepSource;
    int lastStep = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var library = Resources.Load<AudioLibrary>(AudioLibrary.ResourcePath);
        if (library == null) return;

        var go = new GameObject("AudioManager");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<AudioManager>();
        instance.library = library;

        instance.musicSource = go.AddComponent<AudioSource>();
        instance.musicSource.outputAudioMixerGroup = library.musicGroup;
        instance.musicSource.clip = library.music;
        instance.musicSource.loop = true;
        instance.musicSource.playOnAwake = false;

        instance.sfxSource = go.AddComponent<AudioSource>();
        instance.sfxSource.outputAudioMixerGroup = library.sfxGroup;
        instance.sfxSource.playOnAwake = false;

        instance.stepSource = go.AddComponent<AudioSource>();
        instance.stepSource.outputAudioMixerGroup = library.sfxGroup;
        instance.stepSource.playOnAwake = false;
    }

    void Start()
    {
        foreach (VolumeChannel channel in System.Enum.GetValues(typeof(VolumeChannel)))
            ApplyVolume(channel, GetVolume(channel));
        if (musicSource.clip != null) musicSource.Play();
    }

    public static void PlaySfx(Sfx sfx, float volume = 1f)
    {
        if (instance == null) return;
        var clip = instance.ClipFor(sfx);
        if (clip != null) instance.sfxSource.PlayOneShot(clip, volume);
    }

    public static void PlaySynced(Sfx sfx, float clipTime)
    {
        if (instance == null) return;
        var clip = instance.ClipFor(sfx);
        if (clip == null || clipTime >= clip.length) return;
        var source = instance.SyncedSource(sfx);
        source.Stop();
        source.clip = clip;
        source.loop = false;
        source.volume = 1f;
        instance.fadingIn.Remove(source);
        source.time = Mathf.Max(0f, clipTime);
        source.Play();
        instance.fading.Remove(source);
    }

    public static bool IsSyncedPlaying(Sfx sfx) =>
        instance != null && instance.synced.TryGetValue(sfx, out var s) && !instance.fading.ContainsKey(s) &&
        (s.isPlaying || instance.pausedSynced.Contains(s));

    public static void StopSynced(Sfx sfx, float fade = 0.15f)
    {
        if (instance == null || !instance.synced.TryGetValue(sfx, out var source)) return;
        instance.pausedSynced.Remove(source);
        instance.fadingIn.Remove(source);
        if (!source.isPlaying) return;
        instance.fading[source] = Mathf.Max(0.01f, fade);
    }

    public static void SetLoop(Sfx sfx, bool on, float fade = 0.25f)
    {
        if (instance == null) return;
        if (!on)
        {
            StopSynced(sfx, fade);
            return;
        }
        var clip = instance.ClipFor(sfx);
        if (clip == null) return;
        var source = instance.SyncedSource(sfx);
        instance.fading.Remove(source);
        if (!source.isPlaying && !instance.pausedSynced.Contains(source))
        {
            source.clip = clip;
            source.loop = true;
            source.volume = 0f;
            source.Play();
        }
        instance.fadingIn[source] = Mathf.Max(0.01f, fade);
    }

    readonly System.Collections.Generic.Dictionary<AudioSource, float> fadingIn = new();
    readonly System.Collections.Generic.Dictionary<Sfx, AudioSource> synced = new();
    readonly System.Collections.Generic.Dictionary<AudioSource, float> fading = new();
    readonly System.Collections.Generic.HashSet<AudioSource> pausedSynced = new();

    AudioSource SyncedSource(Sfx sfx)
    {
        if (synced.TryGetValue(sfx, out var source)) return source;
        source = gameObject.AddComponent<AudioSource>();
        source.outputAudioMixerGroup = library.sfxGroup;
        source.playOnAwake = false;
        synced[sfx] = source;
        return source;
    }

    void Update()
    {
        foreach (var source in synced.Values)
        {
            if (GamePause.IsPaused && source.isPlaying) { source.Pause(); pausedSynced.Add(source); }
            else if (!GamePause.IsPaused && pausedSynced.Remove(source)) source.UnPause();
        }

        if (fadingIn.Count > 0 && !GamePause.IsPaused)
        {
            var full = new System.Collections.Generic.List<AudioSource>();
            foreach (var pair in fadingIn)
            {
                pair.Key.volume += Time.unscaledDeltaTime / pair.Value;
                if (pair.Key.volume >= 1f) full.Add(pair.Key);
            }
            foreach (var source in full) fadingIn.Remove(source);
        }

        if (fading.Count == 0) return;
        var done = new System.Collections.Generic.List<AudioSource>();
        foreach (var pair in fading)
        {
            pair.Key.volume -= Time.unscaledDeltaTime / pair.Value;
            if (pair.Key.volume <= 0f) done.Add(pair.Key);
        }
        foreach (var source in done)
        {
            source.Stop();
            source.volume = 1f;
            fading.Remove(source);
        }
    }

    public static float PeakTime(Sfx sfx)
    {
        if (instance == null) return 0f;
        switch (sfx)
        {
            case Sfx.BlackHole: return instance.library.blackHolePeak;
            case Sfx.WhiteHole: return instance.library.whiteHolePeak;
            default: return 0f;
        }
    }

    public static void PlayStep(float volume = 0.7f)
    {
        if (instance == null) return;
        var steps = instance.library.steps;
        if (steps == null || steps.Length == 0) return;
        int i = Random.Range(0, steps.Length);
        if (steps.Length > 1 && i == instance.lastStep) i = (i + 1) % steps.Length;
        instance.lastStep = i;
        if (steps[i] == null) return;
        instance.stepSource.pitch = Random.Range(0.92f, 1.08f);
        instance.stepSource.PlayOneShot(steps[i], volume);
    }

    public static float GetVolume(VolumeChannel channel) => PlayerPrefs.GetFloat(PrefPrefix + channel, 0.8f);

    public static void SetVolume(VolumeChannel channel, float linear)
    {
        linear = Mathf.Clamp01(linear);
        PlayerPrefs.SetFloat(PrefPrefix + channel, linear);
        if (instance != null) instance.ApplyVolume(channel, linear);
    }

    public static void SaveVolumes() => PlayerPrefs.Save();

    void ApplyVolume(VolumeChannel channel, float linear)
    {
        if (library == null || library.mixer == null) return;
        float db = linear > 0.0001f ? 20f * Mathf.Log10(linear) : -80f;
        library.mixer.SetFloat(ParameterFor(channel), db);
    }

    string ParameterFor(VolumeChannel channel)
    {
        switch (channel)
        {
            case VolumeChannel.Music: return library.musicParameter;
            case VolumeChannel.Sfx: return library.sfxParameter;
            default: return library.masterParameter;
        }
    }

    AudioClip ClipFor(Sfx sfx)
    {
        switch (sfx)
        {
            case Sfx.GravitySwitch: return library.gravitySwitch;
            case Sfx.GlassBreak: return library.glassBreak;
            case Sfx.Death: return library.death;
            case Sfx.BlackHole: return library.blackHole;
            case Sfx.WhiteHole: return library.whiteHole;
            case Sfx.Air: return library.air;
            case Sfx.Shoot: return library.shoot;
            case Sfx.KillCell: return library.killCell;
            case Sfx.SpikeDeath: return library.spikeDeath != null ? library.spikeDeath : library.death;
            default: return library.uiClick;
        }
    }
}
