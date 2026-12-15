using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VentButtonController : MonoBehaviour
{
    private enum VentState
    {
        Open,
        Closed,
        Cooldown
    }

    [Header("UI и связи")]
    [SerializeField] private CamerasController camerasController;
    [SerializeField] private Button ventButton;
    [SerializeField] private TMP_Text buttonLabel;
    [SerializeField] private int ventCameraIndex = 6;

    [Header("Тексты кнопки")]
    [SerializeField] private string closeLabel = "перекрыть воздуховод";
    [SerializeField] private string openLabel = "открыть воздуховод";

    [Header("Тайминги")]
    [SerializeField] private float autoOpenDelay = 15f;
    [SerializeField] private float cooldownDuration = 10f;

    public event Action<bool> OnVentStateChanged;

    public bool IsVentClosed => _state == VentState.Closed;

    private VentState _state = VentState.Open;
    private Coroutine _ventTimerRoutine;

    private void Awake()
    {
        if (ventButton != null)
            ventButton.onClick.AddListener(OnVentButtonClicked);

        RefreshVentButton();
    }

    private void OnEnable()
    {
        if (camerasController != null)
        {
            camerasController.OnCameraSwitched += OnCameraSwitched;
            camerasController.OnCamerasStateChanged += OnCamerasStateChanged;
        }

        RefreshVentButton();
    }

    private void OnDisable()
    {
        if (camerasController != null)
        {
            camerasController.OnCameraSwitched -= OnCameraSwitched;
            camerasController.OnCamerasStateChanged -= OnCamerasStateChanged;
        }

        RefreshVentButton();
    }

    private void OnDestroy()
    {
        if (ventButton != null)
            ventButton.onClick.RemoveListener(OnVentButtonClicked);
    }

    private void OnCameraSwitched(int _)
    {
        RefreshVentButton();
    }

    private void OnCamerasStateChanged(bool _)
    {
        RefreshVentButton();
    }

    public void OnVentButtonClicked()
    {
        if (!IsViewingVentCamera())
            return;

        if (_state == VentState.Open)
        {
            CloseVent();
        }
        else if (_state == VentState.Closed)
        {
            BeginVentCooldown();
        }
    }

    private bool IsViewingVentCamera()
    {
        return camerasController != null
               && camerasController.IsCamerasOpen
               && !camerasController.IsTransitioning
               && camerasController.CurrentCameraIndex == ventCameraIndex;
    }

    private void CloseVent()
    {
        CancelVentTimer();
        _state = VentState.Closed;
        RefreshVentButton();
        OnVentStateChanged?.Invoke(true);
        _ventTimerRoutine = StartCoroutine(VentAutoOpenTimer());
    }

    private void BeginVentCooldown()
    {
        CancelVentTimer();
        _state = VentState.Cooldown;
        RefreshVentButton();
        OnVentStateChanged?.Invoke(false);
        _ventTimerRoutine = StartCoroutine(VentCooldownTimer());
    }

    private IEnumerator VentAutoOpenTimer()
    {
        yield return new WaitForSeconds(autoOpenDelay);
        BeginVentCooldown();
    }

    private IEnumerator VentCooldownTimer()
    {
        yield return new WaitForSeconds(cooldownDuration);
        _state = VentState.Open;
        RefreshVentButton();
    }

    private void CancelVentTimer()
    {
        if (_ventTimerRoutine == null)
            return;

        StopCoroutine(_ventTimerRoutine);
        _ventTimerRoutine = null;
    }

    private void RefreshVentButton()
    {
        if (ventButton == null)
            return;

        bool visible = IsViewingVentCamera() && _state != VentState.Cooldown;
        ventButton.gameObject.SetActive(visible);

        if (!visible || buttonLabel == null)
            return;

        buttonLabel.text = _state == VentState.Closed ? openLabel : closeLabel;
    }
}