using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using static UnityEngine.EventSystems.EventTrigger;


public class SoundManager : MonoBehaviour
{    private class ActiveSound
    {
        public AudioSource Speaker { get; }
        public Coroutine Fade { get; set; }
        public bool IsPaused { get; set; }
        public SoundData Data { get; }
        public SoundData.SoundCategory Category => Data.Category;

        public ActiveSound(AudioSource speaker, SoundData data)
        {
            Speaker = speaker;
            Data = data;
        }
    }
    [System.Serializable]
    private struct VolumeParam
    {
        public SoundData.SoundCategory category;
        public string parameterName;
    } // This is how we pair SoundCategories with their respective exposed Audio Mixer parameter.
    [SerializeField] private VolumeParam[] volumeParams;
    private readonly Dictionary<SoundData.SoundCategory, string> volumeParameters = new(); // Gets filled in during Awake().

    public static SoundManager Instance { get; private set; }

    [Header("Audio Mixer")]
    [Tooltip("The main Audio Mixer")]
    [SerializeField] AudioMixer audioMixer;
    [Header("Audio Mixer Groups")]
    [Tooltip("This is the master slider")]
    [SerializeField] AudioMixerGroup masterGroup;
    [Tooltip("Mixer group UI sounds are routed to. Controlled by the UI volume slider.")]
    [SerializeField] AudioMixerGroup uiGroup;
    [Tooltip("Mixer group game sounds are routed to. Controlled by the game volume slider.")]
    [SerializeField] AudioMixerGroup gameGroup;
    [Tooltip("Mixer group music sounds are routed to. Controlled by the music volume slider.")]
    [SerializeField] AudioMixerGroup musicGroup;
    [Tooltip("Mixer group ambience sounds are routed to. Controlled by the ambience volume slider.")]
    [SerializeField] AudioMixerGroup ambienceGroup;
    [Tooltip("Mixer group voice sounds are routed to. Controlled by the voice volume slider.")]
    [SerializeField] AudioMixerGroup voiceGroup;
    [Header("Settings")]
    [Tooltip("When the number of active sounds reaches this value, PlaySound() removes entries whose speaker is null")]
    [SerializeField] int dictionaryCleanupThreshold = 40;
    [Tooltip("The prefab to be used as the Audio Source for sounds. Needs an AudioSource")]

    public GameObject audioSpeakerPrefab;
    private readonly Dictionary<int, ActiveSound> activeSpeakersDictionary = new();
    private readonly Dictionary<SoundData, float> soundDataDictionary = new();
    private int id = 1;
    private readonly List<int> idsToRemove = new();
    private readonly List<int> idsToUpdate = new();
    private int numberOfInstances;

    // -- Specialty Methods -- //
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Debug.LogWarning("[SoundManager] Multiple instances were created. Destroying duplicate instance.");
            Destroy(gameObject);
            return;
        }
        
        PairCategoryWithVolParameter();
        StartErrorChecking();
    }

    // -- Main Methods -- //
    /// <summary>
    /// Plays sound (2D).
    /// </summary>
    /// <param name="data">The SoundData scriptable object that defines the category, volume,loop behavior, pitch, 3D settings, and cooldown.</param>
    /// <returns>A <see cref="SoundHandler"/> to pass to <see cref="StopSound(SoundHandler)"/> later. Returns default on failure.</returns>
    public SoundHandler PlaySound(SoundData data, float fadeInDuration = 0)
    {
        if (data == null) { Debug.LogError("[SoundManager] PlaySound() was called with a null SoundData."); return default; }
        return PlayClip(data, data.GetClip(), fadeInDuration);
    }
    /// <summary>
    /// Plays a specific sound (2D). 
    /// </summary>
    /// <param name="data">The SoundData scriptable object that defines the category, volume,loop behavior, pitch, 3D settings, and cooldown.</param>
    /// <param name="index">Index of clip in SoundData's clip array.</param>
    /// <returns>A <see cref="SoundHandler"/> to pass to <see cref="StopSound(SoundHandler)"/> later. Returns default on failure.</returns>
    public SoundHandler PlaySound(SoundData data, int index, float fadeInDuration = 0)
    {
        if (data == null) { Debug.LogError("[SoundManager] PlaySound() was called with a null SoundData."); return default; }
        return PlayClip(data, data.GetClip(index), fadeInDuration);
    }
    /// <summary>
    /// Plays sound at a 3D location.
    /// </summary>
    /// <param name="data">The SoundData scriptable object that defines the category, volume,loop behavior, pitch, 3D settings, and cooldown.</param>
    /// <param name="position">The Vector3 for the origin of this 3D sound.</param>
    /// <returns>A <see cref="SoundHandler"/> to pass to <see cref="StopSound(SoundHandler)"/> later. Returns default on failure.</returns>
    public SoundHandler PlaySound(SoundData data, Vector3 position, float fadeInDuration = 0)
    {
        if (data == null) { Debug.LogError("[SoundManager] PlaySound() was called with a null SoundData."); return default; }
        return PlayClip(data, data.GetClip(), fadeInDuration, position);
    }
    /// <summary>
    /// Plays a specific sound at a 3d location.
    /// </summary>
    /// <param name="data">The SoundData scriptable object that defines the category, volume,loop behavior, pitch, 3D settings, and cooldown.</param>
    /// <param name="index">Index of clip in SoundData's clip array.</param>
    /// <param name="position">The Vector3 for the origin of this 3D sound.</param>
    /// <returns>A <see cref="SoundHandler"/> to pass to <see cref="StopSound(SoundHandler)"/> later. Returns default on failure.</returns>
    public SoundHandler PlaySound(SoundData data, int index, Vector3 position, float fadeInDuration = 0)
    {
        if (data == null) { Debug.LogError("[SoundManager] PlaySound() was called with a null SoundData."); return default; }
        return PlayClip(data, data.GetClip(index), fadeInDuration, position);
    }
    /// <summary>
    /// Plays a sound at a 3d location and follow a transform.
    /// </summary>
    /// <param name="data">The SoundData scriptable object that defines the category, volume,loop behavior, pitch, 3D settings, and cooldown.</param>
    /// <param name="toFollow">The transform the sound should become paranted to.</param>
    /// <returns>A <see cref="SoundHandler"/> to pass to <see cref="StopSound(SoundHandler)"/> later. Returns default on failure.</returns>
    public SoundHandler PlaySound(SoundData data, Transform toFollow, float fadeInDuration = 0)
    {
        if (data == null) { Debug.LogError("[SoundManager] PlaySound() was called with a null SoundData."); return default; }
        return PlayClip(data, data.GetClip(), fadeInDuration, toFollow: toFollow);
    }
    /// <summary>
    /// Plays a specific sound at a 3d location and follow a transform.
    /// </summary>
    /// <param name="data">The SoundData scriptable object that defines the category, volume,loop behavior, pitch, 3D settings, and cooldown.</param>
    /// <param name="index">Index of clip in SoundData's clip array.</param>
    /// <param name="toFollow">The transform the sound should become paranted to.</param>
    /// <returns>A <see cref="SoundHandler"/> to pass to <see cref="StopSound(SoundHandler)"/> later. Returns default on failure.</returns>
    public SoundHandler PlaySound(SoundData data, int index, Transform toFollow, float fadeInDuration = 0)
    {
        if (data == null) { Debug.LogError("[SoundManager] PlaySound() was called with a null SoundData."); return default; }
        return PlayClip(data, data.GetClip(index), fadeInDuration, toFollow: toFollow);
    }

    /// <summary>
    /// Pauses a specific sound.
    /// </summary>
    /// <param name="handler">The SoundHandler of the speaker you want to pause.</param>
    public void PauseSound(SoundHandler handler)
    {
        PauseState(true, id: handler.Id);
    }
    /// <summary>
    /// Pauses all sounds in a specific category.
    /// </summary>
    /// <param name="category">The category you want to pause.</param>
    public void PauseSound(SoundData.SoundCategory category)
    {
        PauseState(true, category: category);
    }
    /// <summary>
    /// Pauses all sounds started through SoundManager.
    /// </summary>
    public void PauseSound()
    {
        PauseState(true);
    }

    /// <summary>
    /// Resumes a specific paused sound.
    /// </summary>
    /// <param name="handler">The SoundHandler of the speaker you want to resume.</param>
    public void ResumeSound(SoundHandler handler)
    {
        PauseState(false, id: handler.Id);
    }
    /// <summary>
    /// Resumes all paused sounds in a specific category.
    /// </summary>
    /// <param name="category">The category you want to resume.</param>
    public void ResumeSound(SoundData.SoundCategory category)
    {
        PauseState(false, category: category);
    }
    /// <summary>
    /// Resumes all paused sounds started through SoundManager.
    /// </summary>
    public void ResumeSound()
    {
        PauseState(false);
    }

    /// <summary>
    /// Stops a specific sound.
    /// </summary>
    /// <param name="handler">The struct which contains the ID for the sound.</param>
    public void StopSound(SoundHandler handler, float fadeDuration = 0)
    {
        if (handler.Id == 0) { Debug.Log("[SoundManager] There's a sound trying to be stopped but SoundHandler was never set."); }
        if (activeSpeakersDictionary.ContainsKey(handler.Id)) 
        { 
            StopClip(fadeDuration, id: handler.Id); 
        }
        else 
        { 
            Debug.LogWarning($"[SoundManager] {handler.Id} appears to be an invalid Id as it is not in the activeSpeakersDictionary. Was it already stopped?"); 
        }
    }
    /// <summary>
    /// Stops all sounds belonging to a specific category.
    /// </summary>
    /// <param name="category">The group of sounds we want to stop.</param>
    public void StopSound(SoundData.SoundCategory category, float fadeDuration = 0) { StopClip( fadeDuration, category: category); }
    /// <summary>
    /// Stops all currently playing sounds started through SoundManager.
    /// </summary>
    public void StopSound(float fadeDuration = 0) { StopClip(fadeDuration); }

    // -- Supplemental Methods -- //
    /// <summary>
    /// Removes entries with null speakers from the active speakers dictionary.
    /// </summary>
    private void DictionaryCleanup()
    {
        idsToRemove.Clear();
        foreach (var pair in activeSpeakersDictionary)
        {
            if (pair.Value.Speaker == null)
            {
                Debug.LogWarning("[SoundManager] The speaker is null and was removed from the dictionary activeSpeakersDictionary. You should find out how that happened.");
                idsToRemove.Add(pair.Key);
            }
        }
        for (int i = 0; i < idsToRemove.Count; i++)
        {
            activeSpeakersDictionary.Remove(idsToRemove[i]);
        }
    }
    /// <summary>
    /// Returns the mixer group for the given sound category.
    /// </summary>
    /// <param name="category">The assigned category in the SoundData file.</param>
    /// <returns>Audio Mixer Group</returns>
    private AudioMixerGroup GetCategoryGroup(SoundData.SoundCategory category)
    {
        switch (category)
        {
            case SoundData.SoundCategory.Ambience: return ambienceGroup;
            case SoundData.SoundCategory.Game: return gameGroup;
            case SoundData.SoundCategory.Master: return masterGroup;
            case SoundData.SoundCategory.Music: return musicGroup;
            case SoundData.SoundCategory.UI: return uiGroup;
            case SoundData.SoundCategory.Voice: return voiceGroup;
            default:
                Debug.LogError($"[SoundManager] No mixer group for {category}.");
                return null;
        }
    }
    /// <summary>
    /// Provides a quick count on the number of active <paramref name="data"/> instances there are.
    /// </summary>
    /// <param name="data">The SoundData scriptable object that defines the category, volume,loop behavior, pitch, 3D settings, and cooldown.</param>
    /// <returns>Number of instances in activeSpeakersDictionary which match <paramref name="data"/></returns>
    private int GetCurrentInstances(SoundData data)
    {
        numberOfInstances = 0;
        foreach (var sound in activeSpeakersDictionary.Values)
        {
            if (sound.Data == data) { numberOfInstances++; }
        }
        return numberOfInstances;
    }
    /// <summary>
    /// Populate the dictionary with sound category , exposed parameter name so we can look it up later when SetVolume() is used.
    /// </summary>
    private void PairCategoryWithVolParameter()
    {
        foreach (var p in volumeParams)
        {
            volumeParameters[p.category] = p.parameterName;
        }
    }
    /// <summary>
    /// This is designed to be the single location for the logic for playing sound.
    /// </summary>
    /// <param name="data">The SoundData scriptable object that defines the clip, volume, pitch, and loop behavior.</param>
    /// <param name="clip">The audio clip to play.</param>
    /// <param name="position">The Vector3 for the origin of this 3D sound.</param>
    /// <param name="toFollow">The transform the sound should become paranted to.</param>
    /// <returns>A <see cref="SoundHandler"/> to pass to <see cref="StopSound(SoundHandler)"/> later. Returns default on failure.</returns>
    private SoundHandler PlayClip(SoundData data, AudioClip clip, float fadeInDuration, Vector3? position = null, Transform toFollow = null)
    {
        if (clip == null) { return default; } // we don't need to log this as it's already logged but we do need to prevent renting objects with null clips.
        if (data.Is3d && !position.HasValue && toFollow == null) { Debug.LogWarning("[SoundManager] PlaySound() was called for a 3D audio but no position nor transform was passed into PlaySound(). Playing as 2D."); }
        if (!data.Is3d && (position.HasValue || toFollow != null)) { Debug.LogWarning("[SoundManager] PlaySound() was called for a 2D audio but no position nor a transform was passed into PlaySound(). Playing as 2D."); }
        if (activeSpeakersDictionary.Count >= dictionaryCleanupThreshold) { DictionaryCleanup(); } // trying to find nulls in the dictionary.
        if (soundDataDictionary.TryGetValue(data, out float lastPlayed) && Time.unscaledTime - lastPlayed < data.Cooldown)
        {
            Debug.LogWarning($"[SoundManager] Not playing {data.name} because of cooldown.");
            return default;
        }
        if (data.MaxInstances <= GetCurrentInstances(data))
        {
            Debug.LogWarning($"[SoundManager] Not playing {data.name} because the number of max instances have been reached.");
            return default;
        }
        GameObject speakerObject = PoolManager.Instance.Rent(audioSpeakerPrefab);
        AudioSource speaker = speakerObject.GetComponent<AudioSource>();
        SoundHandler handler = new(id);
        activeSpeakersDictionary.Add(handler.Id, new ActiveSound(speaker, data));
        soundDataDictionary[data] = Time.unscaledTime;
        id++;

        // -- Data to assign
        speaker.volume = fadeInDuration > 0f ? 0f : data.Volume;
        speaker.clip = clip;        
        speaker.pitch = data.GetPitch();
        speaker.loop = data.Loop;
        speaker.outputAudioMixerGroup = GetCategoryGroup(data.Category);
        if ((position.HasValue || toFollow != null) && data.Is3d ) // if it's 3d
        {
            if (toFollow != null)
            {
                speakerObject.transform.SetParent(toFollow, false);
                speakerObject.transform.localPosition = Vector3.zero;
            }
            else
            {
                speakerObject.transform.position = position.Value;
            }
            speaker.spatialBlend = 1f;
            speaker.maxDistance = data.MaxDistance;
            speaker.minDistance = data.MinDistance;
            speaker.rolloffMode = data.RolloffMode;
        }
        else
        {
            speaker.spatialBlend = 0f;
        }
        speaker.Play();
        if(fadeInDuration > 0f) { activeSpeakersDictionary[handler.Id].Fade = StartCoroutine(FadeSound(0f, data.Volume,fadeInDuration,handler)); }
        if (!data.Loop) { StartCoroutine(ReturnWhenDone(handler.Id, speaker)); }
        return handler;
    }
    /// <summary>
    /// Pauses or resumes tracked sounds that match the given filters and updates their paused state.
    /// </summary>
    /// <param name="toPause">Pauses if true, resumes if false.</param>
    /// <param name="id">If passed in, only affects the sound associated with this ID.</param>
    /// <param name="category">If passed in, only affects sounds in this category.</param>
    /// <remarks>
    /// Filters are optional and combine: pass either one, both, or neither.
    /// With neither, every tracked sound is affected.
    /// Entries with null speakers are removed along the way.
    /// </remarks>
    private void PauseState(bool toPause, int? id = null, SoundData.SoundCategory? category = null)
    {
        idsToUpdate.Clear();
        idsToRemove.Clear();

        foreach (var pair in activeSpeakersDictionary)
        {
            if (pair.Value.Speaker == null)
            {
                Debug.LogWarning("[SoundManager] The speaker is null and was removed from the dictionary activeSpeakersDictionary. You should find out how that happened.");
                idsToRemove.Add(pair.Key);
                continue;
            }
            if (id.HasValue && pair.Key != id.Value) { continue; } // looks for the specific Id.
            if (category.HasValue && pair.Value.Category != category.Value) { continue; } // looks for the specific category.

            if (toPause) 
            { 
                pair.Value.Speaker.Pause(); 
            }
            else 
            { 
                pair.Value.Speaker.UnPause(); 
            }
            idsToUpdate.Add(pair.Key);
        }
        for (int i = 0; i < idsToRemove.Count; i++) // This is only if we find a null speaker.
        {
            activeSpeakersDictionary.Remove(idsToRemove[i]);
        }
        for (int i = 0; i < idsToUpdate.Count; i++)
        {
            activeSpeakersDictionary[idsToUpdate[i]].IsPaused = toPause;
        }
    }
    /// <summary>
    /// Sets the speaker's pitch to the desired value.
    /// </summary>
    /// <param name="handler">The SoundHandler of the speaker you want to change.</param>
    /// <param name="pitchValue">The pitch to set, clamped between .1f - 3f.</param>
    public void SetPitch(SoundHandler handler, float pitchValue)
    {
        if (activeSpeakersDictionary.TryGetValue(handler.Id, out var value))
        {
            value.Speaker.pitch = Mathf.Clamp(pitchValue,.1f,3f);
        }
        else
        {
            Debug.LogWarning("[SoundManager] Trying to SetPitch for an Id that isn't in the activeSpeakersDictionary.");
        }
    }
    /// <summary>
    /// Sets a category's mixer volume from a 0-1 slider value (converted to decibels).
    /// </summary>
    /// <param name="category">The sound category whose mixer volume to change</param>
    /// <param name="sliderValue">Linear slider value from 0 to 1. Clamped to a 0.0001 minimum and converted to decibels.</param>
    public void SetVolume(SoundData.SoundCategory category, float sliderValue)
    {
        if (!volumeParameters.TryGetValue(category, out string parameterName))
        {
            Debug.LogError($"[SoundManager] Whoa whoa whoa. We are trying to SetVolume for {category} but it's not in the dictionary. Is there no entry for volumeParams?");
        }
        float clamped = Mathf.Clamp(sliderValue, 0.0001f, 1f);
        audioMixer.SetFloat(parameterName, Mathf.Log10(clamped) * 20f);
    }
    /// <summary>
    /// Sets the speaker's volume to the desired value.
    /// </summary>
    /// <param name="handler">The SoundHandler of the speaker you want to change.</param>
    /// <param name="volumeValue">The volume to set, clamped to 0-1.</param>
    public void SetVolume(SoundHandler handler, float volumeValue)
    {
        if(activeSpeakersDictionary.TryGetValue(handler.Id, out var value))
        {
            value.Speaker.volume = Mathf.Clamp01(volumeValue);
        }
        else
        {
            Debug.LogWarning("[SoundManager] Trying to SetVolume for an Id that isn't in the activeSpeakersDictionary.");
        }             
    }
    /// <summary>
    /// Basic error checks to make sure things are set up correctly.
    /// </summary>
    private void StartErrorChecking()
    {
        if (audioMixer == null) { Debug.LogError("[SoundManager] The audioMixer is null. Assign something to it in the inspector."); }
        if (ambienceGroup == null) { Debug.LogError("[SoundManager] The ambienceGroup is null. Assign something to it in the inspector."); }
        if (gameGroup == null) { Debug.LogError("[SoundManager] The gameGroup is null. Assign something to it in the inspector."); }
        if (masterGroup == null) { Debug.LogError("[SoundManager] The masterGroup is null. Assign something to it in the inspector."); }
        if (musicGroup == null) { Debug.LogError("[SoundManager] The musicGroup is null. Assign something to it in the inspector."); }
        if (uiGroup == null) { Debug.LogError("[SoundManager] The uiGroup is null. Assign something to it in the inspector."); }
        if (voiceGroup == null) { Debug.LogError("[SoundManager] The voiceGroup is null. Assign something to it in the inspector."); }

        // Makes sure every category is in the enum and checks that:
        //
        // It has an entry in volumeParameters.
        // That entry's name is an exposed mixer parameter.
        // GetCategoryGroup has a case for it.
        foreach (SoundData.SoundCategory category in System.Enum.GetValues(typeof(SoundData.SoundCategory)))
        {
            if (!volumeParameters.TryGetValue(category, out string parameterName))
                Debug.LogError($"[SoundManager] No volumeParams entry for {category}.");
            else if (!audioMixer.GetFloat(parameterName, out _))
                Debug.LogError($"[SoundManager] '{parameterName}' is not an exposed mixer parameter.");

            GetCategoryGroup(category); // already logs if there's no case
        }


    }
    /// <summary>
    /// This is designed to be the single location for the logic for stopping sound.
    /// Stops tracked sounds that match the given filters and removes them from the active speakers dictionary.
    /// </summary>
    /// <param name="id">If passed in, will stop the specific sound associated with this ID.</param>
    /// <param name="category">If passed in, will stop all sounds for this category.</param>
    /// <remarks>
    /// Filters are optional and combine: pass either one, both, or neither.
    /// With one filter, every sound matching it is stopped. With both, a sound must match both.
    /// With neither, every tracked sound is stopped.
    /// Entries with null speakers are removed along the way.
    /// </remarks>
    private void StopClip(float fadeOutDuration, int? id = null, SoundData.SoundCategory? category = null)
    {
        idsToRemove.Clear();
        foreach (var pair in activeSpeakersDictionary)
        {
            if (pair.Value.Speaker == null)
            {
                Debug.LogWarning("[SoundManager] The speaker is null and was removed from the dictionary activeSpeakersDictionary. You should find out how that happened.");
                idsToRemove.Add(pair.Key);
                continue;
            }
            if (id.HasValue && pair.Key != id.Value) { continue; } // Looks for the ID to do a StopSoundByID type thing.
            if (category.HasValue && pair.Value.Category != category.Value) { continue; } // Looks for the category to do a StopSoundByCategory type thing.
            if (fadeOutDuration > 0f && !pair.Value.IsPaused)
            {
                if (pair.Value.Fade != null) { StopCoroutine(pair.Value.Fade); }
                pair.Value.Fade = StartCoroutine(FadeSound(pair.Value.Speaker.volume, 0f, fadeOutDuration, new SoundHandler(pair.Key)));
                continue;
            }
            pair.Value.Speaker.Stop();
            PoolManager.Instance.PutBack(pair.Value.Speaker.gameObject);
            idsToRemove.Add(pair.Key);
        }
        for (int i = 0; i < idsToRemove.Count; i++)
        {
            activeSpeakersDictionary.Remove(idsToRemove[i]);
        }
    }

    // -- Coroutines -- //
    /// <summary>
    /// Fades the desired sound.
    /// </summary>
    /// <param name="startVolume">The volume we want the fade to start at.</param>
    /// <param name="endVolume">The volume we want the fade to end at.</param>
    /// <param name="fadeDuration">The time it takes to go from <paramref name="startVolume"/> to <paramref name="endVolume"/>.</param>
    /// <param name="handler">The SoundHandler of the speaker you want to fade.</param>
    private IEnumerator FadeSound(float startVolume, float endVolume, float fadeDuration, SoundHandler handler)
    {
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            if (!activeSpeakersDictionary.TryGetValue(handler.Id, out var entry)) { yield break; } // dobule checking it's still here.
            if (entry.Speaker == null)
            {
                activeSpeakersDictionary.Remove(handler.Id);
                Debug.LogWarning($"[SoundManager] trying to Fade In handler.id {handler.Id} but was null. Removed from activeSpeakersDictionary.");
                yield break;
            }
            if (!entry.IsPaused) { elapsed += Time.unscaledDeltaTime; }
            entry.Speaker.volume = Mathf.Lerp(startVolume, endVolume, elapsed / fadeDuration);
            yield return null;
        }
        if (endVolume <= 0f && activeSpeakersDictionary.TryGetValue(handler.Id, out var finished) && finished.Speaker != null)
        {
            finished.Speaker.Stop();
            PoolManager.Instance.PutBack(finished.Speaker.gameObject);
            activeSpeakersDictionary.Remove(handler.Id);
        }
    }
    private IEnumerator ReturnWhenDone(int id, AudioSource speaker)
    {
        yield return new WaitUntil(() =>
                !activeSpeakersDictionary.TryGetValue(id, out var entry)  // checks if StopClip() removed it
                || (!speaker.isPlaying && !entry.IsPaused && Application.isFocused)); // checks if it's paused.

        // If StopClip() already removed this entry, it's been handled.
        if (!activeSpeakersDictionary.ContainsKey(id)) yield break;

        activeSpeakersDictionary.Remove(id);
        PoolManager.Instance.PutBack(speaker.gameObject);
    }

    // -- Queries -- //
    /// <summary>
    /// Determines if a speaker is currently playing sound.
    /// </summary>
    /// <param name="handler">The SoundHandler of the speaker you want to check.</param>
    /// <returns>True if not paused and is playing. False otherwise.</returns>
    public bool IsPlaying(SoundHandler handler)
    {
        if (activeSpeakersDictionary.TryGetValue(handler.Id, out var value))
        {
            if (!value.IsPaused && value.Speaker.isPlaying) { return true; }  
            else { return false; }
        }
        else
        {
            return false;
        }             
    }

}
