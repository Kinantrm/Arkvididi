using UnityEngine;

public class DailyKeyTask : MonoBehaviour
{
    [Header("References")]
    public DayTaskManager dayTaskManager;

    [Header("Key Images")]
    public GameObject spaceKeyImage;
    public GameObject xKeyImage;

    private bool spaceCompleted = false;
    private bool xCompleted = false;

    private int currentDay;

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

    void Start()
    {
        if (spaceKeyImage != null)
            spaceKeyImage.SetActive(false);

        if (xKeyImage != null)
            xKeyImage.SetActive(false);
    }

    void SetupDay(int day)
    {
        currentDay = day;

        // Semua tugas di-reset tiap hari (sama seperti DayTaskManager)
        spaceCompleted = false;
        xCompleted = false;

        // Tugas menumpuk: SPACE aktif mulai Day 2, X aktif mulai Day 3
        if (spaceKeyImage != null)
            spaceKeyImage.SetActive(currentDay >= 2);

        if (xKeyImage != null)
            xKeyImage.SetActive(currentDay >= 3);
    }

    void Update()
    {
        // SPACE: aktif mulai Day 2
        if (currentDay >= 2 && !spaceCompleted)
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                spaceCompleted = true;
                spaceKeyImage.SetActive(false);
                dayTaskManager.CompleteTask("press_space");
            }
        }

        // X: aktif mulai Day 3
        if (currentDay >= 3 && !xCompleted)
        {
            if (Input.GetKeyDown(KeyCode.X))
            {
                xCompleted = true;
                xKeyImage.SetActive(false);
                dayTaskManager.CompleteTask("press_x");
            }
        }
    }
}