using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Plays a click sound on EVERY button in the game (scene buttons and code-made ones).
/// Nothing to add to the scene: it starts itself, survives scene changes, and finds new buttons automatically.
/// The sound file is Assets/Resources/ButtonClick.mp3
/// </summary>
public class ButtonSound : MonoBehaviour
{
    const string ClipName = "ButtonClick";   // file name inside a Resources folder, without .mp3
    [Range(0f, 1f)] public float volume = 1f;

    static ButtonSound _instance;
    public static ButtonSound Instance
    {
        get
        {
            if (_instance == null) new GameObject("ButtonSound").AddComponent<ButtonSound>();
            return _instance;
        }
    }

    AudioSource source;
    AudioClip clip;
    readonly HashSet<int> hooked = new HashSet<int>();   // buttons that already have the sound
    float nextScan;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { var _ = Instance; }

    void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
        DontDestroyOnLoad(gameObject);

        clip = Resources.Load<AudioClip>(ClipName);
        if (clip == null) Debug.LogWarning("ButtonSound: put the click sound at Assets/Resources/" + ClipName + ".mp3");

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;   // plain 2D sound
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy() { SceneManager.sceneLoaded -= OnSceneLoaded; }

    void Start() { ScanScene(); }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) { ScanScene(); }

    void Update()
    {
        if (Time.unscaledTime < nextScan) return;   // also re-check once a second for buttons created later
        nextScan = Time.unscaledTime + 1f;
        ScanScene();
    }

    void ScanScene()
    {
#if UNITY_2022_2_OR_NEWER
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
        Button[] buttons = FindObjectsOfType<Button>(true);
#endif
        foreach (Button b in buttons) Hook(b);
    }

    public void Hook(Button b)
    {
        if (b == null || !hooked.Add(b.GetInstanceID())) return;
        b.onClick.AddListener(Play);
    }

    public void Play()
    {
        if (clip != null) source.PlayOneShot(clip, volume);
    }
}