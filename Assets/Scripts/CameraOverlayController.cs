using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CameraOverlayController : MonoBehaviour
{
    [Serializable]
    public struct CameraOverlayVariant
    {
        public string label;
        public AnimatronicId[] occupants;
        public Sprite staticSprite;
        public Sprite[] animFrames;
    }

    [Serializable]
    public struct CameraOverlayConfig
    {
        public string cameraLabel;
        public CameraOverlayVariant[] variants;
    }

    [Header("Связи")]
    [SerializeField] private CamerasController camerasController;
    [SerializeField] private CameraOccupantsService occupantsService;
    [SerializeField] private CameraData cameraData;
    [SerializeField] private Image overlayImage;

    [Header("Анимация")]
    [SerializeField] private float frameRate = 12f;

    [Header("Варианты")]
    [SerializeField] private CameraOverlayConfig[] cameraConfigs = new CameraOverlayConfig[7];

    private Coroutine _animRoutine;

    private void Awake()
    {
        if (overlayImage != null)
            overlayImage.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (camerasController != null)
        {
            camerasController.OnCameraSwitched += HandleCameraSwitched;
            camerasController.OnCamerasStateChanged += HandleCamerasStateChanged;
        }

        if (occupantsService != null)
            occupantsService.OnCameraChanged += HandleCameraChanged;

        Refresh();
    }

    private void OnDisable()
    {
        if (camerasController != null)
        {
            camerasController.OnCameraSwitched -= HandleCameraSwitched;
            camerasController.OnCamerasStateChanged -= HandleCamerasStateChanged;
        }

        if (occupantsService != null)
            occupantsService.OnCameraChanged -= HandleCameraChanged;

        StopAnim();
    }

    private void HandleCameraSwitched(int _)
    {
        Refresh();
    }

    private void HandleCamerasStateChanged(bool isOpen)
    {
        if (!isOpen)
        {
            StopAnim();
            SetOverlayActive(false);
            return;
        }

        Refresh();
    }

    private void HandleCameraChanged(int cameraIndex)
    {
        if (camerasController != null && camerasController.CurrentCameraIndex == cameraIndex)
            Refresh();
    }

    public void Refresh()
    {
        StopAnim();

        if (overlayImage == null || camerasController == null || cameraData == null)
        {
            SetOverlayActive(false);
            return;
        }

        if (!camerasController.IsCamerasOpen || camerasController.IsTransitioning)
        {
            SetOverlayActive(false);
            return;
        }

        int camIndex = camerasController.CurrentCameraIndex;
        if (camIndex < 0 || camIndex >= cameraData.cameras.Count)
        {
            SetOverlayActive(false);
            return;
        }

        List<AnimatronicId> currentOccupants = cameraData.cameras[camIndex].animatronics;
        if (currentOccupants == null || currentOccupants.Count == 0)
        {
            SetOverlayActive(false);
            return;
        }

        if (!TryFindVariant(camIndex, currentOccupants, out CameraOverlayVariant variant))
        {
            SetOverlayActive(false);
            return;
        }

        SetOverlayActive(true);

        if (variant.animFrames != null && variant.animFrames.Length > 0)
        {
            _animRoutine = StartCoroutine(PlayLoop(variant.animFrames));
        }
        else if (variant.staticSprite != null)
        {
            overlayImage.sprite = variant.staticSprite;
        }
        else
        {
            SetOverlayActive(false);
        }
    }

    private bool TryFindVariant(int camIndex, List<AnimatronicId> occupants, out CameraOverlayVariant variant)
    {
        variant = default;

        if (cameraConfigs == null || camIndex < 0 || camIndex >= cameraConfigs.Length)
            return false;

        CameraOverlayVariant[] variants = cameraConfigs[camIndex].variants;
        if (variants == null || variants.Length == 0)
            return false;

        for (int i = 0; i < variants.Length; i++)
        {
            if (MatchesExactSet(variants[i].occupants, occupants))
            {
                variant = variants[i];
                return true;
            }
        }

        return false;
    }

    private static bool MatchesExactSet(AnimatronicId[] expected, List<AnimatronicId> actual)
    {
        int expectedCount = expected != null ? expected.Length : 0;
        if (expectedCount != actual.Count)
            return false;

        for (int i = 0; i < actual.Count; i++)
        {
            bool found = false;
            for (int j = 0; j < expectedCount; j++)
            {
                if (expected[j] == actual[i])
                {
                    found = true;
                    break;
                }
            }

            if (!found)
                return false;
        }

        return true;
    }

    private IEnumerator PlayLoop(Sprite[] frames)
    {
        float delay = 1f / Mathf.Max(1f, frameRate);
        int index = 0;

        while (true)
        {
            if (overlayImage != null && frames[index] != null)
                overlayImage.sprite = frames[index];

            index = (index + 1) % frames.Length;
            yield return new WaitForSeconds(delay);
        }
    }

    private void StopAnim()
    {
        if (_animRoutine != null)
        {
            StopCoroutine(_animRoutine);
            _animRoutine = null;
        }
    }

    private void SetOverlayActive(bool active)
    {
        if (overlayImage != null && overlayImage.gameObject.activeSelf != active)
            overlayImage.gameObject.SetActive(active);
    }
}