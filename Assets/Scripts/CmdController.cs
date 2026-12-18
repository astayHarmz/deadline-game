using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class CmdController : MonoBehaviour, IPointerClickHandler
{
    [Header("Связи")]
    [SerializeField] private ComputerController computerController;
    [SerializeField] private RectTransform cmdWindowArea;
    [SerializeField] private TMP_InputField commandInput;
    [SerializeField] private RectTransform logsRoot;
    [SerializeField] private TMP_Text logLinePrefab;
    [SerializeField] private GameObject blueScreen;

    [Header("Команда и сброс")]
    [SerializeField] private string resetCommand = "reset-lights";
    [SerializeField] private string unknownCommandText = "команда не найдена";
    [SerializeField, Range(2f, 3f)] private float resetDuration = 2.5f;

    public bool IsResetting { get; private set; }

    private readonly List<TMP_Text> _logLines = new List<TMP_Text>();
    private Coroutine _resetRoutine;
    private int _submittedFrame = -1;
    public event Action OnResetLightsCommandSubmitted;

    private void Awake()
    {
        if (blueScreen != null)
            blueScreen.SetActive(false);
    }

    private void OnEnable()
    {
        if (commandInput != null)
            commandInput.onSubmit.AddListener(Submit);

        if (Keyboard.current != null)
            Keyboard.current.onTextInput += HandleTextInput;
    }

    private void OnDisable()
    {
        if (commandInput != null)
            commandInput.onSubmit.RemoveListener(Submit);

        if (Keyboard.current != null)
            Keyboard.current.onTextInput -= HandleTextInput;

        StopReset();
    }

    private void LateUpdate()
    {
        if (IsResetting)
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
                EventSystem.current.SetSelectedGameObject(null);
            return;
        }

        if (!IsCommandFieldSelected())
            return;

        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            Submit(commandInput.text);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (IsResetting || commandInput == null)
            return;

        if (cmdWindowArea != null && !RectTransformUtility.RectangleContainsScreenPoint(
                cmdWindowArea, eventData.position, eventData.pressEventCamera))
        {
            return;
        }

        FocusCommandInput();
    }

    private void HandleTextInput(char c)
    {
        if (c != '\n' && c != '\r')
            return;

        if (!IsCommandFieldSelected())
            return;

        Submit(commandInput.text);
    }

    public void Submit(string rawCommand)
    {
        if (IsResetting || _submittedFrame == Time.frameCount)
            return;

        string command = string.IsNullOrWhiteSpace(rawCommand) ? string.Empty : rawCommand.Trim();
        if (command.Length == 0)
            return;

        _submittedFrame = Time.frameCount;
        ClearInput();
        AppendLog("> " + command);

        if (command.Equals(resetCommand, StringComparison.OrdinalIgnoreCase))
        {
            OnResetLightsCommandSubmitted?.Invoke();
            BeginReset();
        }
        else
            AppendLog(unknownCommandText);
    }

    private bool IsCommandFieldSelected()
    {
        return commandInput != null
               && EventSystem.current != null
               && EventSystem.current.currentSelectedGameObject == commandInput.gameObject;
    }

    private void FocusCommandInput()
    {
        if (commandInput == null || !commandInput.interactable)
            return;

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(commandInput.gameObject);

        commandInput.ActivateInputField();
        commandInput.caretPosition = commandInput.text.Length;
    }

    private void BeginReset()
    {
        if (_resetRoutine != null)
            StopCoroutine(_resetRoutine);
        ClearLogs();
        _resetRoutine = StartCoroutine(ResetRoutine());
    }

    private IEnumerator ResetRoutine()
    {
        IsResetting = true;

        if (computerController != null)
            computerController.SetCloseLocked(true);

        if (commandInput != null)
        {
            commandInput.DeactivateInputField();
            commandInput.interactable = false;
        }

        SetBlueScreenActive(true);

        yield return new WaitForSeconds(resetDuration);

        FinishReset();
    }

    private void StopReset()
    {
        if (_resetRoutine != null)
        {
            StopCoroutine(_resetRoutine);
            _resetRoutine = null;
        }

        FinishReset();
    }

    private void FinishReset()
    {
        _resetRoutine = null;
        IsResetting = false;

        SetBlueScreenActive(false);

        if (computerController != null)
            computerController.SetCloseLocked(false);

        if (commandInput != null)
        {
            commandInput.interactable = true;
            ClearInput();
            FocusCommandInput();
        }
    }

    private void SetBlueScreenActive(bool active)
    {
        if (blueScreen == null)
            return;

        blueScreen.SetActive(active);

        if (active && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        foreach (Graphic graphic in blueScreen.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;
    }

    private void ClearInput()
    {
        if (commandInput == null)
            return;

        commandInput.text = string.Empty;
    }

    private void AppendLog(string message)
    {
        if (logsRoot == null || logLinePrefab == null)
            return;

        ClearLogs();

        TMP_Text line = Instantiate(logLinePrefab, logsRoot);
        line.text = message;
        line.raycastTarget = false;
        line.gameObject.SetActive(true);
        _logLines.Add(line);
    }

    private void ClearLogs()
    {
        for (int i = 0; i < _logLines.Count; i++)
        {
            if (_logLines[i] != null)
                Destroy(_logLines[i].gameObject);
        }

        _logLines.Clear();
    }
}
