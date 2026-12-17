using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class HypnosisMeterController : MonoBehaviour
{
    [Header("Связи")]
    [SerializeField] private OctopusController octopusController;
    [SerializeField] private Image hypnosisFillImage;

    [Header("Параметры")]
    [SerializeField, Min(1f)] private float maxHypnosisPercent = 100f;
    [SerializeField, Min(0f)] private float smoothSpeed = 12f;

    public float CurrentPercent { get; private set; }
    public float Normalized => maxHypnosisPercent > 0f ? Mathf.Clamp01(CurrentPercent / maxHypnosisPercent) : 0f;

    public event Action OnHypnosisFull;

    private bool _triggeredFull;

    private void Awake()
    {
        CurrentPercent = 0f;
        ApplyFill(0f);
    }

    private void Update()
    {
        float targetPercent = octopusController != null
            ? Mathf.Clamp(octopusController.Hypnosis, 0f, maxHypnosisPercent)
            : 0f;

        if (!Mathf.Approximately(CurrentPercent, targetPercent))
        {
            CurrentPercent = smoothSpeed > 0f
                ? Mathf.MoveTowards(CurrentPercent, targetPercent, smoothSpeed * Time.deltaTime)
                : targetPercent;

            ApplyFill(Normalized);
        }

        if (CurrentPercent >= maxHypnosisPercent && !_triggeredFull)
        {
            _triggeredFull = true;
            OnHypnosisFull?.Invoke();
        }
        else if (CurrentPercent < maxHypnosisPercent)
        {
            _triggeredFull = false;
        }
    }

    private void ApplyFill(float fill)
    {
        if (hypnosisFillImage != null)
            hypnosisFillImage.fillAmount = fill;
    }
}