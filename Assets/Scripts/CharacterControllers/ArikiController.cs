using System;
using UnityEngine;
using Random = UnityEngine.Random;

public sealed class ArikiController : MonoBehaviour
{
    private enum State
    {
        WaitingForOctopus,
        Showroom,
        Passive,
        Active,
        ServerActive,
        Attack
    }

    [Header("Связи")]
    [SerializeField] private CameraOccupantsService occupantsService;
    [SerializeField] private CameraData cameraData;
    [SerializeField] private CamerasController camerasController;
    [SerializeField] private TabletBatteryController batteryController;

    [Header("Индексы в CameraData")]
    [SerializeField] private int showroomIndex = 0;
    [SerializeField] private int[] route = { 1, 2, 4, 3 };
    [SerializeField] private int serverIndex = 5;

    [Header("Время в секундах")]
    [SerializeField, Min(0f)] private float showroomDelay = 5f;
    [SerializeField, Min(0f)] private float passiveDuration = 5f;
    [SerializeField, Min(0.1f)] private float activeDuration = 15f;
    [SerializeField, Min(0.1f)] private float serverActiveDuration = 15f;
    [SerializeField, Min(0.1f)] private float requiredWatchTime = 6f;
    [SerializeField, Range(0f, 1f)] private float serverVisitChance = 0.2f;

    public event Action OnAttack;
    public float WatchTime { get; private set; }

    private State _state;
    private int _routePosition;
    private int _cameraIndex = -1;
    private AnimatronicId _id;
    private float _remaining;
    private bool _octopusSeen;
    private bool _attackTriggered;

    private void Start()
    {
        if (occupantsService == null || camerasController == null || cameraData == null ||
            route == null || route.Length == 0 || !IsValidCamera(showroomIndex) ||
            !IsValidCamera(serverIndex) || !Array.TrueForAll(route, IsValidCamera))
        {
            Debug.LogError("[Ariki] Проверьте ссылки и индексы камер.", this);
            enabled = false;
            return;
        }

        Enter(State.WaitingForOctopus, showroomIndex, AnimatronicId.Ariki_Start, 0f);
    }

    private bool IsValidCamera(int index) => index >= 0 && index < cameraData.cameras.Count;

    private void LateUpdate()
    {
        if (_state == State.Attack)
            return;

        if (_state == State.WaitingForOctopus)
        {
            var occupants = cameraData.cameras[showroomIndex].animatronics;
            if (occupants.Contains(AnimatronicId.Octopus_Start) || occupants.Contains(AnimatronicId.Octopus))
                _octopusSeen = true;
            else if (_octopusSeen)
                Enter(State.Showroom, showroomIndex, AnimatronicId.Ariki_Passive, showroomDelay);
            return;
        }

        float delta = Time.deltaTime;
        bool performing = _state == State.Active || _state == State.ServerActive;
        bool batteryOk = batteryController == null || !batteryController.IsDrained;

        if (performing && batteryOk && camerasController.IsCamerasOpen && !camerasController.IsTransitioning &&
            camerasController.CurrentCameraIndex == _cameraIndex)
        {
            WatchTime += Mathf.Min(delta, _remaining);
        }

        _remaining -= delta;
        if (performing && (WatchTime >= requiredWatchTime || _remaining <= 0f))
            FinishPerformance(WatchTime >= requiredWatchTime);
        else if (_state == State.Showroom && _remaining <= 0f)
            EnterPassive();
        else if (_state == State.Passive && _remaining <= 0f)
            Enter(State.Active, route[_routePosition], AnimatronicId.Ariki_Active, activeDuration);
    }

    private void EnterPassive()
    {
        Enter(State.Passive, route[_routePosition], AnimatronicId.Ariki_Passive, passiveDuration);
        if (serverVisitChance >= 1f || Random.value < serverVisitChance)
            Enter(State.ServerActive, serverIndex, AnimatronicId.Ariki_Active, serverActiveDuration);
    }

    private void FinishPerformance(bool satisfied)
    {
        if (_state != State.ServerActive)
        {
            if (satisfied)
                _routePosition = Mathf.Max(0, _routePosition - 1);
            else if (_routePosition < route.Length - 1)
                _routePosition++;
            else
            {
                if (_attackTriggered)
                    return;

                _attackTriggered = true;
                _state = State.Attack;
                WatchTime = 0f;
                LeaveCamera();
                OnAttack?.Invoke();
                return;
            }
        }

        EnterPassive();
    }

    private void Enter(State state, int cameraIndex, AnimatronicId id, float duration)
    {
        LeaveCamera();
        _state = state;
        _remaining = duration;
        WatchTime = 0f;
        _cameraIndex = cameraIndex;
        _id = id;
        occupantsService.AddToCamera(cameraIndex, id);
    }

    private void LeaveCamera()
    {
        if (_cameraIndex >= 0 && occupantsService != null)
            occupantsService.RemoveFromCamera(_cameraIndex, _id);
        _cameraIndex = -1;
    }

    private void OnDestroy() => LeaveCamera();
}