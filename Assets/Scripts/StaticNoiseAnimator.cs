using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(100)] // После перемещений Ariki в LateUpdate.
public sealed class StaticNoiseAnimator : MonoBehaviour
{
    [Header("Цель")]
    [SerializeField] private Image uiImage;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Кадры и скорость")]
    [SerializeField] private Sprite[] frames;
    [SerializeField, Min(1f)] private float frameRate = 24f;
    [SerializeField] private bool playOnEnable = true;

    [Header("Планшет")]
    [SerializeField] private CamerasController camerasController;
    [SerializeField] private CameraData cameraData;
    [SerializeField] private TabletBatteryController batteryController;

    [Header("Прозрачность помех")]
    [SerializeField, Range(0f, 1f)] private float idleNoiseAlpha = 0.05f;
    [SerializeField, Range(0f, 1f)] private float drainedNoiseAlpha = 0.9f;
    [SerializeField, Range(0f, 1f)] private float burstAlpha = 1f;
    [SerializeField, Min(0f)] private float burstDuration = 0.2f;

    private Coroutine _animRoutine;
    private int _lastCamera = -1;
    private int _lastOccupants;
    private float _burstRemaining;

    private void OnEnable()
    {
        _lastCamera = -1;
        _burstRemaining = 0f;
        SetAlpha(idleNoiseAlpha);
        if (playOnEnable)
            Play();
    }

    private void OnDisable()
    {
        Stop();
    }

    public void Play()
    {
        if (frames == null || frames.Length == 0)
            return;

        Stop();
        _animRoutine = StartCoroutine(AnimateRoutine());
    }

    public void Stop()
    {
        if (_animRoutine == null)
            return;

        StopCoroutine(_animRoutine);
        _animRoutine = null;
    }

    private void LateUpdate()
    {
        bool drained = batteryController != null && batteryController.IsDrained;
        if (drained || camerasController == null || !camerasController.IsCamerasOpen ||
            camerasController.IsTransitioning)
        {
            _lastCamera = -1;
            _burstRemaining = 0f;
            SetAlpha(drained ? drainedNoiseAlpha : idleNoiseAlpha);
            return;
        }

        int cameraIndex = camerasController.CurrentCameraIndex;
        int occupants = GetOccupantMask(cameraIndex);
        if (_lastCamera >= 0 && (_lastCamera != cameraIndex || _lastOccupants != occupants))
            _burstRemaining = burstDuration;

        _lastCamera = cameraIndex;
        _lastOccupants = occupants;

        // Первая половина вспышки перекрывает смену рендера, затем шум затухает.
        float strength = burstDuration > 0f ? Mathf.Clamp01(2f * _burstRemaining / burstDuration) : 0f;
        SetAlpha(Mathf.Lerp(idleNoiseAlpha, burstAlpha, strength));
        _burstRemaining = Mathf.Max(0f, _burstRemaining - Time.deltaTime);
    }

    private int GetOccupantMask(int index)
    {
        if (cameraData == null || index < 0 || index >= cameraData.cameras.Count)
            return 0;

        // Каждому состоянию соответствует отдельный бит, порядок персонажей не важен.
        int mask = 0;
        foreach (AnimatronicId id in cameraData.cameras[index].animatronics)
            mask |= 1 << (int)id;

        return mask;
    }

    private void SetAlpha(float value)
    {
        float alpha = Mathf.Clamp01(value);

        if (uiImage != null)
        {
            Color c = uiImage.color;
            c.a = alpha;
            uiImage.color = c;
        }

        if (spriteRenderer != null)
        {
            Color c = spriteRenderer.color;
            c.a = alpha;
            spriteRenderer.color = c;
        }
    }

    private IEnumerator AnimateRoutine()
    {
        float delay = 1f / Mathf.Max(1f, frameRate);
        int index = 0;

        while (true)
        {
            Sprite frame = frames[index];
            if (frame != null)
            {
                if (uiImage != null)
                    uiImage.sprite = frame;

                if (spriteRenderer != null)
                    spriteRenderer.sprite = frame;
            }

            index = (index + 1) % frames.Length;
            yield return new WaitForSeconds(delay);
        }
    }
}
