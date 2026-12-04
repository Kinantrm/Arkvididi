using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[System.Serializable]
public class QTEKey
{
    [Header("Task")]
    public string taskID = "press_space";
    public KeyCode key = KeyCode.Space;
    [Tooltip("QTE ini aktif mulai hari ke berapa (menumpuk di hari berikutnya)")]
    public int startDay = 2;

    [Header("Waktu")]
    [Tooltip("Batas waktu menekan tombol (detik)")]
    public float duration = 3f;
    [Tooltip("Jeda sebelum QTE muncul setelah hari dimulai (detik)")]
    public float startDelay = 1f;

    [Header("UI")]
    [Tooltip("Gambar tombol. Jadikan progress bar sebagai CHILD dari object ini")]
    public GameObject keyImage;
    [Tooltip("Image 'Fill' di dalam bar. Pivot X harus 0")]
    public RectTransform progressFill;
    [Tooltip("Opsional: untuk perubahan warna bar")]
    public Image fillImage;

    // state internal
    [HideInInspector] public int state;      // 0 = nonaktif, 1 = menunggu muncul, 2 = berjalan, 3 = selesai, 4 = cooldown setelah gagal
    [HideInInspector] public float timer;
}

public class DailyKeyTask : MonoBehaviour
{
    const int Inactive = 0, Delay = 1, Running = 2, Done = 3, Cooldown = 4;

    [Header("References")]
    public DayTaskManager dayTaskManager;

    [Header("QTE List")]
    public QTEKey[] qteKeys;

    [Header("Saat Gagal")]
    [Tooltip("Jeda sebelum QTE muncul lagi setelah waktu habis (detik)")]
    public float retryDelay = 1.5f;
    public UnityEvent onQTEFailed;           // opsional: suara, shake, dll.

    [Header("Warna Progress Bar")]
    public Color fullColor = new Color(0.3f, 0.85f, 0.3f);
    public Color emptyColor = new Color(0.9f, 0.2f, 0.2f);

    void Awake()
    {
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

            if (day >= q.startDay)
            {
                q.state = Delay;
                q.timer = q.startDelay;
            }
            else
            {
                q.state = Inactive;
            }
        }
    }

    void Update()
    {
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

        if (q.keyImage != null) q.keyImage.SetActive(true);
        SetProgress(q, 1f);
    }

    void UpdateRunning(QTEKey q)
    {
        // Tombol ditekan tepat waktu
        if (Input.GetKeyDown(q.key))
        {
            q.state = Done;
            Hide(q);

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
            q.timer = retryDelay;

            onQTEFailed?.Invoke();
        }
    }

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