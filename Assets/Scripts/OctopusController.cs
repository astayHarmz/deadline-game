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

    private RouteState _state;
    private int _currentLocationIndex = -1;
    private AnimatronicId _currentId;
    private Coroutine _moveRoutine;
    private bool _isActive;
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
    }

    private void OnDisable()
    {
        if (Keyboard.current != null)
            Keyboard.current.onTextInput -= HandleTextInput;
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
        if (!_isActive || !listenKeyboardInput)
            return;

        var kb = Keyboard.current;
        if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
        {
            string line = _inputBuffer.ToString();
            _inputBuffer.Clear();
            SubmitCommand(line);
        }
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
        StopMoveLoop();
        ClearCurrentLocation();
    }

    public void RepelAttack()
    {
        if (!_isActive)
            return;

        _doorClicks = 0;
        ClearCurrentLocation();
        EnterCam3();
        RestartLoop();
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
                if (Random.value < 1f)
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
                break;

            case RouteState.Cam7_Vent:
            case RouteState.AtDoor:
            case RouteState.AtWindow:
                break;
        }
    }

    private void EnterCam3()
    {
        if (Random.value < 0.5f)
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