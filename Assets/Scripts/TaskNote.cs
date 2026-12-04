using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TaskNote : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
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

    [Header("Drag")]
    public bool draggable = true;
    public float dragScale = 1.08f;       // sedikit membesar saat diangkat

    [HideInInspector] public Vector2 jitter;
    [HideInInspector] public float restRotation;
    [HideInInspector] public RectTransform container;   // diisi oleh DayTaskManager

    public string TaskID { get; private set; }
    public bool IsCompleted { get; private set; }
    public bool WasDragged { get; private set; }

    RectTransform rect;
    Coroutine moveRoutine;
    Coroutine punchRoutine;
    Vector2 dragOffset;
    bool isDragging;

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

        if (done)
        {
            if (punchRoutine != null) StopCoroutine(punchRoutine);
            punchRoutine = StartCoroutine(Punch());
        }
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
        StopMove();
        moveRoutine = StartCoroutine(MoveRoutine(targetPos, targetRotZ, delay));
    }

    void StopMove()
    {
        if (moveRoutine != null)
        {
            StopCoroutine(moveRoutine);
            moveRoutine = null;
        }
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
        moveRoutine = null;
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
        punchRoutine = null;
    }

    // ---------- DRAG ----------

    bool PointerToLocal(PointerEventData e, out Vector2 local)
    {
        RectTransform space = container != null
            ? container
            : rect.parent as RectTransform;

        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            space, e.position, e.pressEventCamera, out local);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!draggable) return;
        if (!PointerToLocal(eventData, out Vector2 local)) return;

        isDragging = true;
        WasDragged = true;

        StopMove();
        if (punchRoutine != null)
        {
            StopCoroutine(punchRoutine);
            punchRoutine = null;
        }

        transform.SetAsLastSibling();               // tampil paling depan
        dragOffset = rect.anchoredPosition - local;
        rect.localScale = Vector3.one * dragScale;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging) return;
        if (!PointerToLocal(eventData, out Vector2 local)) return;

        rect.anchoredPosition = local + dragOffset;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging) return;

        isDragging = false;
        rect.localScale = Vector3.one;
    }
}