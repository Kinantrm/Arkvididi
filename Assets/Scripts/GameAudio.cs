using System;
using UnityEngine;

// Suara ambient yang selalu ada selama game (keyboard, AC, jam dinding)
// + SFX pop up tawaran. Ambient mengecil saat transisi hari menutup layar,
// dan kembali normal saat transisi membuka layar ke hari baru.
public class GameAudio : MonoBehaviour
{
    [Serializable]
    public class AmbientLoop
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.4f;
        [HideInInspector] public AudioSource source;
    }

    [Header("Referensi")]
    [SerializeField] private DayTaskManager dayTaskManager;
    [SerializeField] private DayTransition transition;

    [Header("Suara Ambient (loop)")]
    [SerializeField] private AmbientLoop[] ambientLoops;

    [Header("SFX Pop Up Tawaran")]
    [SerializeField] private AudioClip offerSound;
    [Range(0f, 1f)] [SerializeField] private float offerVolume = 0.8f;

    [Header("Perubahan Volume Saat Transisi")]
    [Tooltip("Pengali volume ambient saat transisi (0.15 = tinggal 15%)")]
    [Range(0f, 1f)] [SerializeField] private float duckMultiplier = 0.15f;
    [Tooltip("Lama volume mengecil saat layar menutup (detik)")]
    [SerializeField] private float duckFadeTime = 0.6f;
    [Tooltip("Lama volume kembali normal saat layar membuka (detik)")]
    [SerializeField] private float restoreFadeTime = 1.2f;
    [Tooltip("Awal game ambient mulai kecil lalu naik saat layar pertama terbuka")]
    [SerializeField] private bool startDucked = true;

    private AudioSource sfxSource;
    private float multiplier = 1f;
    private float target = 1f;
    private bool wasPaused;

    private void Awake()
    {
        sfxSource = CreateSource();

        foreach (AmbientLoop loop in ambientLoops)
        {
            if (loop == null || loop.clip == null) continue;

            loop.source = CreateSource();
            loop.source.clip = loop.clip;
            loop.source.loop = true;
        }

        if (startDucked && transition != null)
        {
            multiplier = duckMultiplier;
            target = duckMultiplier;
        }

        ApplyVolumes();
    }

    private void Start()
    {
        foreach (AmbientLoop loop in ambientLoops)
        {
            if (loop != null && loop.source != null)
                loop.source.Play();
        }
    }

    private void OnEnable()
    {
        if (transition != null)
        {
            transition.OnCoverStart += Duck;
            transition.OnRevealStart += Restore;
        }

        if (dayTaskManager != null)
        {
            dayTaskManager.OnOfferShown += PlayOffer;
            dayTaskManager.OnDayStarted += HandleDayStarted;
        }
    }

    private void OnDisable()
    {
        if (transition != null)
        {
            transition.OnCoverStart -= Duck;
            transition.OnRevealStart -= Restore;
        }

        if (dayTaskManager != null)
        {
            dayTaskManager.OnOfferShown -= PlayOffer;
            dayTaskManager.OnDayStarted -= HandleDayStarted;
        }
    }

    private void Update()
    {
        // Ambient ikut berhenti saat pause
        bool paused = PauseMenu.IsPaused;
        if (paused != wasPaused)
        {
            wasPaused = paused;
            foreach (AmbientLoop loop in ambientLoops)
            {
                if (loop == null || loop.source == null) continue;
                if (paused) loop.source.Pause();
                else loop.source.UnPause();
            }
        }

        // Ending dipicu: ambient diredam sampai hilang
        float goal = EndingRules.Triggered ? 0f : target;

        float time = goal < multiplier ? duckFadeTime : restoreFadeTime;
        float speed = 1f / Mathf.Max(0.01f, time);
        multiplier = Mathf.MoveTowards(multiplier, goal, speed * Time.unscaledDeltaTime);

        ApplyVolumes();
    }

    private void Duck()    { target = duckMultiplier; }
    private void Restore() { target = 1f; }

    // Cadangan: kalau hari sudah mulai, volume pasti normal
    private void HandleDayStarted(int day)
    {
        if (transition == null || !transition.IsPlaying)
            target = 1f;
    }

    private void PlayOffer()
    {
        if (offerSound != null)
            sfxSource.PlayOneShot(offerSound, offerVolume);
    }

    private void ApplyVolumes()
    {
        foreach (AmbientLoop loop in ambientLoops)
        {
            if (loop != null && loop.source != null)
                loop.source.volume = loop.volume * multiplier;
        }
    }

    private AudioSource CreateSource()
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = false;
        s.spatialBlend = 0f;
        return s;
    }
}
