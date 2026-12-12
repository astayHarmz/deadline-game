using UnityEngine;

public class TriggerZoneController : MonoBehaviour
{
    [Header("Контроллер поворотов")]
    [SerializeField] private officecontroller controller;

    [Header("Триггеры")]
    [SerializeField] private GameObject computerTrigger;
    [SerializeField] private GameObject doorTrigger;

    [Header("Кнопки")]
    [SerializeField] private GameObject camerasButton;

    private void OnEnable()
    {
        if (controller != null)
            controller.OnDirectionChanged += HandleDirectionChanged;

        RefreshTriggers();
    }

    private void OnDisable()
    {
        if (controller != null)
            controller.OnDirectionChanged -= HandleDirectionChanged;
    }

    private void Update()
    {
        RefreshTriggers();
    }

    private void HandleDirectionChanged(officecontroller.Direction _)
    {
        RefreshTriggers();
    }

    public void RefreshTriggers()
    {
        if (controller == null)
            return;

        UpdateComputerTrigger();
        UpdateDoorTrigger();
        UpdateCamerasButton();
    }

    protected virtual void UpdateComputerTrigger()
    {
        bool shouldBeActive = CanInteractInDirection(officecontroller.Direction.Front_Computer);
        SetTriggerState(computerTrigger, shouldBeActive);
    }

    protected virtual void UpdateDoorTrigger()
    {
        bool shouldBeActive = CanInteractInDirection(officecontroller.Direction.Left_Door);
        SetTriggerState(doorTrigger, shouldBeActive);
    }

    protected virtual void UpdateCamerasButton()
    {
        bool shouldBeActive = CanInteractInDirection(officecontroller.Direction.Right_Vent);
        SetTriggerState(camerasButton, shouldBeActive);
    }

    protected bool CanInteractInDirection(officecontroller.Direction requiredDirection)
    {
        return controller != null
               && !controller.IsTurning
               && !controller.IsInputLocked
               && controller.CurrentDirection == requiredDirection;
    }

    protected static void SetTriggerState(GameObject trigger, bool shouldBeActive)
    {
        if (trigger != null && trigger.activeSelf != shouldBeActive)
            trigger.SetActive(shouldBeActive);
    }
}