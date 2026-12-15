using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

public class OctopusController : MonoBehaviour
{
    private enum RouteState
    {
        Cam1_Start,
        Cam1_Active,
        Cam2,
        Cam3_HallStart,
        Cam3_HallEnd,
        Cam4_Workshop,
        Cam5,
        Cam7_Vent,
        AtDoor,
        AtWindow
    }

    [Header("Связи")]
    [SerializeField] private CameraOccupantsService occupantsService;
    [SerializeField] private VentButtonController ventButtonController;

    [Header("Индексы локаций в CameraData")]
    [SerializeField] private int cam1Index = 0;
    [SerializeField] private int cam2Index = 1;
    [SerializeField] private int cam3Index = 2;
    [SerializeField] private int cam4Index = 3;
    [SerializeField] private int cam5Index = 4;
    [SerializeField] private int cam7Index = 6;
    [SerializeField] private int windowIndex = 7;
    [SerializeField] private int doorIndex = 8;

    [Header("Настройки перемещения и защиты")]
    [SerializeField] private float moveDelay = 4f;
    [SerializeField] private bool useStartIdInCam1 = true;
    [SerializeField] private int doorClicksRequired = 3;
    [SerializeField] private string windowResetCommand = "reset-lights";
    [SerializeField] private bool listenKeyboardInput = true;
    [SerializeField] private float ventCloseRepelDelay = 5f;

    [Header("Шкала гипноза")]
    [SerializeField] private float hypnosisPerSecond = 1f;
    [SerializeField] private float maxHypnosis = 100f;

    public float Hypnosis { get; private set; }
    public event Action<float> OnHypnosisChanged;
    public event Action OnHypnosisCompleted;

    private RouteState _state;
    private int _currentLocationIndex = -1;
    private AnimatronicId _currentId;
    private Coroutine _moveRoutine;
    private Coroutine _ventRepelRoutine;
    private bool _isActive;
    private bool _hypnosisCompletedTriggered;
    private int _lastLoggedHypnosisTen = 0;
    private int _doorClicks;
    private readonly StringBuilder _inputBuffer = new StringBuilder();

    private void Start()
    {
        Activate();
    }

    private void OnEnable()
    {
        if (Keyboard.current != null)
            Keyboard.current.onTextInput += HandleTextInput;

        if (ventButtonController != null)
            ventButtonController.OnVentStateChanged += HandleVentStateChanged;

        EvaluateVentRepelTimer();
    }

    private void OnDisable()
    {
        if (Keyboard.current != null)
            Keyboard.current.onTextInput -= HandleTextInput;

        if (ventButtonController != null)
            ventButtonController.OnVentStateChanged -= HandleVentStateChanged;

        StopVentRepelTimer();
    }

    private void HandleTextInput(char c)
    {
        if (!_isActive || !listenKeyboardInput)
            return;

        if (c == '\b')
        {
            if (_inputBuffer.Length > 0)
                _inputBuffer.Length--;
        }
        else if (!char.IsControl(c))
        {
            _inputBuffer.Append(c);
        }
    }

    private void Update()
    {
        if (!_isActive)
            return;

        if (listenKeyboardInput)
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            {
                string line = _inputBuffer.ToString();
                _inputBuffer.Clear();
                SubmitCommand(line);
            }
        }

        UpdateHypnosis();
    }

    private void UpdateHypnosis()
    {
        if (!IsAtThreatPosition())
            return;

        int currentTen = Mathf.FloorToInt(Hypnosis / 10f);
        if (currentTen > _lastLoggedHypnosisTen)
        {
            _lastLoggedHypnosisTen = currentTen;
            Debug.Log($"[Octopus] Гипноз: {currentTen * 10}%");
        }
        
        float next = Mathf.Min(maxHypnosis, Hypnosis + hypnosisPerSecond * Time.deltaTime);
        if (!Mathf.Approximately(next, Hypnosis))
        {
            Hypnosis = next;
            OnHypnosisChanged?.Invoke(Hypnosis);
        }

        if (!_hypnosisCompletedTriggered && Hypnosis >= maxHypnosis)
        {
            _hypnosisCompletedTriggered = true;
            OnHypnosisCompleted?.Invoke();
            HandleHypnosisCompleted();
        }
    }

    private bool IsAtThreatPosition()
    {
        return _state == RouteState.AtDoor
               || _state == RouteState.AtWindow
               || _state == RouteState.Cam7_Vent;
    }

    private void ResetHypnosis()
    {
        _hypnosisCompletedTriggered = false;
        if (Hypnosis > 0f)
        {
            Hypnosis = 0f;
            OnHypnosisChanged?.Invoke(Hypnosis);
        }
    }

    private void HandleHypnosisCompleted()
    {
        // Скример и смерть добавим позже
    }

    public void OnDoorTriggerClicked()
    {
        if (!_isActive || _state != RouteState.AtDoor)
            return;

        _doorClicks++;
        if (_doorClicks >= doorClicksRequired)
            RepelAttack();
    }

    public void SubmitCommand(string command)
    {
        if (!_isActive || string.IsNullOrWhiteSpace(command))
            return;

        if (_state == RouteState.AtWindow &&
            command.Trim().Equals(windowResetCommand, StringComparison.OrdinalIgnoreCase))
        {
            RepelAttack();
        }
    }

    public void Activate()
    {
        if (_isActive || occupantsService == null)
            return;

        _isActive = true;
        _doorClicks = 0;
        _inputBuffer.Clear();
        ResetHypnosis();

        if (useStartIdInCam1)
        {
            _state = RouteState.Cam1_Start;
            PlaceAt(cam1Index, AnimatronicId.Octopus_Start);
        }
        else
        {
            _state = RouteState.Cam1_Active;
            PlaceAt(cam1Index, AnimatronicId.Octopus);
        }

        RestartLoop();
    }

    public void Deactivate()
    {
        _isActive = false;
        _doorClicks = 0;
        ResetHypnosis();
        StopMoveLoop();
        StopVentRepelTimer();
        ClearCurrentLocation();
    }

    public void RepelAttack()
    {
        if (!_isActive)
            return;

        _doorClicks = 0;
        ResetHypnosis();
        StopVentRepelTimer();
        ClearCurrentLocation();
        EnterCam3();
        RestartLoop();
    }

    private void HandleVentStateChanged(bool _)
    {
        EvaluateVentRepelTimer();
    }

    private void EvaluateVentRepelTimer()
    {
        bool shouldWait = _isActive
                          && _state == RouteState.Cam7_Vent
                          && ventButtonController != null
                          && ventButtonController.IsVentClosed;

        if (!shouldWait)
        {
            StopVentRepelTimer();
            return;
        }

        if (_ventRepelRoutine == null)
            _ventRepelRoutine = StartCoroutine(VentRepelRoutine());
    }

    private IEnumerator VentRepelRoutine()
    {
        yield return new WaitForSeconds(ventCloseRepelDelay);
        _ventRepelRoutine = null;

        if (_isActive
            && _state == RouteState.Cam7_Vent
            && ventButtonController != null
            && ventButtonController.IsVentClosed)
        {
            RepelAttack();
        }
    }

    private void StopVentRepelTimer()
    {
        if (_ventRepelRoutine == null)
            return;

        StopCoroutine(_ventRepelRoutine);
        _ventRepelRoutine = null;
    }

    private void RestartLoop()
    {
        StopMoveLoop();
        _moveRoutine = StartCoroutine(MoveLoop());
    }

    private void StopMoveLoop()
    {
        if (_moveRoutine == null)
            return;

        StopCoroutine(_moveRoutine);
        _moveRoutine = null;
    }

    private IEnumerator MoveLoop()
    {
        while (_isActive)
        {
            yield return new WaitForSeconds(moveDelay);
            if (!_isActive)
                yield break;

            StepRoute();
        }
    }

    private void StepRoute()
    {
        switch (_state)
        {
            case RouteState.Cam1_Start:
                PlaceAt(cam1Index, AnimatronicId.Octopus);
                _state = RouteState.Cam1_Active;
                break;

            case RouteState.Cam1_Active:
                PlaceAt(cam2Index, AnimatronicId.Octopus);
                _state = RouteState.Cam2;
                break;

            case RouteState.Cam2:
                EnterCam3();
                break;

            case RouteState.Cam3_HallStart:
                if (Random.value < 0.6f)
                {
                    PlaceAt(cam4Index, AnimatronicId.Octopus);
                    _state = RouteState.Cam4_Workshop;
                }
                else
                {
                    PlaceAt(cam5Index, AnimatronicId.Octopus);
                    _state = RouteState.Cam5;
                }
                break;

            case RouteState.Cam3_HallEnd:
                PlaceAt(windowIndex, AnimatronicId.Octopus);
                _state = RouteState.AtWindow;
                break;

            case RouteState.Cam4_Workshop:
                PlaceAt(doorIndex, AnimatronicId.Octopus);
                _doorClicks = 0;
                _state = RouteState.AtDoor;
                break;

            case RouteState.Cam5:
                PlaceAt(cam7Index, AnimatronicId.Octopus);
                _state = RouteState.Cam7_Vent;
                EvaluateVentRepelTimer();
                break;

            case RouteState.Cam7_Vent:
            case RouteState.AtDoor:
            case RouteState.AtWindow:
                break;
        }
    }

    private void EnterCam3()
    {
        if (Random.value < 0.8f)
        {
            PlaceAt(cam3Index, AnimatronicId.Octopus);
            _state = RouteState.Cam3_HallStart;
        }
        else
        {
            PlaceAt(cam3Index, AnimatronicId.Octopus_Window);
            _state = RouteState.Cam3_HallEnd;
        }
    }

    private void PlaceAt(int locationIndex, AnimatronicId id)
    {
        if (occupantsService == null)
            return;

        if (_currentLocationIndex >= 0)
            occupantsService.RemoveFromCamera(_currentLocationIndex, _currentId);

        _currentLocationIndex = locationIndex;
        _currentId = id;
        occupantsService.AddToCamera(_currentLocationIndex, _currentId);
    }

    private void ClearCurrentLocation()
    {
        if (occupantsService != null && _currentLocationIndex >= 0)
            occupantsService.RemoveFromCamera(_currentLocationIndex, _currentId);

        _currentLocationIndex = -1;
    }
}