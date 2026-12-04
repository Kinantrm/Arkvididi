
using UnityEngine;
using UnityEngine.UI;

public class HoldBall : MonoBehaviour
{
    [Header("Task Manager")]
    public DayTaskManager dayTaskManager;

    [Header("Drag Settings")]
    private Rigidbody2D rb;
    private Camera mainCamera;
    private bool isDragging = false;
    private float originalGravity;
    private Vector2 offset;

    [Header("Airtime Settings")]
    public float targetAirtime = 30f;
    public float currentAirtime = 0f;

    private bool isGrounded = false;
    private bool hasWon = false;

    [Header("UI")]
    public Text airtimeText;
    public GameObject winPanel;

    [Header("Scale Animation")]
    public float dragScale = 1.3f;
    public float scaleSpeed = 8f;

    private Vector3 originalScale;
    private Vector3 targetScale;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        mainCamera = Camera.main;

        originalGravity = rb.gravityScale;

        // Simpan ukuran awal bola
        originalScale = transform.localScale;
        targetScale = originalScale;
    }

    void Update()
    {
        if (hasWon) return;

        // Smooth scale animation
        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            Time.deltaTime * scaleSpeed
        );

        // Start dragging
        if (Input.GetMouseButtonDown(0))
        {
            Vector2 mousePosition =
                mainCamera.ScreenToWorldPoint(Input.mousePosition);

            Collider2D hit = Physics2D.OverlapPoint(mousePosition);

            if (hit != null && hit.gameObject == gameObject)
            {
                isDragging = true;

                offset = (Vector2)transform.position - mousePosition;

                rb.gravityScale = 0;
                rb.velocity = Vector2.zero;

                // Bola membesar saat di-drag
                targetScale = originalScale * dragScale;
            }
        }

        // Release ball
        if (Input.GetMouseButtonUp(0))
        {
            ReleaseBall();
        }

        // Count airtime while dragging and airborne
        if (isDragging && !isGrounded)
        {
            currentAirtime += Time.deltaTime;
        }

        // Update UI
        if (airtimeText != null)
        {
            airtimeText.text = "Airtime: " +
                currentAirtime.ToString("F1") + " / " +
                targetAirtime + "s";
        }

        // Win condition
        if (currentAirtime >= targetAirtime)
        {
            WinGame();
        }
    }

    void FixedUpdate()
    {
        if (isDragging && !hasWon)
        {
            Vector2 mousePosition =
                mainCamera.ScreenToWorldPoint(Input.mousePosition);

            rb.MovePosition(mousePosition + offset);
        }
    }

    void ReleaseBall()
    {
        if (!isDragging) return;

        isDragging = false;

        rb.gravityScale = originalGravity;

        // Kembalikan ukuran bola
        targetScale = originalScale;
    }

    // Detect Ground collision
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            isGrounded = true;
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            isGrounded = true;
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            isGrounded = false;
        }
    }

    // Reset bola next day
    void OnEnable()
    {
        if (dayTaskManager != null)
            dayTaskManager.OnDayStarted += ResetForNewDay;
    }

    void OnDisable()
    {
        if (dayTaskManager != null)
            dayTaskManager.OnDayStarted -= ResetForNewDay;
    }

    void ResetForNewDay(int day)
    {
        currentAirtime = 0;
        hasWon = false;
        isDragging = false;
        isGrounded = false;

        rb.gravityScale = originalGravity;
        rb.velocity = Vector2.zero;

        // Reset ukuran bola
        transform.localScale = originalScale;
        targetScale = originalScale;

        if (winPanel != null)
            winPanel.SetActive(false);
    }

    void WinGame()
    {
        if (hasWon) return;

        hasWon = true;
        isDragging = false;

        rb.gravityScale = 0;

        // Kembalikan ukuran bola
        targetScale = originalScale;

        if (winPanel != null)
            winPanel.SetActive(true);

        if (dayTaskManager != null)
            dayTaskManager.CompleteTask("ball_airtime");

        Debug.Log("BALL TASK COMPLETED!");
    }
}
