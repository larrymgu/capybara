using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public static bool IsOver => Instance != null && Instance.over;

    public int killsToWin = 20;
    public int scoreFontSize = 32;
    public int bigFontSize = 110;
    public int subFontSize = 48;

    [Header("Audio")]
    public AudioClip music;
    [Range(0f, 1f)] public float musicVolume = 0.5f;
    public AudioClip splat;
    [Range(0f, 1f)] public float splatVolume = 1f;
    public AudioClip winSound;
    public AudioClip loseSound;
    [Range(0f, 1f)] public float endSoundVolume = 1f;

    public int Score { get; private set; }

    AudioSource musicSource, sfxSource;

    bool over;
    Text scoreText, bigText, subText;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        BuildUI();
        SetupAudio();
        if (FindAnyObjectByType<GrassField>() == null) new GameObject("Grass").AddComponent<GrassField>();
        RefreshScore();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void SetupAudio()
    {
#if UNITY_EDITOR
        if (music == null) music = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/music.mp3");
        if (splat == null) splat = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/splat.mp3");
        if (winSound == null) winSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/win.mp3");
        if (loseSound == null) loseSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/lose.mp3");
#endif
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.clip = music;
        musicSource.loop = true;
        musicSource.volume = musicVolume;
        musicSource.spatialBlend = 0f;
        musicSource.playOnAwake = false;
        musicSource.ignoreListenerPause = true;
        if (music != null) musicSource.Play();

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.spatialBlend = 0f;
        sfxSource.playOnAwake = false;
    }

    public void PlaySplat()
    {
        if (splat != null && sfxSource != null) sfxSource.PlayOneShot(splat, splatVolume);
    }

    public void AddKill()
    {
        if (over) return;
        Score++;
        RefreshScore();
        if (Score >= killsToWin) Win();
    }

    public void GameOver()
    {
        if (over) return;
        over = true;
        bigText.text = "GAME OVER!";
        subText.text = "Score: " + Score;
        bigText.gameObject.SetActive(true);
        subText.gameObject.SetActive(true);
        PlayEndSound(loseSound);
    }

    void Win()
    {
        over = true;
        bigText.text = "YOU WIN!";
        bigText.gameObject.SetActive(true);
        PlayEndSound(winSound);
    }

    void PlayEndSound(AudioClip clip)
    {
        if (clip != null && sfxSource != null) sfxSource.PlayOneShot(clip, endSoundVolume);
    }

    void RefreshScore() => scoreText.text = "Score: " + Score;

    void BuildUI()
    {
        GameObject canvasGo = new GameObject("UI Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        scoreText = MakeText(canvas.transform, "Score", font, scoreFontSize, TextAnchor.UpperLeft,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -20), new Vector2(600, 60));
        bigText = MakeText(canvas.transform, "Big Message", font, bigFontSize, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1600, 160));
        subText = MakeText(canvas.transform, "Final Score", font, subFontSize, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(1200, 80));
        bigText.gameObject.SetActive(false);
        subText.gameObject.SetActive(false);
    }

    static Text MakeText(Transform parent, string name, Font font, int size, TextAnchor align,
        Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        Text t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }
}
