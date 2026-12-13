using UnityEngine;

public class SoundFX : MonoBehaviour
{
    private static SoundFX instance;
    private AudioSource sfxSource;
    private AudioSource musicSource;

    [Header("Свои звуки (необязательно — перетащите mp3/wav для замены)")]
    public AudioClip customJump;
    public AudioClip customHit;

    private const string PREF_SFX_VOL = "Courier_SfxVol";
    private const string PREF_MUSIC_VOL = "Courier_MusicVol";

    public static float SfxVolume { get; private set; } = 0.85f;
    public static float MusicVolume { get; private set; } = 0.50f;

    private AudioClip hitClip;
    private AudioClip talkClip;
    private AudioClip buyClip;
    private AudioClip moneyClip;
    private AudioClip dayStartClip;
    private AudioClip dayEndClip;
    private AudioClip jumpClip;
    private AudioClip scooterLoopClip;
    private AudioClip ambientMusicClip;

    public static SoundFX Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<SoundFX>();
                if (instance == null)
                {
                    GameObject go = new GameObject("SoundFX_AutoManager");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<SoundFX>();
                }
                instance.InitAudio();
            }
            return instance;
        }
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        InitAudio();
    }


    void InitAudio()
    {
        if (sfxSource != null) return;

        SfxVolume = PlayerPrefs.GetFloat(PREF_SFX_VOL, 0.85f);
        MusicVolume = PlayerPrefs.GetFloat(PREF_MUSIC_VOL, 0.50f);

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.spatialBlend = 0f;
        sfxSource.playOnAwake = false;

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.spatialBlend = 0f;
        musicSource.loop = true;
        musicSource.playOnAwake = false;

        hitClip = MakeRealisticCrashClip();
        jumpClip = MakeSuspensionJumpClip();
        scooterLoopClip = MakeScooterMotorLoop();
        talkClip = MakeOriginalTalkClip();
        buyClip = MakeBottleClinkClip();
        moneyClip = MakePackageHandoverClip();
        dayStartClip = MakeShiftIgnitionBellClip();
        dayEndClip = MakeNightChimeEndClip();
        ambientMusicClip = MakeNightCityMusicLoop();

        musicSource.clip = ambientMusicClip;
        musicSource.volume = MusicVolume * 0.45f;
        musicSource.Play();
    }

    public static void SetSfxVolume(float v)
    {
        SfxVolume = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(PREF_SFX_VOL, SfxVolume);
    }

    public static void SetMusicVolume(float v)
    {
        MusicVolume = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(PREF_MUSIC_VOL, MusicVolume);
        if (Instance.musicSource != null)
            Instance.musicSource.volume = MusicVolume * 0.45f;
    }

    public static AudioClip GetScooterLoopClip() { return Instance.scooterLoopClip; }
    public static void PlayJump() { Instance.PlayOne(Instance.customJump != null ? Instance.customJump : Instance.jumpClip, 0.90f, Random.Range(0.96f, 1.05f)); }
    public static void PlayHit() { Instance.PlayOne(Instance.customHit != null ? Instance.customHit : Instance.hitClip, 1.00f, Random.Range(0.93f, 1.06f)); }
    public static void PlayTalk() { Instance.PlayOne(Instance.talkClip, 0.45f, Random.Range(0.90f, 1.14f)); }
    public static void PlayBuy() { Instance.PlayOne(Instance.buyClip, 0.65f, Random.Range(0.96f, 1.04f)); }
    public static void PlayMoney() { Instance.PlayOne(Instance.moneyClip, 0.80f, 1f); }
    public static void PlayDayStart() { Instance.PlayOne(Instance.dayStartClip, 0.75f, 1f); }
    public static void PlayDayEnd() { Instance.PlayOne(Instance.dayEndClip, 0.80f, 1f); }

    void PlayOne(AudioClip clip, float vol, float pitch)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.pitch = pitch;
        sfxSource.PlayOneShot(clip, vol * SfxVolume);
    }

    AudioClip MakeOriginalTalkClip()
    {
        float[] freqs = new float[] { 340f, 430f };
        int sr = 22050;
        int noteSamples = Mathf.RoundToInt(sr * 0.055f);
        int total = noteSamples * freqs.Length;
        float[] data = new float[total];

        for (int n = 0; n < freqs.Length; n++)
        {
            float f = freqs[n];
            for (int i = 0; i < noteSamples; i++)
            {
                float t = (float)i / sr;
                float localP = (float)i / noteSamples;
                float env = Mathf.Sin(Mathf.PI * Mathf.Pow(localP, 0.65f));
                float wave = Mathf.Sin(2f * Mathf.PI * f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * f * 2f * t);
                data[n * noteSamples + i] = wave * env * 0.25f;
            }
        }
        AudioClip c = AudioClip.Create("TalkOriginal", total, 1, sr, false);
        c.SetData(data, 0);
        return c;
    }
    AudioClip MakeSuspensionJumpClip()
    {
        int sr = 44100;
        int len = Mathf.RoundToInt(sr * 0.22f);
        float[] data = new float[len];
        System.Random rng = new System.Random(303);

        float bp1 = 0f;
        float bp2 = 0f;
        float lowState = 0f;

        for (int i = 0; i < len; i++)
        {
            float t = (float)i / sr;
            float n = (float)(rng.NextDouble() * 2.0 - 1.0);

            lowState += 0.045f * (n - lowState);
            float punchImpact = lowState * Mathf.Exp(-t * 55f) * 3.8f;

            float latch = (t < 0.025f)
                ? (n * 0.6f + Mathf.Sin(2f * Mathf.PI * 820f * t) * 0.4f) * Mathf.Exp(-t * 160f) * 0.75f
                : 0f;

            float sweepCut = Mathf.Lerp(0.06f, 0.34f, Mathf.Clamp01(t / 0.16f));
            bp1 += sweepCut * (n - bp1 - bp2 * 0.35f);
            bp2 += sweepCut * bp1;
            float airEnv = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.20f)) * Mathf.Exp(-t * 9f);
            float swoosh = bp1 * airEnv * 1.45f;

            float mix = punchImpact + latch + swoosh;
            data[i] = (float)System.Math.Tanh(mix * 1.35f) * 0.92f;
        }
        AudioClip c = AudioClip.Create("CleanScooterJump", len, 1, sr, false);
        c.SetData(data, 0);
        return c;
    }

    AudioClip MakeRealisticCrashClip()
    {
        int sr = 44100;
        int len = Mathf.RoundToInt(sr * 0.46f);
        float[] data = new float[len];
        System.Random rng = new System.Random(808);

        float subLp = 0f;
        float midLp = 0f;
        float hiPrev = 0f;
        float crackHold = 0f;
        int holdCounter = 0;

        for (int i = 0; i < len; i++)
        {
            float t = (float)i / sr;
            float n = (float)(rng.NextDouble() * 2.0 - 1.0);

            if (holdCounter <= 0)
            {
                crackHold = (float)(rng.NextDouble() * 2.0 - 1.0);
                holdCounter = rng.Next(4, 22);
            }
            holdCounter--;

            float transientCrack = (t < 0.014f) ? n * (1f - t / 0.014f) * 1.6f : 0f;

            subLp += 0.028f * (n - subLp);
            float bassSlam = (subLp * 3.4f + Mathf.Sin(2f * Mathf.PI * 58f * t) * 0.45f) * Mathf.Exp(-t * 19f);

            midLp += 0.22f * (crackHold - midLp);
            float bodyCrunch = midLp * Mathf.Exp(-t * 10.5f) * 1.25f;

            float highScrapes = (n - hiPrev) * 0.55f * Mathf.Exp(-t * 14f);
            hiPrev = n;

            float debris = 0f;
            if ((t > 0.05f && t < 0.075f) || (t > 0.11f && t < 0.13f) || (t > 0.18f && t < 0.195f))
                debris = highScrapes * 1.8f;

            float mix = transientCrack + bassSlam + bodyCrunch + highScrapes + debris;
            data[i] = (float)System.Math.Tanh(mix * 1.7f) * 0.95f;
        }
        AudioClip c = AudioClip.Create("HardUrbanCrash", len, 1, sr, false);
        c.SetData(data, 0);
        return c;
    }

    AudioClip MakePackageHandoverClip()
    {
        int sr = 22050;
        int len = Mathf.RoundToInt(sr * 0.38f);
        float[] data = new float[len];
        System.Random rng = new System.Random(31);
        float filt = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / sr;
            float n = (float)(rng.NextDouble() * 2.0 - 1.0);
            filt = filt * 0.8f + n * 0.2f;
            float boxThud = (filt * 0.55f + Mathf.Sin(2f * Mathf.PI * 82f * t) * 0.45f) * Mathf.Exp(-t * 26f);
            float latch = t > 0.11f
                ? (Mathf.Sin(2f * Mathf.PI * 1240f * (t - 0.11f)) + 0.5f * Mathf.Sin(2f * Mathf.PI * 1860f * (t - 0.11f)))
                  * Mathf.Exp(-(t - 0.11f) * 18f) * 0.32f
                : 0f;
            data[i] = Mathf.Clamp(boxThud + latch, -0.9f, 0.9f);
        }
        AudioClip c = AudioClip.Create("OrderDelivered", len, 1, sr, false);
        c.SetData(data, 0);
        return c;
    }

    AudioClip MakeShiftIgnitionBellClip()
    {
        int sr = 22050;
        int len = Mathf.RoundToInt(sr * 0.85f);
        float[] data = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / sr;
            float starter = t < 0.22f ? Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(55f, 110f, t / 0.22f) * t) * 0.35f : 0f;
            float bell = (Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.55f
                        + Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.30f
                        + Mathf.Sin(2f * Mathf.PI * 440f * t) * 0.15f) * Mathf.Exp(-t * 3.8f);
            data[i] = Mathf.Clamp((starter + bell) * 0.7f, -0.9f, 0.9f);
        }
        AudioClip c = AudioClip.Create("ShiftStartBell", len, 1, sr, false);
        c.SetData(data, 0);
        return c;
    }

    AudioClip MakeNightChimeEndClip()
    {
        int sr = 22050;
        int len = Mathf.RoundToInt(sr * 1.25f);
        float[] data = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / sr;
            float strike1 = (Mathf.Sin(2f * Mathf.PI * 146.8f * t) * 0.6f
                           + Mathf.Sin(2f * Mathf.PI * 293.6f * t) * 0.25f
                           + Mathf.Sin(2f * Mathf.PI * 440.0f * t) * 0.15f) * Mathf.Exp(-t * 2.8f);
            float strike2 = t > 0.42f
                ? (Mathf.Sin(2f * Mathf.PI * 110f * (t - 0.42f)) * 0.7f
                 + Mathf.Sin(2f * Mathf.PI * 220f * (t - 0.42f)) * 0.3f) * Mathf.Exp(-(t - 0.42f) * 2.4f)
                : 0f;
            data[i] = Mathf.Clamp((strike1 + strike2) * 0.65f, -0.9f, 0.9f);
        }
        AudioClip c = AudioClip.Create("NightCurfewBell", len, 1, sr, false);
        c.SetData(data, 0);
        return c;
    }

    AudioClip MakeBottleClinkClip()
    {
        int sr = 22050;
        int len = Mathf.RoundToInt(sr * 0.22f);
        float[] data = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / sr;
            float glass = (Mathf.Sin(2f * Mathf.PI * 980f * t) + 0.45f * Mathf.Sin(2f * Mathf.PI * 1480f * t)) * Mathf.Exp(-t * 26f);
            float wood = Mathf.Sin(2f * Mathf.PI * 130f * t) * Mathf.Exp(-t * 35f) * 0.4f;
            data[i] = (glass * 0.45f + wood) * 0.8f;
        }
        AudioClip c = AudioClip.Create("BarClink", len, 1, sr, false);
        c.SetData(data, 0);
        return c;
    }

    AudioClip MakeScooterMotorLoop()
    {
        int sr = 22050;
        int len = sr;
        float[] data = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / sr;
            float f = 44f;
            float pulse = Mathf.Sin(2f * Mathf.PI * f * t) * 0.50f
                        + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.30f
                        + Mathf.Sin(2f * Mathf.PI * f * 3f * t) * 0.15f
                        + Mathf.Sin(2f * Mathf.PI * f * 5f * t) * 0.05f;
            float chug = 0.82f + 0.18f * Mathf.Sin(2f * Mathf.PI * 22f * t);
            data[i] = Mathf.Clamp(pulse * 1.35f, -0.85f, 0.85f) * chug * 0.5f;
        }
        AudioClip c = AudioClip.Create("ScooterMotorLoop", len, 1, sr, false);
        c.SetData(data, 0);
        return c;
    }

    AudioClip MakeNightCityMusicLoop()
    {
        int sr = 22050;
        int durSec = 8;
        int len = sr * durSec;
        float[] data = new float[len];
        float[] bassNotes = new float[] { 55.0f, 65.41f, 73.42f, 61.74f };

        for (int i = 0; i < len; i++)
        {
            float t = (float)i / sr;
            int bar = Mathf.FloorToInt(t / 2f) % 4;
            float localT = t % 2f;
            float root = bassNotes[bar];

            float padEnv = Mathf.Sin(Mathf.PI * (localT / 2f));
            float pad = (Mathf.Sin(2f * Mathf.PI * root * t) * 0.45f
                       + Mathf.Sin(2f * Mathf.PI * root * 1.5f * t) * 0.25f
                       + Mathf.Sin(2f * Mathf.PI * root * 2.0f * t) * 0.18f) * (0.55f + 0.45f * padEnv);

            float beatT = t % 0.5f;
            float pulse = Mathf.Sin(2f * Mathf.PI * (root * 2f) * beatT) * Mathf.Exp(-beatT * 9f) * 0.18f;
            data[i] = (pad * 0.42f + pulse) * 0.65f;
        }
        AudioClip c = AudioClip.Create("NightKitayGorodLoop", len, 1, sr, false);
        c.SetData(data, 0);
        return c;
    }
}
