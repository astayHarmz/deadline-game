using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class StaticNoiseAnimator : MonoBehaviour
{
    [Header("Цель")]
    [SerializeField] private Image uiImage;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Кадры и скорость")]
    [SerializeField] private Sprite[] frames;
    [SerializeField, Min(1f)] private float frameRate = 24f;
    [SerializeField] private bool playOnEnable = true;

    [Header("Прозрачность")]
    [SerializeField, Range(0f, 1f)] private float alpha = 0.25f;

    private Coroutine _animRoutine;

    private void Awake()
    {
        SetAlpha(alpha);
    }

    private void OnEnable()
    {
        SetAlpha(alpha);
        if (playOnEnable)
            Play();
    }

    private void OnDisable()
    {
        Stop();
    }

    public void Play()
    {
        if (frames == null || frames.Length == 0)
            return;

        Stop();
        _animRoutine = StartCoroutine(AnimateRoutine());
    }

    public void Stop()
    {
        if (_animRoutine == null)
            return;

        StopCoroutine(_animRoutine);
        _animRoutine = null;
    }

    public void SetAlpha(float value)
    {
        alpha = Mathf.Clamp01(value);

        if (uiImage != null)
        {
            Color c = uiImage.color;
            c.a = alpha;
            uiImage.color = c;
        }

        if (spriteRenderer != null)
        {
            Color c = spriteRenderer.color;
            c.a = alpha;
            spriteRenderer.color = c;
        }
    }

    private IEnumerator AnimateRoutine()
    {
        float delay = 1f / Mathf.Max(1f, frameRate);
        int index = 0;

        while (true)
        {
            Sprite frame = frames[index];
            if (frame != null)
            {
                if (uiImage != null)
                    uiImage.sprite = frame;

                if (spriteRenderer != null)
                    spriteRenderer.sprite = frame;
            }

            index = (index + 1) % frames.Length;
            yield return new WaitForSeconds(delay);
        }
    }
}