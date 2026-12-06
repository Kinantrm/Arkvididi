using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth Instance { get; private set; }

    [Header("HP")]
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private int damagePerFail = 1;

    [Header("Efek Gelap")]
    [SerializeField] private Image darkOverlay;
    [SerializeField, Range(0f, 1f)] private float maxAlphaBeforeDeath = 0.7f;
    [SerializeField] private float fadeDuration = 0.5f;
    [SerializeField] private float deathFadeDuration = 1.5f;

    [Header("Event")]
    public UnityEvent onDamaged;
    public UnityEvent onDead;   // dipanggil setelah layar full hitam

    public int CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }

    private Coroutine fadeRoutine;

    private void Awake()
    {
        Instance = this;
        CurrentHealth = maxHealth;
        IsDead = false;
        SetAlpha(0f);
    }

    public void TakeDamage() => TakeDamage(damagePerFail);

    public void TakeDamage(int amount)
    {
        if (IsDead) return;
        if (EndingRules.Triggered) return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        onDamaged?.Invoke();

        if (CurrentHealth <= 0)
        {
            IsDead = true;
            StartFade(1f, deathFadeDuration, () => onDead?.Invoke());
        }
        else
        {
            StartFade(GetAlphaForHealth(), fadeDuration, null);
        }
    }

    // HP penuh = 0, HP tersisa 1 = maxAlphaBeforeDeath
    private float GetAlphaForHealth()
    {
        float lost = maxHealth - CurrentHealth;
        float steps = Mathf.Max(1, maxHealth - 1);
        return Mathf.Clamp01(lost / steps) * maxAlphaBeforeDeath;
    }

    private void StartFade(float target, float duration, System.Action onDone)
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeRoutine(target, duration, onDone));
    }

    private IEnumerator FadeRoutine(float target, float duration, System.Action onDone)
    {
        float start = darkOverlay != null ? darkOverlay.color.a : 0f;
        float t = 0f;

        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(start, target, t / duration));
            yield return null;
        }

        SetAlpha(target);
        fadeRoutine = null;
        onDone?.Invoke();
    }

    private void SetAlpha(float a)
    {
        if (darkOverlay == null) return;
        Color c = darkOverlay.color;
        c.a = a;
        darkOverlay.color = c;
    }
}
