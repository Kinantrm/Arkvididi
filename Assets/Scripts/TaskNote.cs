using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TaskNote : MonoBehaviour
{
    [Header("References")]
    public TMP_Text titleText;
    public Image paperImage;
    public GameObject doneStamp;          // opsional: stempel/centang

    [Header("Colors")]
    public Color normalColor = Color.white;
    public Color doneColor = new Color(0.75f, 0.9f, 0.75f);

    [Header("Slide Animation")]
    public float moveDuration = 0.8f;
    public AnimationCurve moveCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Complete Animation")]
    public float punchScale = 1.15f;
    public float punchDuration = 0.25f;

    [HideInInspector] public Vector2 jitter;
    [HideInInspector] public float restRotation;

    public string TaskID { get; private set; }
    public bool IsCompleted { get; private set; }

    RectTransform rect;
    Coroutine moveRoutine;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
    }

    public void Setup(string id, string taskName)
    {
        TaskID = id;
        if (titleText != null) titleText.text = taskName;
        ApplyVisual(false);
    }

    public void SetCompleted(bool done)
    {
        if (done == IsCompleted) return;

        IsCompleted = done;
        ApplyVisual(done);

        if (done) StartCoroutine(Punch());
    }

    void ApplyVisual(bool done)
    {
        if (paperImage != null) paperImage.color = done ? doneColor : normalColor;
        if (doneStamp != null) doneStamp.SetActive(done);

        if (titleText != null)
        {
            titleText.fontStyle = done
                ? FontStyles.Strikethrough
                : FontStyles.Normal;
        }
    }

    public void SetStart(Vector2 pos, float rotZ)
    {
        if (rect == null) rect = GetComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.localRotation = Quaternion.Euler(0, 0, rotZ);
    }

    public void MoveTo(Vector2 targetPos, float targetRotZ, float delay)
    {
        if (moveRoutine != null) StopCoroutine(moveRoutine);
        moveRoutine = StartCoroutine(MoveRoutine(targetPos, targetRotZ, delay));
    }

    IEnumerator MoveRoutine(Vector2 targetPos, float targetRotZ, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        Vector2 startPos = rect.anchoredPosition;
        float startRot = rect.localEulerAngles.z;
        if (startRot > 180f) startRot -= 360f;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, moveDuration);
            float k = moveCurve.Evaluate(Mathf.Clamp01(t));

            rect.anchoredPosition = Vector2.LerpUnclamped(startPos, targetPos, k);
            rect.localRotation = Quaternion.Euler(
                0, 0, Mathf.LerpUnclamped(startRot, targetRotZ, k));

            yield return null;
        }

        rect.anchoredPosition = targetPos;
        rect.localRotation = Quaternion.Euler(0, 0, targetRotZ);
    }

    IEnumerator Punch()
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, punchDuration);
            float s = Mathf.Lerp(punchScale, 1f, Mathf.Clamp01(t));
            rect.localScale = Vector3.one * s;
            yield return null;
        }
        rect.localScale = Vector3.one;
    }
}