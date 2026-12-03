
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
    public TMP_Text taskListText;

    [Header("Current Progress")]
    public int currentDay = 1;

    public List<TaskData> activeTasks = new List<TaskData>();

    public event Action<int> OnDayStarted;

    void Start()
    {
        StartDay();
    }

    void StartDay()
    {
        // Reset semua tugas lama
        foreach (TaskData task in activeTasks)
        {
            task.isCompleted = false;
        }

        // Tambahkan tugas baru sesuai hari
        if (currentDay <= dailyPlans.Length)
        {
            string[] newTasks = dailyPlans[currentDay - 1].newTasks;

            foreach (string task in newTasks)
            {
                // Format: ID|Nama Tugas
                string[] parts = task.Split('|');

                if (parts.Length == 2)
                {
                    activeTasks.Add(new TaskData
                    {
                        taskID = parts[0],
                        taskName = parts[1],
                        isCompleted = false
                    });
                }
            }
        }

        UpdateUI();

        Debug.Log("DAY " + currentDay + " STARTED!");

        OnDayStarted?.Invoke(currentDay);
    }

    public void CompleteTask(string taskID)
    {
        TaskData task = activeTasks.Find(
            t => t.taskID == taskID && !t.isCompleted
        );

        if (task == null) return;

        task.isCompleted = true;

        Debug.Log("Task Completed: " + task.taskName);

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
        {
            dayText.text = "DAY " + currentDay;
        }

        if (taskListText != null)
        {
            taskListText.text = "";

            foreach (TaskData task in activeTasks)
            {
                string status = task.isCompleted ? "[DONE]" : "[ ]";

                taskListText.text +=
                    status + " " + task.taskName + "\n";
            }
        }
    }
}
