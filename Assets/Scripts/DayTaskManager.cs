using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[System.Serializable]
public class DailyPlan
{
    [Tooltip("ID tugas tambahan hari ini (harus sama dengan taskID di HoldBall / QTE). Kosongkan kalau hari ini tidak ada tawaran")]
    public string taskID;
    [TextArea(2, 5)]
    [Tooltip("Deskripsi yang tampil di note tawaran dan di note yang menempel")]
    public string description;
}

[System.Serializable]
public class TaskData
{
    public string taskID;
    public string description;
    public bool isCompleted;
}

public class DayTaskManager : MonoBehaviour
{
    [Header("Daily Plans")]
    public DailyPlan[] dailyPlans;
    [Tooltip("Hari 1 hanya menampilkan tombol Terima (tugas pertama wajib diterima, tidak bisa ditolak)")]
    public bool firstDayAcceptOnly = true;
    [Tooltip("Mulai hari ini ke atas tombol Tolak disembunyikan (tugas wajib diterima)")]
    public int noRejectFromDay = 5;

    [Header("UI")]
    public TMP_Text dayText;
    public TMP_Text taskListText;   // opsional, boleh dikosongkan

    [Header("Paper Notes")]
    public TaskNote notePrefab;
    public RectTransform notesContainer;       // stretch penuh, pivot (0.5, 0.5)

    [Header("Area Tempel (tumpukan note)")]
    [Tooltip("Object kosong (RectTransform) yang kamu taruh di scene sebagai area tumpukan note")]
    public RectTransform spawnArea;
    [Tooltip("Geseran tiap note berikutnya. Y negatif = menumpuk ke bawah")]
    public Vector2 stackOffset = new Vector2(0f, -60f);
    [Tooltip("Jarak note pertama dari tepi atas area")]
    public float topPadding = 10f;
    [Tooltip("Ukuran note setelah menempel di area (0.25 = 25% dari ukuran asli)")]
    [Range(0.05f, 1f)]
    public float stackedScale = 0.25f;

    [Header("Note Tawaran")]
    [Tooltip("Posisi note tawaran di tengah scene (relatif ke pusat Notes Container)")]
    public Vector2 offerPosition = Vector2.zero;
    public float spawnHeightOffset = 150f;     // jarak ekstra di atas layar
    [Tooltip("Opsional: komponen BackdropBlur. Background di-blur selama note tawaran ada di tengah")]
    public BackdropBlur backdropBlur;
    [Tooltip("Layer khusus note tawaran, harus DI ATAS blur (stretch penuh, pivot 0.5/0.5, sama seperti Notes Container). " +
             "Kosong = note tawaran ikut berada di Notes Container")]
    public RectTransform offerContainer;

    [Header("Variasi Tampilan")]
    public Vector2 randomPositionJitter = new Vector2(6f, 3f);
    public Vector2 randomRotationRange = new Vector2(-3f, 3f);

    [Header("Transisi Antar Hari")]
    [Tooltip("Komponen DayTransition di scene. Kosongkan kalau tidak mau ada transisi")]
    public DayTransition transition;
    [Tooltip("Jeda setelah transisi sebelum note tawaran muncul: MINIMUM (detik)")]
    public float delayBeforeNoteMin = 1f;
    [Tooltip("Jeda setelah transisi sebelum note tawaran muncul: MAKSIMUM (detik). Samakan dengan Min kalau tidak mau acak")]
    public float delayBeforeNoteMax = 3f;
    [Tooltip("Jeda setelah semua tugas selesai sebelum transisi dimulai: MINIMUM (detik)")]
    public float delayBeforeTransitionMin = 1f;
    [Tooltip("Jeda setelah semua tugas selesai sebelum transisi dimulai: MAKSIMUM (detik)")]
    public float delayBeforeTransitionMax = 3f;

    [Header("Current Progress")]
    public int currentDay = 1;

    public List<TaskData> activeTasks = new List<TaskData>();

    // true selama pemain belum memilih terima/tolak
    public bool IsAwaitingDecision { get; private set; }

    // true dari saat layar tertutup transisi sampai hari baru benar-benar dimulai
    public bool IsChangingDay { get; private set; }

    public event Action<int> OnDayStarted;
    // (hari, diterima?) -> dipakai EndingRules untuk Ending 1 dan 2
    public event Action<int, bool> OnOfferDecided;
    // dipanggil saat semua hari selesai -> dipakai EndingRules untuk Ending 4
    public event Action OnAllDaysCompleted;
    // dipanggil saat note tawaran muncul -> dipakai GameAudio untuk SFX pop up
    public event Action OnOfferShown;

    readonly Dictionary<string, TaskNote> notes = new Dictionary<string, TaskNote>();

    void OnValidate()
    {
        delayBeforeNoteMin = Mathf.Max(0f, delayBeforeNoteMin);
        delayBeforeNoteMax = Mathf.Max(delayBeforeNoteMin, delayBeforeNoteMax);
        delayBeforeTransitionMin = Mathf.Max(0f, delayBeforeTransitionMin);
        delayBeforeTransitionMax = Mathf.Max(delayBeforeTransitionMin, delayBeforeTransitionMax);
    }

    void Start()
    {
        StartCoroutine(IntroRoutine());
    }

    // Awal game: transisi -> jeda -> note muncul
    IEnumerator IntroRoutine()
    {
        if (dayText != null)
            dayText.text = "DAY " + currentDay;

        if (transition != null)
            yield return transition.Play(currentDay, null, transition.startCovered);

        yield return WaitRandom(delayBeforeNoteMin, delayBeforeNoteMax);

        BeginDay();
    }

    // Tugas selesai: jeda -> transisi (ganti kondisi saat layar tertutup) -> jeda -> note muncul
    IEnumerator NextDayRoutine()
    {
        yield return WaitRandom(delayBeforeTransitionMin, delayBeforeTransitionMax);

        if (transition != null)
            yield return transition.Play(currentDay, OnScreenCovered);
        else
            OnScreenCovered();

        yield return WaitRandom(delayBeforeNoteMin, delayBeforeNoteMax);

        BeginDay();
    }

    // Dipanggil saat layar tertutup penuh: siapkan kondisi hari baru tanpa terlihat pemain
    void OnScreenCovered()
    {
        IsChangingDay = true;

        foreach (TaskData task in activeTasks)
            task.isCompleted = false;

        UpdateUI();
    }

    static IEnumerator WaitRandom(float min, float max)
    {
        float seconds = UnityEngine.Random.Range(min, Mathf.Max(min, max));
        if (seconds > 0f)
            yield return new WaitForSeconds(seconds);
    }

    public bool IsTaskActive(string taskID)
    {
        return activeTasks.Exists(t => t.taskID == taskID);
    }

    // ---------- ALUR HARI ----------

    // 1) Munculkan tawaran (kalau ada)  2) pemain memilih  3) hari berjalan
    void BeginDay()
    {
        if (dayText != null)
            dayText.text = "DAY " + currentDay;

        DailyPlan plan = currentDay <= dailyPlans.Length
            ? dailyPlans[currentDay - 1]
            : null;

        // Hari tanpa tawaran
        if (plan == null || string.IsNullOrWhiteSpace(plan.taskID))
        {
            StartDay();
            return;
        }

        if (IsTaskActive(plan.taskID.Trim()))
        {
            Debug.LogWarning("Task ID sudah ada, tawaran dilewati: " + plan.taskID);
            StartDay();
            return;
        }

        if (notePrefab == null || notesContainer == null)
        {
            Debug.LogWarning("Note Prefab / Notes Container belum diisi.");
            StartDay();
            return;
        }

        TaskData data = new TaskData
        {
            taskID = plan.taskID.Trim(),
            description = plan.description,
            isCompleted = false
        };

        TaskNote note = CreateNote(data);
        note.SetStart(new Vector2(offerPosition.x, GetOffscreenTopY(note)), 0f);

        // Taruh note tawaran di layer yang berada di atas blur
        if (offerContainer != null)
        {
            note.transform.SetParent(offerContainer, false);
            note.container = offerContainer;
        }

        // Blur background (snapshot diambil di akhir frame, saat note masih di luar layar)
        if (backdropBlur != null)
            backdropBlur.Show();

        // Hari lain: turun ke tengah, tunggu keputusan pemain
        IsAwaitingDecision = true;
        bool allowReject = !(currentDay == 1 && firstDayAcceptOnly)
                           && currentDay < noRejectFromDay;
        note.ShowOffer(accepted => ResolveOffer(data, note, accepted), allowReject);
        note.MoveTo(offerPosition, 0f, 0f);
        OnOfferShown?.Invoke();
    }

    void ResolveOffer(TaskData data, TaskNote note, bool accepted)
    {
        IsAwaitingDecision = false;

        if (backdropBlur != null)
            backdropBlur.Hide();

        if (accepted)
        {
            AcceptOffer(data, note);

            // Setelah blur hilang, note dipindah ke tumpukan supaya ikut ter-blur di tawaran berikutnya
            if (offerContainer != null)
                StartCoroutine(ReturnNoteToStack(note));
        }
        else
        {
            // Tolak: note terbang keluar layar lalu dihapus, tidak ada tugas baru
            notes.Remove(data.taskID);
            note.MoveTo(new Vector2(offerPosition.x, GetOffscreenTopY(note)), 0f, 0f);
            Destroy(note.gameObject, note.moveDuration + 0.1f);
        }

        Debug.Log("DAY " + currentDay + " tawaran " + (accepted ? "DITERIMA" : "DITOLAK"));

        OnOfferDecided?.Invoke(currentDay, accepted);
        StartDay();
    }

    IEnumerator ReturnNoteToStack(TaskNote note)
    {
        float wait = backdropBlur != null ? backdropBlur.FadeOutDuration : 0f;
        if (wait > 0f)
            yield return new WaitForSeconds(wait);

        if (note == null) yield break;

        note.transform.SetParent(notesContainer, true);
        note.container = notesContainer;
    }

    void AcceptOffer(TaskData data, TaskNote note)
    {
        activeTasks.Add(data);
        notes[data.taskID] = note;
        LayoutStack(note);
    }

    void StartDay()
    {
        IsChangingDay = false;

        // Reset status selesai semua tugas (tugas lama tetap menumpuk)
        foreach (TaskData task in activeTasks)
            task.isCompleted = false;

        UpdateUI();

        Debug.Log("DAY " + currentDay + " STARTED!");

        OnDayStarted?.Invoke(currentDay);
    }

    // ---------- NOTE ----------

    TaskNote CreateNote(TaskData data)
    {
        TaskNote note = Instantiate(notePrefab, notesContainer);
        note.container = notesContainer;
        note.Setup(data.taskID, data.description);

        note.jitter = new Vector2(
            UnityEngine.Random.Range(-randomPositionJitter.x, randomPositionJitter.x),
            UnityEngine.Random.Range(-randomPositionJitter.y, randomPositionJitter.y));
        note.restRotation = UnityEngine.Random.Range(
            randomRotationRange.x, randomRotationRange.y);

        notes[data.taskID] = note;
        return note;
    }

    float GetOffscreenTopY(TaskNote note)
    {
        RectTransform nr = note.GetComponent<RectTransform>();
        return notesContainer.rect.height * 0.5f
               + nr.rect.height * 0.5f
               + spawnHeightOffset;
    }

    // Titik pusat note pertama, dihitung dari bagian atas spawnArea
    Vector2 GetStackStart()
    {
        if (spawnArea == null) return Vector2.zero;

        // Tinggi dihitung setelah dikecilkan, supaya note pertama pas di tepi atas area
        float noteHalfHeight = notePrefab.GetComponent<RectTransform>().rect.height * 0.5f * stackedScale;

        Vector3 localInArea = new Vector3(
            spawnArea.rect.center.x,
            spawnArea.rect.yMax - topPadding - noteHalfHeight,
            0f);

        Vector3 world = spawnArea.TransformPoint(localInArea);
        Vector3 inContainer = notesContainer.InverseTransformPoint(world);

        return new Vector2(inContainer.x, inContainer.y);
    }

    // Susun semua note yang diterima ke area tempel.
    // note yang baru diterima meluncur dari posisinya saat ini (tengah scene).
    void LayoutStack(TaskNote justAccepted)
    {
        if (spawnArea == null)
            Debug.LogWarning("Spawn Area belum diisi, note akan menempel di tengah container.");

        Vector2 start = GetStackStart();
        int stackIndex = 0;   // hanya menghitung note yang belum pernah di-drag

        foreach (TaskData data in activeTasks)
        {
            if (!notes.TryGetValue(data.taskID, out TaskNote note)) continue;

            // Note yang sudah dipindahkan pemain dibiarkan di tempatnya
            if (note.WasDragged) continue;

            Vector2 target = start + stackOffset * stackIndex + note.jitter;
            stackIndex++;

            // Hanya note baru yang perlu bergerak; yang lain sudah di tempatnya
            if (note == justAccepted)
                note.MoveTo(target, note.restRotation, 0f, stackedScale);
        }
    }

    // ---------- TUGAS ----------

    public void CompleteTask(string taskID)
    {
        TaskData task = activeTasks.Find(t => t.taskID == taskID);

        if (task == null)
        {
            Debug.LogError("Task ID tidak ditemukan: " + taskID);
            return;
        }

        if (task.isCompleted) return;

        task.isCompleted = true;

        Debug.Log("TASK DONE: " + task.description);

        UpdateUI();
        CheckAllTasksCompleted();
    }

    void CheckAllTasksCompleted()
    {
        foreach (TaskData task in activeTasks)
        {
            if (!task.isCompleted)
                return;
        }

        NextDay();
    }

    void NextDay()
    {
        if (EndingRules.Triggered) return;

        currentDay++;

        if (currentDay > dailyPlans.Length)
        {
            Debug.Log("ALL DAYS COMPLETED!");
            OnAllDaysCompleted?.Invoke();
            return;
        }

        StartCoroutine(NextDayRoutine());
    }

    void UpdateUI()
    {
        if (dayText != null)
            dayText.text = "DAY " + currentDay;

        if (taskListText != null)
        {
            taskListText.text = "";

            foreach (TaskData task in activeTasks)
            {
                string status = task.isCompleted ? "[DONE]" : "[ ]";
                taskListText.text += status + " " + task.description + "\n";
            }
        }

        foreach (TaskData task in activeTasks)
        {
            if (notes.TryGetValue(task.taskID, out TaskNote note))
                note.SetCompleted(task.isCompleted);
        }
    }
}