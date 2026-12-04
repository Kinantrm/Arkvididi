using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[System.Serializable]
public class DailyPlan
{
    public string[] newTasks;
}

[System.Serializable]
public class TaskData
{
    public string taskID;
    public string taskName;
    public bool isCompleted;
}

public class DayTaskManager : MonoBehaviour
{
    [Header("Daily Plans")]
    public DailyPlan[] dailyPlans;

    [Header("UI")]
    public TMP_Text dayText;
    public TMP_Text taskListText;   // opsional, boleh dikosongkan

    [Header("Paper Notes")]
    public TaskNote notePrefab;
    public RectTransform notesContainer;       // stretch penuh, pivot (0.5, 0.5)

    [Header("Area Spawn")]
    [Tooltip("Object kosong (RectTransform) yang kamu taruh di scene sebagai area tumpukan note")]
    public RectTransform spawnArea;
    [Tooltip("Geseran tiap note berikutnya. Y negatif = menumpuk ke bawah")]
    public Vector2 stackOffset = new Vector2(0f, -60f);
    [Tooltip("Jarak note pertama dari tepi atas area")]
    public float topPadding = 10f;

    [Header("Animasi Muncul")]
    public float spawnHeightOffset = 150f;     // jarak ekstra di atas layar
    public float delayBetweenNotes = 0.2f;
    public Vector2 randomPositionJitter = new Vector2(6f, 3f);
    public Vector2 randomRotationRange = new Vector2(-3f, 3f);

    [Header("Current Progress")]
    public int currentDay = 1;

    public List<TaskData> activeTasks = new List<TaskData>();

    public event Action<int> OnDayStarted;

    readonly Dictionary<string, TaskNote> notes = new Dictionary<string, TaskNote>();

    void Start()
    {
        StartDay();
    }

    void StartDay()
    {
        // Reset status selesai semua tugas (tugas lama tetap menumpuk)
        foreach (TaskData task in activeTasks)
            task.isCompleted = false;

        List<TaskData> newlyAdded = new List<TaskData>();

        if (currentDay <= dailyPlans.Length)
        {
            string[] newTasks = dailyPlans[currentDay - 1].newTasks;

            foreach (string task in newTasks)
            {
                // Format: ID|Nama Tugas
                string[] parts = task.Split('|');

                if (parts.Length == 2)
                {
                    TaskData data = new TaskData
                    {
                        taskID = parts[0].Trim(),
                        taskName = parts[1].Trim(),
                        isCompleted = false
                    };

                    activeTasks.Add(data);
                    newlyAdded.Add(data);
                }
                else
                {
                    Debug.LogWarning("Format tugas salah (harus ID|Nama): " + task);
                }
            }
        }

        SpawnAndLayoutNotes(newlyAdded);
        UpdateUI();

        Debug.Log("DAY " + currentDay + " STARTED!");

        OnDayStarted?.Invoke(currentDay);
    }

    // Titik pusat note pertama, dihitung dari bagian atas spawnArea
    Vector2 GetStackStart()
    {
        if (spawnArea == null) return Vector2.zero;

        float noteHalfHeight = notePrefab.GetComponent<RectTransform>().rect.height * 0.5f;

        Vector3 localInArea = new Vector3(
            spawnArea.rect.center.x,
            spawnArea.rect.yMax - topPadding - noteHalfHeight,
            0f);

        Vector3 world = spawnArea.TransformPoint(localInArea);
        Vector3 inContainer = notesContainer.InverseTransformPoint(world);

        return new Vector2(inContainer.x, inContainer.y);
    }

    void SpawnAndLayoutNotes(List<TaskData> newlyAdded)
    {
        if (notePrefab == null || notesContainer == null) return;

        if (spawnArea == null)
            Debug.LogWarning("Spawn Area belum diisi, note akan muncul di tengah container.");

        // Buat note untuk tugas baru
        foreach (TaskData data in newlyAdded)
        {
            TaskNote note = Instantiate(notePrefab, notesContainer);
            note.container = notesContainer;
            note.Setup(data.taskID, data.taskName);

            note.jitter = new Vector2(
                UnityEngine.Random.Range(-randomPositionJitter.x, randomPositionJitter.x),
                UnityEngine.Random.Range(-randomPositionJitter.y, randomPositionJitter.y));
            note.restRotation = UnityEngine.Random.Range(
                randomRotationRange.x, randomRotationRange.y);

            notes[data.taskID] = note;
        }

        Vector2 start = GetStackStart();
        float containerHeight = notesContainer.rect.height;

        int stackIndex = 0;   // hanya menghitung note yang belum pernah di-drag
        int newIndex = 0;

        foreach (TaskData data in activeTasks)
        {
            if (!notes.TryGetValue(data.taskID, out TaskNote note)) continue;

            // Note yang sudah dipindahkan pemain dibiarkan di tempatnya
            if (note.WasDragged) continue;

            Vector2 target = start + stackOffset * stackIndex + note.jitter;
            stackIndex++;

            float delay = 0f;

            if (newlyAdded.Contains(data))
            {
                RectTransform nr = note.GetComponent<RectTransform>();
                float startY = containerHeight * 0.5f
                               + nr.rect.height * 0.5f
                               + spawnHeightOffset;

                note.SetStart(new Vector2(target.x, startY), note.restRotation);
                delay = newIndex * delayBetweenNotes;
                newIndex++;
            }

            note.MoveTo(target, note.restRotation, delay);
        }
    }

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

        Debug.Log("TASK DONE: " + task.taskName);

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
        currentDay++;

        if (currentDay > dailyPlans.Length)
        {
            Debug.Log("ALL DAYS COMPLETED!");
            return;
        }

        StartDay();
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
                taskListText.text += status + " " + task.taskName + "\n";
            }
        }

        foreach (TaskData task in activeTasks)
        {
            if (notes.TryGetValue(task.taskID, out TaskNote note))
                note.SetCompleted(task.isCompleted);
        }
    }
}