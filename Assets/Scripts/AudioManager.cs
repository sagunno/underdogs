using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Yarn.Unity;

//hi its sagunn here is an audio manager for ALL music + sound effects
// it spawns itself automatically from Assets/Resources/AudioManager.prefab (no scene needs a copy)!!!
// survives loads and unloads
// - Music always fades in/out

// Yarn commands (no target needed!!!): (towball is an example)
//   <<music_play towball6am>>        fade out old track, fades in new track, if its the same track it does nothing
//   <<music_play towball6am 3>>      the number is a custom fade time
//   <<music_stop>>                   fade out and stop
//   <<music_interrupt bully>>        fade out + PAUSE current track, fade in the interrupt track which is the bullies theme
//   <<music_resume>>                 fade out , fade the paused track back in from where it stopped
//   <<sfx_play positivechime>>       one-shot sound effect with a second optional argument for volume...
public class AudioManager : MonoBehaviour
{
    [Serializable]
    public class Sound
    {
        public string id;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    public static AudioManager Instance { get; private set; }

    [Header("Music (id = the name you use in yarn!!!)")]
    public Sound[] music;

    [Header("Sound effects (id = the name you use in yarn)!!!")]
    public Sound[] sfx;

    [Header("Settings")]
    [Range(0f, 1f)] public float musicVolume = 0.7f;
    [Range(0f, 1f)] public float sfxVolume = 1f;
    public float defaultFade = 1.5f;
    public float interruptFade = 0.6f;

    // where the volume sliders' values are remembered between sessions
    private const string MusicVolumeKey = "Underdogs.MusicVolume";
    private const string SfxVolumeKey = "Underdogs.SfxVolume";

    private AudioSource mainSource;
    private AudioSource interruptSource;
    private AudioSource sfxSource;

    //dictionary so yarn can read
    private readonly Dictionary<string, Sound> musicLookup = new Dictionary<string, Sound>();
    private readonly Dictionary<string, Sound> sfxLookup = new Dictionary<string, Sound>();

    private Sound currentSound;
    private string currentId;
    private bool mainPaused;
    private bool interrupted;
    private bool interruptPaused;
    private string interruptId;
    private Coroutine routine;

    //unity runs this before the first scene loads, in a build and in the editor!! so audio manager just like, always appears for ever LOL
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Spawn()
    {
        if (Instance != null)
            return;

        AudioManager prefab = Resources.Load<AudioManager>("AudioManager");
        if (prefab == null)
        {
            Debug.LogError("AudioManager prefab not found. Save it as Assets/Resources/AudioManager.prefab");
            return;
        }

        Instantiate(prefab);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        gameObject.name = "AudioManager";
        DontDestroyOnLoad(gameObject);

        // volume the player picked last time (if they never touched it, the Inspector values stay)
        musicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, musicVolume);
        sfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, sfxVolume);

        mainSource = CreateSource(true);
        interruptSource = CreateSource(true);
        sfxSource = CreateSource(false);

        Index(music, musicLookup);
        Index(sfx, sfxLookup);
    }

    private AudioSource CreateSource(bool loop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        return source;
    }

    private static void Index(Sound[] sounds, Dictionary<string, Sound> lookup)
    {
        if (sounds == null)
            return;

        foreach (Sound sound in sounds)
        {
            if (sound == null || string.IsNullOrWhiteSpace(sound.id) || sound.clip == null)
                continue;

            lookup[sound.id.Trim().ToLowerInvariant()] = sound;
        }
    }

    private static Sound Find(Dictionary<string, Sound> lookup, string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        lookup.TryGetValue(id.Trim().ToLowerInvariant(), out Sound sound);
        return sound;
    }

    public void PlayMusic(string id, float seconds = -1f)
    {
        string key = id == null ? null : id.Trim().ToLowerInvariant();

        if (key == currentId && !interrupted && mainSource.isPlaying)
            return;

        Begin(PlayRoutine(key, Fade(seconds, defaultFade)));
    }

    public void StopMusic(float seconds = -1f)
    {
        Begin(StopRoutine(Fade(seconds, defaultFade)));
    }

    public void InterruptMusic(string id, float seconds = -1f)
    {
        string key = id == null ? null : id.Trim().ToLowerInvariant();

        if (interrupted && interruptId == key)
            return;

        Begin(InterruptRoutine(key, Fade(seconds, interruptFade)));
    }

    public void ResumeMusic(float seconds = -1f)
    {
        if (!interrupted)
            return;

        Begin(ResumeRoutine(Fade(seconds, interruptFade)));
    }

    public void PlaySfx(string id, float volume = 1f)
    {
        Sound sound = Find(sfxLookup, id);
        if (sound == null)
        {
            Debug.LogWarning($"AudioManager: no sound effect named \"{id}\". Add it to the Sound effects list.");
            return;
        }

        sfxSource.PlayOneShot(sound.clip, sound.volume * sfxVolume * Mathf.Clamp01(volume));
    }

    // the settings menu sliders call these (value is 0 to 1)!!!
    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicVolumeKey, musicVolume);

        // change what is playing right now (a paused track picks the new volume up when it resumes)
        if (currentSound != null && mainSource.isPlaying)
            mainSource.volume = TargetVolume(currentSound);

        Sound interruptSound = Find(musicLookup, interruptId);
        if (interrupted && interruptSound != null && interruptSource.isPlaying)
            interruptSource.volume = TargetVolume(interruptSound);
    }

    public void SetSfxVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxVolumeKey, sfxVolume);
    }

    // yarn commands!!!

    [YarnCommand("music_play")]
    public static void MusicPlayCommand(string id, float seconds = -1f)
    {
        if (Instance != null) Instance.PlayMusic(id, seconds);
    }

    [YarnCommand("music_stop")]
    public static void MusicStopCommand(float seconds = -1f)
    {
        if (Instance != null) Instance.StopMusic(seconds);
    }

    [YarnCommand("music_interrupt")]
    public static void MusicInterruptCommand(string id, float seconds = -1f)
    {
        if (Instance != null) Instance.InterruptMusic(id, seconds);
    }

    [YarnCommand("music_resume")]
    public static void MusicResumeCommand(float seconds = -1f)
    {
        if (Instance != null) Instance.ResumeMusic(seconds);
    }

    [YarnCommand("sfx_play")]
    public static void SfxPlayCommand(string id, float volume = 1f)
    {
        if (Instance != null) Instance.PlaySfx(id, volume);
    }

    //ermm slop

    private static float Fade(float seconds, float fallback)
    {
        return seconds >= 0f ? seconds : fallback;
    }

    private float TargetVolume(Sound sound)
    {
        return sound.volume * musicVolume;
    }

    private void Begin(IEnumerator next)
    {
        if (routine != null)
            StopCoroutine(routine);

        routine = StartCoroutine(next);
    }

    private IEnumerator FadeTo(AudioSource source, float target, float seconds)
    {
        float start = source.volume;

        if (seconds <= 0f)
        {
            source.volume = target;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.unscaledDeltaTime;
            source.volume = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / seconds));
            yield return null;
        }

        source.volume = target;
    }

    private IEnumerator SilenceInterrupt(float seconds)
    {
        if (interruptSource.isPlaying)
        {
            yield return FadeTo(interruptSource, 0f, seconds);
            interruptSource.Stop();
        }

        interrupted = false;
        interruptId = null;
    }

    private IEnumerator PlayRoutine(string key, float seconds)
    {
        yield return SilenceInterrupt(seconds);

        if (mainSource.isPlaying)
            yield return FadeTo(mainSource, 0f, seconds);

        mainSource.Stop();
        mainPaused = false;

        Sound sound = Find(musicLookup, key);
        if (sound == null)
        {
            if (!string.IsNullOrEmpty(key))
                Debug.LogWarning($"AudioManager: no music named \"{key}\". Add it to the Music list."); //ermmm

            currentSound = null;
            currentId = null;
            yield break;
        }

        currentSound = sound;
        currentId = key;

        mainSource.clip = sound.clip;
        mainSource.volume = 0f;
        mainSource.Play();
        yield return FadeTo(mainSource, TargetVolume(sound), seconds);
    }

    private IEnumerator StopRoutine(float seconds)
    {
        yield return SilenceInterrupt(seconds);

        if (mainSource.isPlaying)
            yield return FadeTo(mainSource, 0f, seconds);

        mainSource.Stop();
        mainPaused = false;
        currentSound = null;
        currentId = null;
    }

    private IEnumerator InterruptRoutine(string key, float seconds)
    {
        Sound sound = Find(musicLookup, key);
        if (sound == null)
        {
            Debug.LogWarning($"AudioManager: no music named \"{key}\". Add it to the Music list.");
            yield break;
        }

        // Swap out an earlier interrupt track if there was one
        if (interruptSource.isPlaying)
        {
            yield return FadeTo(interruptSource, 0f, seconds);
            interruptSource.Stop();
        }

        // Fade the main track out and PAUSE it so it can pick up from the same spot
        if (mainSource.isPlaying)
        {
            yield return FadeTo(mainSource, 0f, seconds);
            mainSource.Pause();
            mainPaused = true;
        }

        interrupted = true;
        interruptId = key;

        interruptSource.volume = 0f;

        // same track as last time? pick up where it left off instead of restarting
        if (interruptPaused && interruptSource.clip == sound.clip)
            interruptSource.UnPause();
        else
        {
            interruptSource.clip = sound.clip;
            interruptSource.Play();
        }

        interruptPaused = false;
        yield return FadeTo(interruptSource, TargetVolume(sound), seconds);
    }

    private IEnumerator ResumeRoutine(float seconds)
    {
        if (interruptSource.isPlaying)
        {
            yield return FadeTo(interruptSource, 0f, seconds);
            interruptSource.Pause();
            interruptPaused = true;
        }

        interrupted = false;
        interruptId = null;

        if (mainPaused && currentSound != null)
        {
            mainSource.UnPause();
            mainPaused = false;
            yield return FadeTo(mainSource, TargetVolume(currentSound), seconds);
        }
    }
}
