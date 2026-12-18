using System;
using UnityEngine;

public sealed class EndGameController : MonoBehaviour
{
    public enum EndState
    {
        None,
        Victory,
        GameOver
    }

    [Header("Экраны финала")]
    [SerializeField] private GameObject victoryRoot;
    [SerializeField] private GameObject gameOverRoot;

    [Header("Системы для остановки")]
    [SerializeField] private OfficeController officeController;
    [SerializeField] private ComputerController computerController;
    [SerializeField] private OctopusController octopusController;
    [SerializeField] private ArikiController arikiController;
    [SerializeField] private SavvaController savvaController;
    [SerializeField] private SavvaMinigameController savvaMinigameController;
    [SerializeField] private CmdController cmdController;
    [SerializeField] private AiWindowController aiWindowController;
    [SerializeField] private MonoBehaviour[] extraBehavioursToDisable;

    public EndState CurrentEndState { get; private set; } = EndState.None;
    public bool IsEnded => CurrentEndState != EndState.None;

    public event Action<string> OnGameOver;
    public event Action OnVictory;

    private void Awake()
    {
        if (victoryRoot != null)
            victoryRoot.SetActive(false);

        if (gameOverRoot != null)
            gameOverRoot.SetActive(false);
    }

    private void OnEnable()
    {
        if (octopusController != null)
            octopusController.OnHypnosisCompleted += HandleOctopusAttack;

        if (arikiController != null)
            arikiController.OnAttack += HandleArikiAttack;

        if (aiWindowController != null)
            aiWindowController.OnProgressCompleted += CompleteCoursework;
    }

    private void OnDisable()
    {
        if (octopusController != null)
            octopusController.OnHypnosisCompleted -= HandleOctopusAttack;

        if (arikiController != null)
            arikiController.OnAttack -= HandleArikiAttack;

        if (aiWindowController != null)
            aiWindowController.OnProgressCompleted -= CompleteCoursework;
    }

    public void ReportCourseworkProgress(float percent)
    {
        if (percent >= 100f)
            CompleteCoursework();
    }

    public void CompleteCoursework()
    {
        if (IsEnded)
            return;

        CurrentEndState = EndState.Victory;
        StopGameplaySystems();

        if (victoryRoot != null)
            victoryRoot.SetActive(true);

        OnVictory?.Invoke();
    }

    public void TriggerGameOver(string reason)
    {
        if (IsEnded)
            return;

        CurrentEndState = EndState.GameOver;
        StopGameplaySystems();

        if (gameOverRoot != null)
            gameOverRoot.SetActive(true);

        OnGameOver?.Invoke(reason);
    }

    public void HandleArikiAttack()
    {
        TriggerGameOver("ArikiAttack");
    }

    private void HandleOctopusAttack()
    {
        TriggerGameOver("OctopusHypnosis");
    }

    private void StopGameplaySystems()
    {
        if (computerController != null)
        {
            computerController.SetCloseLocked(false);
            if (computerController.IsComputerOpen)
                computerController.CloseComputer();
            computerController.enabled = false;
        }

        if (officeController != null)
        {
            officeController.IsInputLocked = true;
            officeController.enabled = false;
        }

        if (octopusController != null)
        {
            octopusController.Deactivate();
            octopusController.enabled = false;
        }

        if (arikiController != null)
            arikiController.enabled = false;

        if (savvaMinigameController != null)
            savvaMinigameController.enabled = false;

        if (savvaController != null)
            savvaController.enabled = false;

        if (cmdController != null)
            cmdController.enabled = false;
        
        if (aiWindowController != null)
            aiWindowController.enabled = false;

        if (extraBehavioursToDisable == null)
            return;

        for (int i = 0; i < extraBehavioursToDisable.Length; i++)
        {
            if (extraBehavioursToDisable[i] != null)
                extraBehavioursToDisable[i].enabled = false;
        }
    }
}