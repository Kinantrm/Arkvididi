
using UnityEngine;
using UnityEngine.UI;

public class HoldBall : MonoBehaviour
{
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

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        mainCamera = Camera.main;

        originalGravity = rb.gravityScale;

        if (winPanel != null)
            winPanel.SetActive(false);
    }

    void Update()
    {
        if (hasWon) return;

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

    void WinGame()
    {
        hasWon = true;
        isDragging = false;

        rb.gravityScale = 0;

        if (winPanel != null)
            winPanel.SetActive(true);

        Debug.Log("YOU WIN! Total Airtime: " + currentAirtime);
    }
}
