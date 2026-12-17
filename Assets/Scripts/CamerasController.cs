using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CamerasController : MonoBehaviour
{
    [Serializable]
    public struct CameraFeed
    {
        public string label;
        public Button selectButton;
        public Sprite staticSprite;
        public Sprite[] animFrames;
    }

    [Header("Связи")]
    [SerializeField] private Button openCamerasButton;
    [SerializeField] private GameObject camerasRoot;
    [SerializeField] private Image cameraFeedImage;
    [SerializeField] private OfficeController officeController;

    [Header("Анимация планшета")]
    [SerializeField] private Image transitionAnimImage;
    [SerializeField] private Sprite[] openAnimFrames;
    [SerializeField] private float animFrameRate = 24f;

    [Header("Камеры (клавиши 1-7)")]
    [SerializeField] private CameraFeed[] cameras = new CameraFeed[7];
    [SerializeField] private int startCameraIndex = 0;
    [SerializeField] private float cameraAnimFrameRate = 12f;

    public bool IsCamerasOpen { get; private set; }
    public bool IsTransitioning { get; private set; }
    public int CurrentCameraIndex { get; private set; }

    public event Action<bool> OnCamerasStateChanged;
    public event Action<int> OnCameraSwitched;

    private Coroutine _transitionRoutine;
    private Coroutine _cameraAnimRoutine;

    private void Awake()
    {
        CurrentCameraIndex = Mathf.Clamp(startCameraIndex, 0, Mathf.Max(0, cameras.Length - 1));

        if (openCamerasButton != null)
            openCamerasButton.onClick.AddListener(OpenCameras);

        RegisterCameraButtons();

        if (camerasRoot != null)
            camerasRoot.SetActive(false);

        if (transitionAnimImage != null)
            transitionAnimImage.gameObject.SetActive(false);

        if (cameraFeedImage != null)
            cameraFeedImage.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (openCamerasButton != null)
            openCamerasButton.onClick.RemoveListener(OpenCameras);

        UnregisterCameraButtons();
    }

    private void OnDisable()
    {
        StopCameraAnim();
        SetOfficeInputLocked(false);
    }

    private void Update()
    {
        if (IsTransitioning || !IsCamerasOpen)
            return;

        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            CloseCameras();
            return;
        }

        HandleNumberKeys(keyboard);
    }

    private void HandleNumberKeys(Keyboard keyboard)
    {
        if (keyboard.digit1Key.wasPressedThisFrame) SelectCamera(0);
        else if (keyboard.digit2Key.wasPressedThisFrame) SelectCamera(1);
        else if (keyboard.digit3Key.wasPressedThisFrame) SelectCamera(2);
        else if (keyboard.digit4Key.wasPressedThisFrame) SelectCamera(3);
        else if (keyboard.digit5Key.wasPressedThisFrame) SelectCamera(4);
        else if (keyboard.digit6Key.wasPressedThisFrame) SelectCamera(5);
        else if (keyboard.digit7Key.wasPressedThisFrame) SelectCamera(6);
    }

    private void RegisterCameraButtons()
    {
        if (cameras == null)
            return;

        for (int i = 0; i < cameras.Length; i++)
        {
            int index = i;
            if (cameras[i].selectButton != null)
                cameras[i].selectButton.onClick.AddListener(() => OnCameraButtonClicked(index));
        }
    }

    private void UnregisterCameraButtons()
    {
        if (cameras == null)
            return;

        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i].selectButton != null)
                cameras[i].selectButton.onClick.RemoveAllListeners();
        }
    }

    private void OnCameraButtonClicked(int index)
    {
        if (IsTransitioning)
            return;

        if (!IsCamerasOpen)
        {
            if (!CanOpenCameras())
                return;

            CurrentCameraIndex = Mathf.Clamp(index, 0, Mathf.Max(0, cameras.Length - 1));
            StartOpenRoutine();
            return;
        }

        SelectCamera(index);
    }

    private bool CanOpenCameras()
    {
        if (IsCamerasOpen || IsTransitioning)
            return false;

        if (officeController != null &&
            (officeController.IsTurning || officeController.IsInputLocked ||
             officeController.CurrentDirection != OfficeController.Direction.Right_Vent))
        {
            return false;
        }

        return true;
    }

    public void OpenCameras()
    {
        if (!CanOpenCameras())
            return;

        StartOpenRoutine();
    }

    public void CloseCameras()
    {
        if (!IsCamerasOpen || IsTransitioning)
            return;

        StartCloseRoutine();
    }

    public void SelectCamera(int index)
    {
        if (cameras == null || cameras.Length == 0 || index < 0 || index >= cameras.Length)
            return;

        CurrentCameraIndex = index;
        ApplyCameraFeed(CurrentCameraIndex);
        OnCameraSwitched?.Invoke(CurrentCameraIndex);
    }

    private void StartOpenRoutine()
    {
        if (_transitionRoutine != null)
            StopCoroutine(_transitionRoutine);

        _transitionRoutine = StartCoroutine(OpenRoutine());
    }

    private void StartCloseRoutine()
    {
        if (_transitionRoutine != null)
            StopCoroutine(_transitionRoutine);

        _transitionRoutine = StartCoroutine(CloseRoutine());
    }

    private IEnumerator OpenRoutine()
    {
        IsTransitioning = true;
        SetOfficeInputLocked(true);
        StopCameraAnim();

        if (camerasRoot != null)
            camerasRoot.SetActive(true);

        if (cameraFeedImage != null)
            cameraFeedImage.gameObject.SetActive(false);

        if (transitionAnimImage != null && openAnimFrames != null && openAnimFrames.Length > 0)
        {
            transitionAnimImage.gameObject.SetActive(true);
            yield return PlayTransitionFrames(openAnimFrames, reverse: false);
        }

        if (cameraFeedImage != null)
            cameraFeedImage.gameObject.SetActive(true);

        ApplyCameraFeed(CurrentCameraIndex);

        if (transitionAnimImage != null)
            transitionAnimImage.gameObject.SetActive(false);

        IsCamerasOpen = true;
        IsTransitioning = false;
        _transitionRoutine = null;
        OnCamerasStateChanged?.Invoke(true);
        OnCameraSwitched?.Invoke(CurrentCameraIndex);
    }

    private IEnumerator CloseRoutine()
    {
        IsTransitioning = true;
        StopCameraAnim();

        if (cameraFeedImage != null)
            cameraFeedImage.gameObject.SetActive(false);

        if (transitionAnimImage != null && openAnimFrames != null && openAnimFrames.Length > 0)
        {
            transitionAnimImage.gameObject.SetActive(true);
            yield return PlayTransitionFrames(openAnimFrames, reverse: true);
        }

        if (transitionAnimImage != null)
            transitionAnimImage.gameObject.SetActive(false);

        if (cameraFeedImage != null)
            cameraFeedImage.gameObject.SetActive(false);

        if (camerasRoot != null)
            camerasRoot.SetActive(false);

        IsCamerasOpen = false;
        IsTransitioning = false;
        _transitionRoutine = null;
        SetOfficeInputLocked(false);
        OnCamerasStateChanged?.Invoke(false);
    }

    private void SetOfficeInputLocked(bool locked)
    {
        if (officeController != null)
            officeController.IsInputLocked = locked;
    }

    private IEnumerator PlayTransitionFrames(Sprite[] frames, bool reverse)
    {
        float delay = 1f / Mathf.Max(1f, animFrameRate);

        if (!reverse)
        {
            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] != null && transitionAnimImage != null)
                    transitionAnimImage.sprite = frames[i];

                yield return new WaitForSeconds(delay);
            }
        }
        else
        {
            for (int i = frames.Length - 1; i >= 0; i--)
            {
                if (frames[i] != null && transitionAnimImage != null)
                    transitionAnimImage.sprite = frames[i];

                yield return new WaitForSeconds(delay);
            }
        }
    }

    private void ApplyCameraFeed(int index)
    {
        StopCameraAnim();

        if (cameraFeedImage == null || cameras == null || index < 0 || index >= cameras.Length)
            return;

        CameraFeed feed = cameras[index];
        if (feed.animFrames != null && feed.animFrames.Length > 0)
        {
            _cameraAnimRoutine = StartCoroutine(CameraAnimRoutine(feed.animFrames));
        }
        else if (feed.staticSprite != null)
        {
            cameraFeedImage.sprite = feed.staticSprite;
        }
    }

    private IEnumerator CameraAnimRoutine(Sprite[] frames)
    {
        float delay = 1f / Mathf.Max(1f, cameraAnimFrameRate);
        int index = 0;

        while (true)
        {
            if (cameraFeedImage != null && frames[index] != null)
                cameraFeedImage.sprite = frames[index];

            index = (index + 1) % frames.Length;
            yield return new WaitForSeconds(delay);
        }
    }

    private void StopCameraAnim()
    {
        if (_cameraAnimRoutine != null)
        {
            StopCoroutine(_cameraAnimRoutine);
            _cameraAnimRoutine = null;
        }
    }
}