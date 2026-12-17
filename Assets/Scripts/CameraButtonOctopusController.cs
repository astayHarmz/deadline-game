
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Events;
using System;

public class CameraButtonOctopusController : MonoBehaviour
{
    [Serializable]
    public class CameraButtonData
    {
        [Header("Camera Settings")]
        public int cameraID;
        public string roomName;

        [Header("Button References")]
        public Button button;
        public TMP_Text buttonText;

        [Header("Button Sprites")]
        public Sprite normalSprite;
        public Sprite activeSprite;

        [Header("Text Colors")]
        public Color normalTextColor = Color.white;
        public Color activeTextColor = Color.green;

        [HideInInspector]
        public Image buttonImage;

        [HideInInspector]
        public UnityAction clickAction;
    }

    [Header("Camera Name Display")]
    [SerializeField] private TMP_Text cameraNameText;

    [Header("Camera Buttons")]
    [SerializeField] private CameraButtonData[] cameraButtons;

    [Header("Initial Camera")]
    [SerializeField] private int initialCameraID = 1;

    private int selectedCamera = -1;

    private void Start()
    {
        foreach (CameraButtonData camera in cameraButtons)
        {
            if (camera.button == null)
                continue;

            camera.buttonImage =
                camera.button.GetComponent<Image>();

            int id = camera.cameraID;

            camera.clickAction = () => SelectCamera(id);

            camera.button.onClick.AddListener(
                camera.clickAction
            );
        }

        SelectCamera(initialCameraID);
    }

    public void SelectCamera(int cameraID)
    {
        CameraButtonData selected = null;

        foreach (CameraButtonData camera in cameraButtons)
        {
            if (camera.cameraID == cameraID)
            {
                selected = camera;
                break;
            }
        }

        if (selected == null)
        {
            Debug.LogWarning("Camera ID not found: " + cameraID);
            return;
        }

        selectedCamera = cameraID;

        UpdateButtonStates();

        // Update room name
        if (cameraNameText != null)
        {
            cameraNameText.text = selected.roomName;
        }

        // Future camera switching logic
        Debug.Log("Selected camera: " + selected.roomName);
    }

    private void UpdateButtonStates()
    {
        foreach (CameraButtonData camera in cameraButtons)
        {
            bool isSelected =
                camera.cameraID == selectedCamera;

            // Change button sprite
            if (camera.buttonImage != null)
            {
                camera.buttonImage.sprite = isSelected
                    ? camera.activeSprite
                    : camera.normalSprite;
            }

            // Change button text color
            if (camera.buttonText != null)
            {
                camera.buttonText.color = isSelected
                    ? camera.activeTextColor
                    : camera.normalTextColor;
            }
        }
    }

    private void OnDestroy()
    {
        foreach (CameraButtonData camera in cameraButtons)
        {
            if (camera.button != null &&
                camera.clickAction != null)
            {
                camera.button.onClick.RemoveListener(
                    camera.clickAction
                );
            }
        }
    }
}
