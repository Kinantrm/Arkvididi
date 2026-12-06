using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[System.Serializable]
public class QTEKey
{
    [Header("Task")]
    public string taskID = "press_space";
    public KeyCode key = KeyCode.Space;
    // QTE aktif hanya kalau tugasnya sudah DITERIMA pemain (lihat DayTaskManager.IsTaskActive)

    [Header("Waktu")]
    [Tooltip("Batas waktu menekan tombol (detik)")]
    public float duration = 3f;
    [Tooltip("Jeda acak sebelum QTE muncul setelah hari dimulai: batas MINIMUM (detik)")]
    public float startDelayMin = 1f;
    [Tooltip("Jeda acak sebelum QTE muncul setelah hari dimulai: batas MAKSIMUM (detik). Samakan dengan Min kalau tidak mau acak")]
    public float startDelayMax = 4f;

    [Header("Pengulangan per Hari")]
    [Tooltip("Jumlah kemunculan QTE ini dalam satu hari: MINIMUM. Isi 1 dan 1 untuk perilaku lama (sekali saja)")]
    public int repeatCountMin = 2;
    [Tooltip("Jumlah kemunculan QTE ini dalam satu hari: MAKSIMUM (dipilih acak tiap hari)")]
    public int repeatCountMax = 4;
    [Tooltip("Jeda acak antar kemunculan setelah berhasil menekan: MINIMUM (detik)")]
    public float repeatDelayMin = 2f;
    [Tooltip("Jeda acak antar kemunculan setelah berhasil menekan: MAKSIMUM (detik)")]
    public float repeatDelayMax = 6f;

    [Header("Suara")]
    [Tooltip("Opsional: SFX khusus untuk tombol ini saat ditekan. Kosong = pakai Press Sound global di DailyKeyTask")]
    public AudioClip pressSoundOverride;

    [Header("Posisi")]
    [Tooltip("Opsional: area khusus untuk QTE ini. Kosongkan untuk memakai Spawn Area global")]
    public RectTransform spawnAreaOverride;

    [Header("UI")]
    [Tooltip("Gambar tombol. Jadikan progress bar sebagai CHILD dari object ini")]
    public GameObject keyImage;
    [Tooltip("Image 'Fill' di dalam bar. Pivot X harus 0")]
    public RectTransform progressFill;
    [Tooltip("Opsional: untuk perubahan warna bar")]
    public Image fillImage;

    // state internal
    [HideInInspector] public int state;      // 0 = nonaktif, 1 = menunggu muncul, 2 = berjalan, 3 = selesai, 4 = cooldown (setelah gagal / sebelum muncul lagi)
    [HideInInspector] public float timer;
    [HideInInspector] public int remaining;  // sisa kemunculan yang harus berhasil hari ini
}

public class DailyKeyTask : MonoBehaviour
{
    const int Inactive = 0, Delay = 1, Running = 2, Done = 3, Cooldown = 4;

    [Header("References")]
    public DayTaskManager dayTaskManager;

    [Header("QTE List")]
    public QTEKey[] qteKeys;

    [Header("Suara (SFX)")]
    [Tooltip("SFX saat tombol QTE berhasil ditekan. Dipakai semua QTE kecuali yang punya Press Sound Override")]
    public AudioClip pressSound;
    [Tooltip("Opsional: AudioSource khusus. Kosong = dibuat otomatis")]
    public AudioSource audioSource;
    [Range(0f, 1f)]
    public float pressVolume = 0.8f;
    [Tooltip("Variasi nada acak supaya tidak monoton (1 dan 1 = tanpa variasi)")]
    public Vector2 pressPitchRange = new Vector2(0.97f, 1.03f);

    [Header("Area Spawn Posisi")]
    [Tooltip("RectTransform kosong di scene (dalam Canvas) sebagai area tempat tombol QTE boleh muncul")]
    public RectTransform spawnArea;
    [Tooltip("Jarak aman dari tepi area (unit lokal area)")]
    public Vector2 areaPadding = new Vector2(10f, 10f);
    [Tooltip("Coba hindari tumpang tindih dengan QTE lain yang sedang tampil")]
    public bool avoidOverlap = true;
    [Tooltip("Jarak minimum antar tombol saat avoid overlap")]
    public float overlapSpacing = 10f;
    public int maxPlacementAttempts = 20;

    [Header("Saat Gagal")]
    [Tooltip("Jeda acak sebelum QTE muncul lagi setelah waktu habis: MINIMUM (detik)")]
    public float retryDelayMin = 1f;
    [Tooltip("Jeda acak sebelum QTE muncul lagi setelah waktu habis: MAKSIMUM (detik)")]
    public float retryDelayMax = 2.5f;
    public UnityEvent onQTEFailed;           // opsional: suara, shake, dll.

    [Header("Warna Progress Bar")]
    public Color fullColor = new Color(0.3f, 0.85f, 0.3f);
    public Color emptyColor = new Color(0.9f, 0.2f, 0.2f);

    bool warnedNoArea;

    void OnValidate()
    {
        retryDelayMin = Mathf.Max(0f, retryDelayMin);
        retryDelayMax = Mathf.Max(retryDelayMin, retryDelayMax);

        if (qteKeys == null) return;
        foreach (QTEKey q in qteKeys)
        {
            if (q == null) continue;
            q.startDelayMin = Mathf.Max(0f, q.startDelayMin);
            q.startDelayMax = Mathf.Max(q.startDelayMin, q.startDelayMax);

            q.repeatCountMin = Mathf.Max(1, q.repeatCountMin);
            q.repeatCountMax = Mathf.Max(q.repeatCountMin, q.repeatCountMax);
            q.repeatDelayMin = Mathf.Max(0f, q.repeatDelayMin);
            q.repeatDelayMax = Mathf.Max(q.repeatDelayMin, q.repeatDelayMax);
        }
    }

    void Awake()
    {
        // Siapkan AudioSource otomatis kalau belum diisi
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();

            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = 0f;   // 2D
        }

        foreach (QTEKey q in qteKeys)
            Hide(q);
    }

    void OnEnable()
    {
        if (dayTaskManager != null)
            dayTaskManager.OnDayStarted += SetupDay;
    }

    void OnDisable()
    {
        if (dayTaskManager != null)
            dayTaskManager.OnDayStarted -= SetupDay;
    }

    void SetupDay(int day)
    {
        foreach (QTEKey q in qteKeys)
        {
            Hide(q);

            // Aktif hanya jika pemain menerima tugas ini (tugas ditolak = tidak muncul)
            if (dayTaskManager != null && dayTaskManager.IsTaskActive(q.taskID))
            {
                q.state = Delay;
                q.timer = RandomRange(q.startDelayMin, q.startDelayMax);

                // Jumlah kemunculan hari ini dipilih acak (batas atas inklusif)
                q.remaining = Random.Range(
                    Mathf.Max(1, q.repeatCountMin),
                    Mathf.Max(q.repeatCountMin, q.repeatCountMax) + 1);
            }
            else
            {
                q.state = Inactive;
            }
        }
    }

    void Update()
    {
        // Berhenti kalau ending sudah dipicu atau pemain mati
        if (EndingRules.Triggered) return;
        if (PauseMenu.IsPaused) return;
        if (PlayerHealth.Instance != null && PlayerHealth.Instance.IsDead) return;

        foreach (QTEKey q in qteKeys)
        {
            switch (q.state)
            {
                case Delay:
                case Cooldown:
                    q.timer -= Time.deltaTime;
                    if (q.timer <= 0f) Begin(q);
                    break;

                case Running:
                    UpdateRunning(q);
                    break;
            }
        }
    }

    void Begin(QTEKey q)
    {
        q.state = Running;
        q.timer = q.duration;

        PlaceRandomly(q);

        if (q.keyImage != null) q.keyImage.SetActive(true);
        SetProgress(q, 1f);
    }

    void UpdateRunning(QTEKey q)
    {
        // Tombol ditekan tepat waktu
        if (Input.GetKeyDown(q.key))
        {
            // SFX dibunyikan tiap kali QTE berhasil ditekan
            PlayPressSound(q);

            Hide(q);
            q.remaining--;

            if (q.remaining > 0)
            {
                // Masih ada kemunculan lagi hari ini: tunggu acak lalu muncul lagi
                q.state = Cooldown;
                q.timer = RandomRange(q.repeatDelayMin, q.repeatDelayMax);
                return;
            }

            // Kemunculan terakhir berhasil: tugas selesai
            q.state = Done;

            // Dipanggil paling akhir: bisa memicu pergantian hari
            // yang mereset state semua QTE lewat SetupDay.
            dayTaskManager.CompleteTask(q.taskID);
            return;
        }

        q.timer -= Time.deltaTime;
        SetProgress(q, Mathf.Clamp01(q.timer / Mathf.Max(0.01f, q.duration)));

        // Waktu habis
        if (q.timer <= 0f)
        {
            Debug.Log("QTE GAGAL: " + q.taskID);

            Hide(q);
            q.state = Cooldown;
            q.timer = RandomRange(retryDelayMin, retryDelayMax);

            // Kurangi HP (layar makin gelap)
            if (PlayerHealth.Instance != null)
                PlayerHealth.Instance.TakeDamage();

            onQTEFailed?.Invoke();
        }
    }

    // ---------- SUARA ----------

    void PlayPressSound(QTEKey q)
    {
        AudioClip clip = q.pressSoundOverride != null ? q.pressSoundOverride : pressSound;
        if (clip == null || audioSource == null) return;

        audioSource.pitch = Random.Range(pressPitchRange.x, pressPitchRange.y);
        audioSource.PlayOneShot(clip, pressVolume);
    }

    // ---------- POSISI ACAK ----------

    void PlaceRandomly(QTEKey q)
    {
        if (q.keyImage == null) return;

        RectTransform area = q.spawnAreaOverride != null ? q.spawnAreaOverride : spawnArea;
        if (area == null)
        {
            if (!warnedNoArea)
            {
                Debug.LogWarning("Spawn Area belum diisi, QTE muncul di posisi aslinya.");
                warnedNoArea = true;
            }
            return;
        }

        RectTransform rt = q.keyImage.GetComponent<RectTransform>();
        if (rt == null) return;

        Rect r = area.rect;
        Vector2 size = SizeInArea(rt, area);
        Vector2 pivot = rt.pivot;

        // Batas posisi pivot supaya seluruh gambar tetap di dalam area
        float minX = r.xMin + areaPadding.x + size.x * pivot.x;
        float maxX = r.xMax - areaPadding.x - size.x * (1f - pivot.x);
        float minY = r.yMin + areaPadding.y + size.y * pivot.y;
        float maxY = r.yMax - areaPadding.y - size.y * (1f - pivot.y);

        // Area lebih kecil dari gambar: taruh di tengah
        if (minX > maxX) minX = maxX = r.center.x;
        if (minY > maxY) minY = maxY = r.center.y;

        Vector2 chosen = new Vector2(
            Random.Range(minX, maxX),
            Random.Range(minY, maxY));

        if (avoidOverlap)
        {
            int attempts = Mathf.Max(1, maxPlacementAttempts);
            for (int i = 0; i < attempts; i++)
            {
                Vector2 candidate = new Vector2(
                    Random.Range(minX, maxX),
                    Random.Range(minY, maxY));

                chosen = candidate;
                if (!OverlapsOthers(q, candidate, size, pivot, area))
                    break;
            }
        }

        rt.position = area.TransformPoint(new Vector3(chosen.x, chosen.y, 0f));
    }

    bool OverlapsOthers(QTEKey self, Vector2 pivotPos, Vector2 size, Vector2 pivot, RectTransform area)
    {
        Rect candidate = MakeRect(pivotPos, size, pivot, overlapSpacing);

        foreach (QTEKey other in qteKeys)
        {
            if (other == self) continue;
            if (other.state != Running || other.keyImage == null || !other.keyImage.activeSelf) continue;

            RectTransform ort = other.keyImage.GetComponent<RectTransform>();
            if (ort == null) continue;

            Vector3 local = area.InverseTransformPoint(ort.position);
            Rect otherRect = MakeRect(
                new Vector2(local.x, local.y),
                SizeInArea(ort, area),
                ort.pivot,
                0f);

            if (candidate.Overlaps(otherRect)) return true;
        }

        return false;
    }

    static Rect MakeRect(Vector2 pivotPos, Vector2 size, Vector2 pivot, float margin)
    {
        Vector2 min = pivotPos - Vector2.Scale(size, pivot) - Vector2.one * margin;
        Vector2 full = size + Vector2.one * (margin * 2f);
        return new Rect(min, full);
    }

    // Ukuran gambar dalam satuan lokal spawn area
    static Vector2 SizeInArea(RectTransform rt, RectTransform area)
    {
        Vector3 s = rt.lossyScale;
        Vector3 a = area.lossyScale;

        float sx = Mathf.Approximately(a.x, 0f) ? 1f : s.x / a.x;
        float sy = Mathf.Approximately(a.y, 0f) ? 1f : s.y / a.y;

        return new Vector2(rt.rect.width * sx, rt.rect.height * sy);
    }

    static float RandomRange(float min, float max)
    {
        if (max < min) max = min;
        return Random.Range(min, max);
    }

    // ---------- UI ----------

    void SetProgress(QTEKey q, float ratio)
    {
        if (q.progressFill != null)
            q.progressFill.localScale = new Vector3(ratio, 1f, 1f);

        if (q.fillImage != null)
            q.fillImage.color = Color.Lerp(emptyColor, fullColor, ratio);
    }

    void Hide(QTEKey q)
    {
        if (q.keyImage != null)
            q.keyImage.SetActive(false);
    }
}