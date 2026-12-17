using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class TabletBatteryController : MonoBehaviour
{
    [Header("Связи")]
    [SerializeField] private CamerasController camerasController;
    [SerializeField] private Image batteryFillImage;
    [SerializeField] private Image staticNoiseImage;

    [Header("Батарея и тайминги (в секундах)")]
    [SerializeField, Min(0.1f)] private float maxViewDuration = 15f;
    [SerializeField, Min(0f)] private float rechargePercentPerSecond = 5f;
    [SerializeField, Min(0f)] private float rechargeDelayAfterDrain = 3f;

    [Header("Прозрачность помех")]
    [SerializeField, Range(0f, 1f)] private float idleNoiseAlpha = 0.25f;
    [SerializeField, Range(0f, 1f)] private float drainedNoiseAlpha = 1f;

    public float BatteryNormalized { get; private set; } = 1f;
    public bool IsDrained => BatteryNormalized <= 0f;

    public event Action OnBatteryDrained;
    public event Action OnBatteryRestored;

    private float _rechargeDelayTimer;
    private bool _wasDrained;

    private void Awake()
    {
        BatteryNormalized = 1f;
        UpdateVisuals();
    }

    private void OnEnable()
    {
        if (camerasController != null)
            camerasController.OnCamerasStateChanged += HandleCamerasStateChanged;

        UpdateVisuals();
    }

    private void OnDisable()
    {
        if (camerasController != null)
            camerasController.OnCamerasStateChanged -= HandleCamerasStateChanged;
    }

    private void Update()
    {
        bool viewingCameras = camerasController != null
                             && (camerasController.IsCamerasOpen || camerasController.IsTransitioning);

        if (viewingCameras)
        {
            DrainBattery(Time.deltaTime);
        }
        else
        {
            RechargeBattery(Time.deltaTime);
        }

        UpdateVisuals();
    }

    private void HandleCamerasStateChanged(bool isOpen)
    {
        UpdateVisuals();
    }

    private void DrainBattery(float deltaTime)
    {
        if (IsDrained)
            return;

        float drainRatePerSecond = 1f / Mathf.Max(0.1f, maxViewDuration);
        BatteryNormalized = Mathf.Max(0f, BatteryNormalized - drainRatePerSecond * deltaTime);

        if (BatteryNormalized <= 0f && !_wasDrained)
        {
            _wasDrained = true;
            _rechargeDelayTimer = rechargeDelayAfterDrain;
            OnBatteryDrained?.Invoke();
        }
    }

    private void RechargeBattery(float deltaTime)
    {
        if (BatteryNormalized >= 1f)
            return;

        if (_rechargeDelayTimer > 0f)
        {
            _rechargeDelayTimer = Mathf.Max(0f, _rechargeDelayTimer - deltaTime);
            return;
        }

        float rechargeRatePerSecond = rechargePercentPerSecond / 100f;
        BatteryNormalized = Mathf.Min(1f, BatteryNormalized + rechargeRatePerSecond * deltaTime);

        if (_wasDrained && BatteryNormalized > 0f)
        {
            _wasDrained = false;
            OnBatteryRestored?.Invoke();
        }
    }

    private void UpdateVisuals()
    {
        if (batteryFillImage != null)
            batteryFillImage.fillAmount = BatteryNormalized;

        if (staticNoiseImage != null)
        {
            Color color = staticNoiseImage.color;
            color.a = IsDrained ? drainedNoiseAlpha : idleNoiseAlpha;
            staticNoiseImage.color = color;
        }
    }
}