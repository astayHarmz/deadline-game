using System;
using System.Collections;
using UnityEngine;

public sealed class SavvaController : MonoBehaviour
{
    public enum HackState
    {
        Idle,
        PromptWaiting,
        MinigameActive,
        ComputerDisabled
    }

    [Header("Связи")]
    [SerializeField] private CameraOccupantsService occupantsService;

    [Header("Локация")]
    [SerializeField] private int cam6Index = 5;

    [Header("Тайминги (в секундах)")]
    [SerializeField, Min(1f)] private float hackInterval = 60f;
    [SerializeField, Min(1f)] private float promptTimeout = 20f;
    [SerializeField, Min(1f)] private float minigameTimeout = 25f;

    public HackState State { get; private set; } = HackState.Idle;
    public bool IsComputerDisabled => State == HackState.ComputerDisabled;

    public event Action OnHackPromptRequested;
    public event Action OnMinigameRequested;
    public event Action OnComputerDisabled;
    public event Action OnHackSucceeded;

    private Coroutine _cycleRoutine;
    private bool _hasActiveTag;

    private void Start()
    {
        if (occupantsService == null)
        {
            Debug.LogError("[Savva] Не назначен CameraOccupantsService.", this);
            enabled = false;
            return;
        }

        Debug.Log($"[Savva] Старт цикла ожидания. Интервал до следующего взлома: {hackInterval} сек.", this);
        StartIdleCycle();
    }

    private void OnDisable()
    {
        StopCycleRoutine();
        SetActiveTag(false);
    }

    public void AcceptHackInvite()
    {
        if (State != HackState.PromptWaiting)
        {
            Debug.LogWarning($"[Savva] AcceptHackInvite проигнорирован: текущее состояние {State}, ожидалось PromptWaiting.", this);
            return;
        }

        SetState(HackState.MinigameActive, $"Игрок принял приглашение. Запуск мини-игры (лимит: {minigameTimeout} сек.).");
        RestartCycle(MinigameRoutine());
        OnMinigameRequested?.Invoke();
    }

    public void DeclineHackInvite()
    {
        if (State != HackState.PromptWaiting)
        {
            Debug.LogWarning($"[Savva] DeclineHackInvite проигнорирован: текущее состояние {State}, ожидалось PromptWaiting.", this);
            return;
        }

        Debug.Log("[Savva] Игрок отказался от взлома.", this);
        DisableComputer("Отказ от приглашения на взлом.");
    }

    public void CompleteMinigame(bool success)
    {
        if (State != HackState.MinigameActive)
        {
            Debug.LogWarning($"[Savva] CompleteMinigame({success}) проигнорирован: текущее состояние {State}, ожидалось MinigameActive.", this);
            return;
        }

        if (!success)
        {
            Debug.Log("[Savva] Мини-игра провалена.", this);
            DisableComputer("Провал мини-игры.");
            return;
        }

        SetActiveTag(false);
        SetState(HackState.Idle, $"Мини-игра пройдена успешно. Возврат в Idle (следующий взлом через {hackInterval} сек.).");
        OnHackSucceeded?.Invoke();
        StartIdleCycle();
    }

    public void RepairComputer()
    {
        if (State != HackState.ComputerDisabled)
        {
            Debug.LogWarning($"[Savva] RepairComputer проигнорирован: текущее состояние {State}, ожидалось ComputerDisabled.", this);
            return;
        }

        SetActiveTag(false);
        SetState(HackState.Idle, $"Компьютер восстановлен. Возврат в Idle (следующий взлом через {hackInterval} сек.).");
        StartIdleCycle();
    }

    private void StartIdleCycle()
    {
        if (State == HackState.ComputerDisabled)
            return;

        RestartCycle(IdleRoutine());
    }

    private IEnumerator IdleRoutine()
    {
        yield return new WaitForSeconds(hackInterval);

        if (State != HackState.Idle)
            yield break;

        SetActiveTag(true);
        SetState(HackState.PromptWaiting, $"Время ожидания вышло. Отправлен запрос взлома (таймаут ответа: {promptTimeout} сек.).");
        OnHackPromptRequested?.Invoke();

        _cycleRoutine = StartCoroutine(PromptTimeoutRoutine());
    }

    private IEnumerator PromptTimeoutRoutine()
    {
        yield return new WaitForSeconds(promptTimeout);

        if (State == HackState.PromptWaiting)
        {
            Debug.Log("[Savva] Игрок не ответил на запрос вовремя.", this);
            DisableComputer("Истекло время ожидания ответа на запрос.");
        }
    }

    private IEnumerator MinigameRoutine()
    {
        yield return new WaitForSeconds(minigameTimeout);

        if (State == HackState.MinigameActive)
        {
            Debug.Log("[Savva] Игрок не успел пройти мини-игру вовремя.", this);
            DisableComputer("Истекло время мини-игры.");
        }
    }

    private void DisableComputer(string reason)
    {
        StopCycleRoutine();
        SetActiveTag(false);
        SetState(HackState.ComputerDisabled, $"Компьютер отключён. Причина: {reason}");
        OnComputerDisabled?.Invoke();
    }

    private void SetState(HackState nextState, string details = null)
    {
        HackState previousState = State;
        State = nextState;

        if (string.IsNullOrEmpty(details))
            Debug.Log($"[Savva] Состояние: {previousState} -> {State}", this);
        else
            Debug.Log($"[Savva] Состояние: {previousState} -> {State}. {details}", this);
    }

    private void RestartCycle(IEnumerator routine)
    {
        StopCycleRoutine();
        _cycleRoutine = StartCoroutine(routine);
    }

    private void StopCycleRoutine()
    {
        if (_cycleRoutine == null)
            return;

        StopCoroutine(_cycleRoutine);
        _cycleRoutine = null;
    }

    private void SetActiveTag(bool active)
    {
        if (occupantsService == null || _hasActiveTag == active)
            return;

        if (active)
        {
            occupantsService.AddToCamera(cam6Index, AnimatronicId.Savva_Active);
            Debug.Log($"[Savva] Выдан тег {AnimatronicId.Savva_Active} на камеру с индексом {cam6Index}.", this);
        }
        else
        {
            occupantsService.RemoveFromCamera(cam6Index, AnimatronicId.Savva_Active);
            Debug.Log($"[Savva] Снят тег {AnimatronicId.Savva_Active} с камеры с индексом {cam6Index}.", this);
        }

        _hasActiveTag = active;
    }
}