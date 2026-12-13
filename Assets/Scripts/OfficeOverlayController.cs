using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class OfficeOverlayController : MonoBehaviour
{
    [Serializable]
    public struct OfficeOverlayVariant
    {
        public string label;
        public AnimatronicId[] occupants;
        public Sprite staticSprite;
        public Sprite[] animFrames;
    }

    [Serializable]
    public struct OfficeDirectionConfig
    {
        public OfficeController.Direction direction;
        [Tooltip("Индекс записи в CameraData для этой стороны (-1, если не используется)")]
        public int cameraDataIndex;
        public OfficeOverlayVariant[] variants;
    }

    [Header("Связи")]
    [SerializeField] private OfficeController officeController;
    [SerializeField] private CameraOccupantsService occupantsService;
    [SerializeField] private CameraData cameraData;
    [SerializeField] private Image overlayImage;

    [Header("Анимация")]
    [SerializeField] private float frameRate = 12f;

    [Header("Варианты поверх сторон офиса")]
    [SerializeField] private OfficeDirectionConfig[] directionConfigs = new OfficeDirectionConfig[4];

    private Coroutine _animRoutine;

    private void Awake()
    {
        if (overlayImage != null)
            overlayImage.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (officeController != null)
            officeController.OnDirectionChanged += HandleDirectionChanged;

        if (occupantsService != null)
            occupantsService.OnCameraChanged += HandleCameraChanged;

        Refresh();
    }

    private void OnDisable()
    {
        if (officeController != null)
            officeController.OnDirectionChanged -= HandleDirectionChanged;

        if (occupantsService != null)
            occupantsService.OnCameraChanged -= HandleCameraChanged;

        StopAnim();
    }

    private void Update()
    {
        if (officeController != null && officeController.IsTurning && overlayImage != null && overlayImage.gameObject.activeSelf)
        {
            StopAnim();
            SetOverlayActive(false);
        }
    }

    private void HandleDirectionChanged(OfficeController.Direction _)
    {
        Refresh();
    }

    private void HandleCameraChanged(int changedIndex)
    {
        if (officeController == null || officeController.IsTurning)
            return;

        if (TryGetDirectionConfig(officeController.CurrentDirection, out OfficeDirectionConfig config)
            && config.cameraDataIndex == changedIndex)
        {
            Refresh();
        }
    }

    public void Refresh()
    {
        StopAnim();

        if (overlayImage == null || officeController == null || cameraData == null)
        {
            SetOverlayActive(false);
            return;
        }

        if (officeController.IsTurning)
        {
            SetOverlayActive(false);
            return;
        }

        if (!TryGetDirectionConfig(officeController.CurrentDirection, out OfficeDirectionConfig config))
        {
            SetOverlayActive(false);
            return;
        }

        int dataIndex = config.cameraDataIndex;
        if (dataIndex < 0 || dataIndex >= cameraData.cameras.Count)
        {
            SetOverlayActive(false);
            return;
        }

        List<AnimatronicId> currentOccupants = cameraData.cameras[dataIndex].animatronics;
        if (currentOccupants == null || currentOccupants.Count == 0)
        {
            SetOverlayActive(false);
            return;
        }

        if (!TryFindVariant(config.variants, currentOccupants, out OfficeOverlayVariant variant))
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

    private bool TryGetDirectionConfig(OfficeController.Direction dir, out OfficeDirectionConfig config)
    {
        config = default;
        if (directionConfigs == null)
            return false;

        for (int i = 0; i < directionConfigs.Length; i++)
        {
            if (directionConfigs[i].direction == dir)
            {
                config = directionConfigs[i];
                return true;
            }
        }

        return false;
    }

    private static bool TryFindVariant(
        OfficeOverlayVariant[] variants,
        List<AnimatronicId> occupants,
        out OfficeOverlayVariant result)
    {
        result = default;
        if (variants == null || variants.Length == 0)
            return false;

        for (int i = 0; i < variants.Length; i++)
        {
            if (MatchesExactSet(variants[i].occupants, occupants))
            {
                result = variants[i];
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