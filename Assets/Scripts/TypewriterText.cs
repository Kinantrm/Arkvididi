using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

// Pasang di object TextMeshPro. Teks tersembunyi sampai Play() dipanggil
// (EndingScreen memanggilnya setelah fade in selesai).
[RequireComponent(typeof(TMP_Text))]
public class TypewriterText : MonoBehaviour
{
    [Header("Kecepatan")]
    [Tooltip("Jumlah huruf per detik. Kecil = lambat dan dramatis")]
    [SerializeField] private float charsPerSecond = 30f;
    [Tooltip("Jeda tambahan setelah tanda baca . , ! ? : ;")]
    [SerializeField] private float punctuationPause = 0.25f;
    [Tooltip("Jeda sebelum teks ini mulai diketik (detik)")]
    [SerializeField] private float startDelay = 0f;

    [Header("Suara Ketik (SFX)")]
    [Tooltip("Satu atau beberapa suara pendek (tik). Kalau lebih dari satu, dipilih acak. Kosong = tanpa suara")]
    [SerializeField] private AudioClip[] typeSounds;
    [Tooltip("Opsional: AudioSource khusus. Kosong = dibuat otomatis")]
    [SerializeField] private AudioSource audioSource;
    [Range(0f, 1f)]
    [SerializeField] private float soundVolume = 0.5f;
    [Tooltip("Variasi nada acak supaya tidak terdengar monoton (1 dan 1 = tanpa variasi)")]
    [SerializeField] private Vector2 pitchRange = new Vector2(0.95f, 1.05f);
    [Tooltip("Suara dibunyikan tiap berapa huruf. 1 = tiap huruf, 2 = tiap dua huruf")]
    [Min(1)]
    [SerializeField] private int playEveryNChars = 2;

    [Header("Opsional")]
    [Tooltip("Object (misalnya tombol Retry / Main Menu) yang baru muncul setelah teks ini selesai diketik")]
    [SerializeField] private GameObject[] showAfterTyping;
    [Tooltip("Dipanggil tiap huruf muncul, untuk efek tambahan lain")]
    public UnityEvent onCharTyped;

    public bool IsDone { get; private set; }

    private TMP_Text tmp;
    private Coroutine routine;
    private int soundCounter;

    private void Awake()
    {
        tmp = GetComponent<TMP_Text>();

        // Siapkan AudioSource otomatis kalau ada suara tapi belum ada sumbernya
        if (typeSounds != null && typeSounds.Length > 0 && audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();

            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = 0f;   // 2D, tidak terpengaruh posisi
        }
    }

    private void OnEnable()
    {
        // Sembunyikan teks dan objek tambahan setiap kali panel dinyalakan
        if (tmp == null) tmp = GetComponent<TMP_Text>();

        routine = null;
        IsDone = false;
        soundCounter = 0;
        tmp.maxVisibleCharacters = 0;
        SetExtras(false);
    }

    public void Play()
    {
        if (!isActiveAndEnabled) return;

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(TypeRoutine());
    }

    // Tampilkan seluruh teks seketika (dipanggil saat pemain skip)
    public void Complete()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        tmp.maxVisibleCharacters = int.MaxValue;
        Finish();
    }

    private IEnumerator TypeRoutine()
    {
        tmp.ForceMeshUpdate();
        int total = tmp.textInfo.characterCount;

        if (startDelay > 0f)
            yield return new WaitForSecondsRealtime(startDelay);

        float delay = 1f / Mathf.Max(1f, charsPerSecond);

        for (int i = 1; i <= total; i++)
        {
            tmp.maxVisibleCharacters = i;

            char c = tmp.textInfo.characterInfo[i - 1].character;
            if (!char.IsWhiteSpace(c))
            {
                PlayTypeSound();
                onCharTyped?.Invoke();
            }

            yield return new WaitForSecondsRealtime(delay);

            if (punctuationPause > 0f && IsPause(c))
                yield return new WaitForSecondsRealtime(punctuationPause);
        }

        routine = null;
        tmp.maxVisibleCharacters = int.MaxValue;
        Finish();
    }

    private void PlayTypeSound()
    {
        if (audioSource == null || typeSounds == null || typeSounds.Length == 0) return;

        soundCounter++;
        if (soundCounter % Mathf.Max(1, playEveryNChars) != 0) return;

        AudioClip clip = typeSounds[Random.Range(0, typeSounds.Length)];
        if (clip == null) return;

        audioSource.pitch = Random.Range(pitchRange.x, pitchRange.y);
        audioSource.PlayOneShot(clip, soundVolume);
    }

    private static bool IsPause(char c)
    {
        return c == '.' || c == ',' || c == '!' || c == '?' || c == ':' || c == ';';
    }

    private void Finish()
    {
        IsDone = true;
        SetExtras(true);
    }

    private void SetExtras(bool visible)
    {
        if (showAfterTyping == null) return;

        foreach (GameObject go in showAfterTyping)
        {
            if (go != null) go.SetActive(visible);
        }
    }
}