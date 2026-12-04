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
    public RectTransform notesContainer;       // full screen, pivot (0.5, 0.5)
    public int columns = 3;                    // jumlah note per baris
    public Vector2 spacing = new Vector2(320f, 220f);
    public Vector2 centerOffset = Vector2.zero;
    public float spawnHeightOffset = 150f;     // jarak ekstra di atas layar
    public float delayBetweenNotes = 0.2f;
    public Vector2 randomPositionJitter = new Vector2(15f, 15f);
    public Vector2 randomRotationRange = new Vector2(-6f, 6f);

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
        foreach (TaskData task in activeTasks)
            task.isCompleted = false;

        List<TaskData> newlyAdded = new List<TaskData>();

        if (currentDay <= dailyPlans.Length)
        {
            string[] newTasks = dailyPlans[currentDay - 1].newTasks;

            foreach (string task in newTasks)
            {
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

    void SpawnAndLayoutNotes(List<TaskData> newlyAdded)
    {
        if (notePrefab == null || notesContainer == null) return;

        // Buat note untuk tugas baru, mulai dari atas layar
        foreach (TaskData data in newlyAdded)
        {
            TaskNote note = Instantiate(notePrefab, notesContainer);
            note.Setup(data.taskID, data.taskName);

            note.jitter = new Vector2(
                UnityEngine.Random.Range(-randomPositionJitter.x, randomPositionJitter.x),
                UnityEngine.Random.Range(-randomPositionJitter.y, randomPositionJitter.y));
            note.restRotation = UnityEngine.Random.Range(
                randomRotationRange.x, randomRotationRange.y);

            notes[data.taskID] = note;
        }

        // Susun semua note (lama bergeser, baru meluncur dari atas)
        int total = activeTasks.Count;
        int cols = Mathf.Max(1, columns);
        int rows = Mathf.CeilToInt(total / (float)cols);
        int newIndex = 0;

        for (int i = 0; i < total; i++)
        {
            TaskData data = activeTasks[i];
            if (!notes.TryGetValue(data.taskID, out TaskNote note)) continue;

            int row = i / cols;
            int col = i % cols;
            int itemsInRow = Mathf.Min(cols, total - row * cols);

            float x = (col - (itemsInRow - 1) * 0.5f) * spacing.x;
            float y = ((rows - 1) * 0.5f - row) * spacing.y;

            Vector2 target = new Vector2(x, y) + centerOffset + note.jitter;

            float delay = 0f;

            if (newlyAdded.Contains(data))
            {
                RectTransform nr = note.GetComponent<RectTransform>();
                float startY = notesContainer.rect.height * 0.5f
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