using System.Collections;
using UnityEngine;

public class OctopusController : MonoBehaviour
{
    private enum RouteState
    {
        Cam1_Showroom,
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

    [Header("Настройки перемещения")]
    [SerializeField] private float moveDelay = 4f;
    [SerializeField] private bool useStartIdInCam1 = true;

    private RouteState _state;
    private int _currentLocationIndex = -1;
    private AnimatronicId _currentId;
    private Coroutine _moveRoutine;
    private bool _isActive;

    private void Start()
    {
        Activate();
    }

    public void Activate()
    {
        if (_isActive || occupantsService == null)
            return;
        
        _isActive = true;
        _state = RouteState.Cam1_Showroom;
        AnimatronicId startId = useStartIdInCam1 ? AnimatronicId.Octopus_Start : AnimatronicId.Octopus;
        PlaceAt(cam1Index, startId);
        RestartLoop();
    }

    public void Deactivate()
    {
        _isActive = false;
        if (_moveRoutine != null)
        {
            StopCoroutine(_moveRoutine);
            _moveRoutine = null;
        }
        ClearCurrentLocation();
    }

    public void RepelAttack()
    {
        if (!_isActive)
            return;

        ClearCurrentLocation();
        EnterCam3FromRepel();
        RestartLoop();
    }

    private void RestartLoop()
    {
        if (_moveRoutine != null)
            StopCoroutine(_moveRoutine);

        _moveRoutine = StartCoroutine(MoveLoop());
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
            case RouteState.Cam1_Showroom:
                PlaceAt(cam2Index, AnimatronicId.Octopus);
                _state = RouteState.Cam2;
                break;

            case RouteState.Cam2:
                EnterCam3RandomPosition();
                break;

            case RouteState.Cam3_HallStart:
                if (Random.value < 0.5f)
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

    private void EnterCam3RandomPosition()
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

    private void EnterCam3FromRepel()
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