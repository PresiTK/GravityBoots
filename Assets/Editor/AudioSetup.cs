using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

public static class AudioSetup
{
    const string AudioDir = "Assets/Audio";
    const string MixerPath = AudioDir + "/GameMixer.mixer";
    const string LibraryPath = "Assets/Resources/" + AudioLibrary.ResourcePath + ".asset";
    const int SampleRate = 22050;

    [MenuItem("GravityBoots/Crear audio (mezclador y sonidos)")]
    public static AudioLibrary CreateAudio()
    {
        Directory.CreateDirectory(AudioDir);
        Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath));

        var music = SaveClip("music_loop", GenerateMusic());
        var gravity = SaveClip("sfx_gravity", GenerateGravitySwitch());
        var glass = SaveClip("sfx_glass", GenerateGlassBreak());
        var death = SaveClip("sfx_death", GenerateDeath());
        var click = SaveClip("sfx_click", GenerateClick());

        var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) ?? CreateMixer();

        var library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<AudioLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }
        library.mixer = mixer;
        if (mixer != null)
        {
            library.musicGroup = Find(mixer, "Music");
            library.sfxGroup = Find(mixer, "SFX");
        }
        library.music = music;
        library.gravitySwitch = gravity;
        library.glassBreak = glass;
        library.death = death;
        library.uiClick = click;
        AssignImportedClips(library);
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
        return library;
    }

    const string ImportedDir = AudioDir + "/Imported";
    const string StepsDir = ImportedDir + "/Steps";

    [MenuItem("GravityBoots/Asignar sonidos importados (y recortar pasos)")]
    public static void AssignImportedClips()
    {
        var library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryPath);
        if (library == null)
        {
            CreateAudio();
            return;
        }
        AssignImportedClips(library);
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
    }

    static void AssignImportedClips(AudioLibrary library)
    {
        library.gravitySwitch = Imported("sfx_gravity_change.wav") ?? library.gravitySwitch;
        library.glassBreak = Imported("sfx_glass_break.wav") ?? library.glassBreak;
        library.blackHole = Imported("sfx_black_hole.wav") ?? library.blackHole;
        library.whiteHole = Imported("sfx_white_hole.wav") ?? library.whiteHole;
        library.spikeDeath = Imported("sfx_spike_death_32bit.wav") ?? Imported("sfx_spike_death_8bit.wav") ?? library.spikeDeath;
        library.air = Imported("sfx_air.wav") ?? library.air;
        library.shoot = Imported("sfx_shoot.wav") ?? library.shoot;
        library.killCell = Imported("sfx_kill_cell.wav") ?? library.killCell;
        library.blackHolePeak = FindPeak(library.blackHole);
        library.whiteHolePeak = FindPeak(library.whiteHole);

        var steps = SliceSteps(Imported("steps_full.mp3"));
        if (steps.Length > 0) library.steps = steps;
        Debug.Log($"GravityBoots: sonidos importados asignados ({library.steps?.Length ?? 0} pasos).");
    }

    static float FindPeak(AudioClip clip)
    {
        if (clip == null) return 0f;
        var data = new float[clip.samples * clip.channels];
        if (!clip.GetData(data, 0)) return 0f;
        int win = clip.frequency / 20 * clip.channels;
        int windows = data.Length / win;
        var env = new float[windows];
        int loudest = 0;
        for (int w = 0; w < windows; w++)
        {
            float sum = 0f;
            for (int i = 0; i < win; i++) sum += Mathf.Abs(data[w * win + i]);
            env[w] = sum / win;
            if (env[w] > env[loudest]) loudest = w;
        }
        int onset = loudest;
        while (onset > 0 && env[onset - 1] >= env[loudest] * 0.7f) onset--;
        return onset * 0.05f;
    }

    static AudioClip Imported(string file)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{ImportedDir}/{file}");
        return clip != null ? clip : null;
    }

    static AudioClip[] SliceSteps(AudioClip source)
    {
        if (source == null) return Array.Empty<AudioClip>();
        int channels = source.channels, rate = source.frequency;
        var raw = new float[source.samples * channels];
        if (!source.GetData(raw, 0)) return Array.Empty<AudioClip>();

        var mono = new float[source.samples];
        for (int i = 0; i < mono.Length; i++)
        {
            float sum = 0f;
            for (int c = 0; c < channels; c++) sum += raw[i * channels + c];
            mono[i] = sum / channels;
        }

        int win = rate / 100;
        int windows = mono.Length / win;
        var env = new float[windows];
        float max = 0f;
        for (int w = 0; w < windows; w++)
        {
            float sum = 0f;
            for (int i = 0; i < win; i++) sum += Mathf.Abs(mono[w * win + i]);
            env[w] = sum / win;
            max = Mathf.Max(max, env[w]);
        }

        var onsets = new System.Collections.Generic.List<int>();
        float threshold = max * 0.15f;
        int quiet = 999;
        for (int w = 0; w < windows; w++)
        {
            if (env[w] >= threshold && quiet >= 10) onsets.Add(w);
            quiet = env[w] < threshold * 0.5f ? quiet + 1 : 0;
        }

        Directory.CreateDirectory(StepsDir);
        foreach (var old in Directory.GetFiles(StepsDir, "step_*.wav"))
        {
            File.Delete(old);
            File.Delete(old + ".meta");
        }

        var clips = new AudioClip[onsets.Count];
        int maxLength = Mathf.RoundToInt(0.45f * rate), fade = Mathf.RoundToInt(0.04f * rate);
        for (int s = 0; s < onsets.Count; s++)
        {
            int start = Mathf.Max(0, (onsets[s] - 1) * win);
            int end = s + 1 < onsets.Count ? (onsets[s + 1] - 1) * win : mono.Length;
            end = Mathf.Min(end, start + maxLength);

            for (int w = onsets[s] + 5; w < end / win; w++)
                if (env[w] < max * 0.02f) { end = (w + 1) * win; break; }

            var samples = new float[end - start];
            Array.Copy(mono, start, samples, 0, samples.Length);
            for (int i = 0; i < Mathf.Min(fade, samples.Length); i++)
                samples[samples.Length - 1 - i] *= i / (float)fade;

            string path = $"{StepsDir}/step_{s:00}.wav";
            File.WriteAllBytes(path, EncodeWav(samples, rate));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            clips[s] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        return clips;
    }

    static AudioMixerGroup Find(AudioMixer mixer, string name)
    {
        foreach (var g in mixer.FindMatchingGroups(name))
            if (g.name == name) return g;
        return null;
    }

    static AudioMixer CreateMixer()
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        var editorAssembly = typeof(Editor).Assembly;
        var controllerType = editorAssembly.GetType("UnityEditor.Audio.AudioMixerController");
        var groupPathType = editorAssembly.GetType("UnityEditor.Audio.AudioGroupParameterPath");
        if (controllerType == null || groupPathType == null)
        {
            Debug.LogError("GravityBoots: no se encontró la API interna del mezclador. Crea a mano Assets/Audio/GameMixer.mixer con grupos Music y SFX.");
            return null;
        }

        var controller = controllerType.GetMethod("CreateMixerControllerAtPath", Any).Invoke(null, new object[] { MixerPath });
        var master = controllerType.GetProperty("masterGroup", Any).GetValue(controller);
        var createGroup = controllerType.GetMethod("CreateNewGroup", Any);
        var addChild = controllerType.GetMethod("AddChildToParent", Any);
        var addToView = controllerType.GetMethod("AddGroupToCurrentView", Any);
        var addExposed = controllerType.GetMethod("AddExposedParameter", Any);

        object music = createGroup.Invoke(controller, new object[] { "Music", false });
        object sfx = createGroup.Invoke(controller, new object[] { "SFX", false });
        foreach (var group in new[] { music, sfx })
        {
            addChild.Invoke(controller, new[] { group, master });
            try { addToView?.Invoke(controller, new[] { group }); }
            catch (TargetInvocationException) { }
        }

        var names = new[] { ("MasterVolume", master), ("MusicVolume", music), ("SFXVolume", sfx) };
        var guidForVolume = master.GetType().GetMethod("GetGUIDForVolume", Any);
        var exposedProp = controllerType.GetProperty("exposedParameters", Any);
        foreach (var (paramName, group) in names)
        {
            var guid = (GUID)guidForVolume.Invoke(group, null);
            var path = Activator.CreateInstance(groupPathType, group, guid);
            addExposed.Invoke(controller, new[] { path });

            var array = (Array)exposedProp.GetValue(controller);
            for (int i = 0; i < array.Length; i++)
            {
                object entry = array.GetValue(i);
                var guidField = entry.GetType().GetField("guid", Any);
                if ((GUID)guidField.GetValue(entry) != guid) continue;
                entry.GetType().GetField("name", Any).SetValue(entry, paramName);
                array.SetValue(entry, i);
            }
            exposedProp.SetValue(controller, array);
        }

        EditorUtility.SetDirty((UnityEngine.Object)controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(MixerPath);
        return AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
    }

    static AudioClip SaveClip(string name, float[] samples)
    {
        string path = $"{AudioDir}/{name}.wav";
        File.WriteAllBytes(path, EncodeWav(samples));
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    static byte[] EncodeWav(float[] samples, int sampleRate = SampleRate)
    {
        using var stream = new MemoryStream();
        using var w = new BinaryWriter(stream);
        int dataSize = samples.Length * 2;
        w.Write(new[] { 'R', 'I', 'F', 'F' });
        w.Write(36 + dataSize);
        w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
        w.Write(16);
        w.Write((short)1);
        w.Write((short)1);
        w.Write(sampleRate);
        w.Write(sampleRate * 2);
        w.Write((short)2);
        w.Write((short)16);
        w.Write(new[] { 'd', 'a', 't', 'a' });
        w.Write(dataSize);
        foreach (var s in samples) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * short.MaxValue));
        return stream.ToArray();
    }

    static float Square(float phase, float duty = 0.5f) => Mathf.Repeat(phase, 1f) < duty ? 1f : -1f;
    static float Triangle(float phase) => 1f - 4f * Mathf.Abs(Mathf.Repeat(phase, 1f) - 0.5f);
    static float NoteHz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

    static float[] GenerateMusic()
    {
        const float bpm = 110f;
        float beat = 60f / bpm;
        int bars = 8;
        int length = Mathf.RoundToInt(bars * 4 * beat * SampleRate);
        var data = new float[length];
        int[][] chords = { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 }, new[] { 55, 59, 62 } };
        var rng = new System.Random(7);

        for (int i = 0; i < length; i++)
        {
            float t = i / (float)SampleRate;
            float beats = t / beat;
            int bar = Mathf.FloorToInt(beats / 4f);
            var chord = chords[(bar / 2) % chords.Length];

            float bassT = Mathf.Repeat(beats, 1f) * beat;
            float bass = Triangle(NoteHz(chord[0] - 12) * t) * Mathf.Exp(-bassT * 3f) * 0.35f;

            int step = Mathf.FloorToInt(beats * 4f);
            int note = chord[step % 3] + (step % 6 >= 3 ? 12 : 0);
            float arpT = Mathf.Repeat(beats * 4f, 1f) * beat / 4f;
            float arp = Square(NoteHz(note) * t, 0.25f) * Mathf.Exp(-arpT * 18f) * 0.12f;

            float hatT = Mathf.Repeat(beats * 2f, 1f) * beat / 2f;
            float hat = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-hatT * 60f) * 0.05f;

            data[i] = bass + arp + hat;
        }
        return data;
    }

    static float[] GenerateGravitySwitch()
    {
        int n = (int)(0.28f * SampleRate);
        var data = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate, k = t / 0.28f;
            float freq = Mathf.Lerp(260f, 900f, k * k) * (1f + 0.03f * Mathf.Sin(t * 60f));
            phase += freq / SampleRate;
            data[i] = Square(phase, 0.5f - 0.3f * k) * (1f - k) * 0.35f;
        }
        return data;
    }

    static float[] GenerateGlassBreak()
    {
        int n = (int)(0.7f * SampleRate);
        var data = new float[n];
        var rng = new System.Random(3);
        var pings = new (float start, float freq)[10];
        for (int p = 0; p < pings.Length; p++) pings[p] = ((float)rng.NextDouble() * 0.35f, 2200f + (float)rng.NextDouble() * 3500f);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float noise = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 14f) * 0.45f;
            float tinkle = 0f;
            foreach (var (start, freq) in pings)
                if (t >= start) tinkle += Mathf.Sin(2f * Mathf.PI * freq * (t - start)) * Mathf.Exp(-(t - start) * 25f) * 0.12f;
            data[i] = noise + tinkle;
        }
        return data;
    }

    static float[] GenerateDeath()
    {
        int n = (int)(0.75f * SampleRate);
        var data = new float[n];
        var rng = new System.Random(11);
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate, k = t / 0.75f;
            phase += Mathf.Lerp(420f, 55f, k) / SampleRate;
            float tone = Square(phase) * (1f - k) * 0.3f;
            float crunch = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 9f) * 0.35f;
            data[i] = tone + crunch;
        }
        return data;
    }

    static float[] GenerateClick()
    {
        int n = (int)(0.07f * SampleRate);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            data[i] = Square(880f * t) * Mathf.Exp(-t * 45f) * 0.3f;
        }
        return data;
    }
}
