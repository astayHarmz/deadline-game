using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class officecontroller : MonoBehaviour
{
    public enum Direction
    {
        Front_Computer = 0,
        Left_Door = 1,
        Back_Window = 2,
        Right_Vent = 3
    }

    [Serializable]
    public struct SideView
    {
        public Direction direction;
        public Sprite staticSprite;
        public Sprite[] idleFrames;
        public Sprite[] turnLeftFrames;
        public Sprite[] turnRightFrames;
    }

    [Header("Настройки")]
    [SerializeField] private Direction startDirection = Direction.Front_Computer;
    [SerializeField] private float turnFrameRate = 24f;
    [SerializeField] private float idleFrameRate = 12f;

    [Header("Кнопки")]
    [SerializeField] private Button turnLeftButton;
    [SerializeField] private Button turnRightButton;

    [Header("Отображение")]
    [SerializeField] private Image uiImage;

    [Header("Стороны офиса")]
    [SerializeField] private SideView[] sides = new SideView[4];

    public Direction CurrentDirection { get; private set; }
    public bool IsTurning { get; private set; }
    public bool IsInputLocked { get; set; }

    public event Action<Direction> OnDirectionChanged;

    private Coroutine _turnRoutine;
    private Coroutine _idleRoutine;

    private void Awake()
    {
        CurrentDirection = startDirection;
        if (turnLeftButton != null)
            turnLeftButton.onClick.AddListener(TurnLeft);
        if (turnRightButton != null)
            turnRightButton.onClick.AddListener(TurnRight);

        CurrentDirection = startDirection;
        StartIdleAnimation(CurrentDirection);
        RefreshButtonsInteractable();
    }

    private void Update()
    {
        if (IsInputLocked || IsTurning)
            return;
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.aKey.wasPressedThisFrame)
            TurnLeft();
        else if (keyboard.dKey.wasPressedThisFrame)
            TurnRight();
    }

    public void TurnLeft()
    {
        Direction next = (Direction)(((int)CurrentDirection + 1) % 4);
        StartTurn(next, isLeft: true);
    }

    public void TurnRight()
    {
        Direction next = (Direction)(((int)CurrentDirection + 3) % 4);
        StartTurn(next, isLeft: false);
    }

    private void StartTurn(Direction targetDirection, bool isLeft)
    {
        if (_turnRoutine != null)
            StopCoroutine(_turnRoutine);

        if (_idleRoutine != null)
        {
            StopCoroutine(_idleRoutine);
            _idleRoutine = null;
        }

        _turnRoutine = StartCoroutine(TurnRoutine(targetDirection, isLeft));
    }

    private IEnumerator TurnRoutine(Direction targetDirection, bool isLeft)
    {   
        IsTurning = true;
        RefreshButtonsInteractable();
        SideView currentView = GetSideView(CurrentDirection);
        Sprite[] frames = isLeft ? currentView.turnLeftFrames : currentView.turnRightFrames;

        if (frames != null && frames.Length > 0)
        {
            float delay = 1f / Mathf.Max(1f, turnFrameRate);
            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] != null)
                    uiImage.sprite = frames[i];

                yield return new WaitForSeconds(delay);
            }
        }

        CurrentDirection = targetDirection;
        IsTurning = false;
        RefreshButtonsInteractable();
        OnDirectionChanged?.Invoke(CurrentDirection);
        StartIdleAnimation(CurrentDirection);
    }

    private void StartIdleAnimation(Direction dir)
    {
        
        if (_idleRoutine != null)
            StopCoroutine(_idleRoutine);

        SideView view = GetSideView(dir);
        if (view.idleFrames != null && view.idleFrames.Length > 0)
        {
            _idleRoutine = StartCoroutine(IdleRoutine(view.idleFrames));
        }
        else if (uiImage != null)
        {
            uiImage.sprite = view.staticSprite;
        }
    }

    private IEnumerator IdleRoutine(Sprite[] frames)
    {
        float delay = 1f / Mathf.Max(1f, idleFrameRate);
        int index = 0;

        while (true)
        {
            if (uiImage != null && frames[index] != null)
                uiImage.sprite = frames[index];

            index = (index + 1) % frames.Length;
            yield return new WaitForSeconds(delay);
        }
    }

    private SideView GetSideView(Direction dir)
    {
        for (int i = 0; i < sides.Length; i++)
        {
            if (sides[i].direction == dir)
                return sides[i];
        }
        return sides[0];
    }

    private void RefreshButtonsInteractable()
    {
        bool canTurn = !IsInputLocked && !IsTurning;
        if (turnLeftButton != null)
            turnLeftButton.interactable = canTurn;
        if (turnRightButton != null)
            turnRightButton.interactable = canTurn;
    }
}

