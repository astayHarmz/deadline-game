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
    [SerializeField] private GameObject blueScreen;

    public bool IsBlueScreen { get; private set; }

    public bool IsComputerOpen { get; private set; }
    public bool IsCloseLocked { get; private set; }

    public event Action<bool> OnComputerStateChanged;

    private void Awake()
    {
        if (toggleComputerButton != null)
            toggleComputerButton.onClick.AddListener(ToggleComputer);

        if (closeComputerButton != null)
            closeComputerButton.onClick.AddListener(CloseComputer);

        if (computerRoot != null)
            computerRoot.SetActive(false);

        SyncBlueScreen();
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
        SetCloseLocked(false);
        SetOfficeInputLocked(false);

        if (blueScreen != null)
            blueScreen.SetActive(false);
    }

    private void Update()
    {
        if (!IsComputerOpen)
            return;

        var keyboard = Keyboard.current;
        if (!IsCloseLocked && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            CloseComputer();
    }

    public void TriggerPermanentBlueScreen()
    {
        IsBlueScreen = true;
        SetCloseLocked(false);
        SyncBlueScreen();
    }

    public void SetCloseLocked(bool locked)
    {
        IsCloseLocked = locked;

        if (closeComputerButton != null)
            closeComputerButton.interactable = !locked;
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

        SyncBlueScreen();
        OnComputerStateChanged?.Invoke(true);
    }

    private void SyncBlueScreen()
    {
        if (blueScreen == null)
            return;

        bool shouldShow = IsBlueScreen && IsComputerOpen;
        if (shouldShow)
            blueScreen.transform.SetAsLastSibling();

        blueScreen.SetActive(shouldShow);
    }

    public void CloseComputer()
    {
        if (!IsComputerOpen || IsCloseLocked)
            return;

        IsComputerOpen = false;

        if (computerRoot != null)
            computerRoot.SetActive(false);

        SyncBlueScreen();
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