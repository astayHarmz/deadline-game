using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class ComputerController : MonoBehaviour
{
    [Header("Связи")]
    [SerializeField] private Button toggleComputerButton;
    [SerializeField] private Button closeComputerButton;
    [SerializeField] private GameObject computerRoot;
    [SerializeField] private OfficeController officeController;
    [SerializeField] private SavvaController savvaController;

    public bool IsComputerOpen { get; private set; }

    public event Action<bool> OnComputerStateChanged;

    private void Awake()
    {
        if (toggleComputerButton != null)
            toggleComputerButton.onClick.AddListener(ToggleComputer);

        if (closeComputerButton != null)
            closeComputerButton.onClick.AddListener(CloseComputer);

        if (computerRoot != null)
            computerRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        if (toggleComputerButton != null)
            toggleComputerButton.onClick.RemoveListener(ToggleComputer);

        if (closeComputerButton != null)
            closeComputerButton.onClick.RemoveListener(CloseComputer);
    }

    private void OnDisable()
    {
        SetOfficeInputLocked(false);
    }

    private void Update()
    {
        if (!IsComputerOpen)
            return;

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            CloseComputer();
    }

    public void ToggleComputer()
    {
        if (IsComputerOpen)
            CloseComputer();
        else
            OpenComputer();
    }

    public void OpenComputer()
    {
        if (!CanOpenComputer())
            return;

        IsComputerOpen = true;
        SetOfficeInputLocked(true);

        if (computerRoot != null)
            computerRoot.SetActive(true);

        OnComputerStateChanged?.Invoke(true);
    }

    public void CloseComputer()
    {
        if (!IsComputerOpen)
            return;

        IsComputerOpen = false;

        if (computerRoot != null)
            computerRoot.SetActive(false);

        SetOfficeInputLocked(false);
        OnComputerStateChanged?.Invoke(false);
    }

    private bool CanOpenComputer()
    {
        if (IsComputerOpen)
            return false;

        if (officeController != null)
        {
            if (officeController.IsTurning || officeController.IsInputLocked)
                return false;

            if (officeController.CurrentDirection != OfficeController.Direction.Front_Computer)
                return false;
        }

        return true;
    }

    private void SetOfficeInputLocked(bool locked)
    {
        if (officeController != null)
            officeController.IsInputLocked = locked;
    }
}