using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class JumpscareController : MonoBehaviour
{
    public enum JumpscareType
    {
        OctopusDefault,
        OctopusVent,
        Ariki
    }

    [Header("UI")]
    [SerializeField] private Image targetImage;

    [Header("Кадры скримеров")]
    [SerializeField] private Sprite[] octopusDefaultFrames;
    [SerializeField] private Sprite[] octopusVentFrames;
    [SerializeField] private Sprite[] arikiFrames;

    [Header("Настройки")]
    [SerializeField, Min(1f)] private float fps = 24f;
    [SerializeField] private bool hideOnFinish;

    public bool IsPlaying { get; private set; }

    private Coroutine _routine;

    private void Awake()
    {
        SetImageVisible(false);
    }

    public void Play(JumpscareType type, Action onFinished = null)
    {
        if (_routine != null)
            StopCoroutine(_routine);

        Sprite[] frames = GetFrames(type);
        _routine = StartCoroutine(PlayRoutine(frames, onFinished));
    }

    public void Stop()
    {
        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }

        IsPlaying = false;
        SetImageVisible(false);
    }

    private Sprite[] GetFrames(JumpscareType type)
    {
        return type switch
        {
            JumpscareType.OctopusVent => octopusVentFrames,
            JumpscareType.Ariki => arikiFrames,
            _ => octopusDefaultFrames
        };
    }

    private IEnumerator PlayRoutine(Sprite[] frames, Action onFinished)
    {
        IsPlaying = true;
        SetImageVisible(true);

        if (targetImage != null && frames != null && frames.Length > 0)
        {
            var wait = new WaitForSecondsRealtime(1f / fps);
            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] != null)
                    targetImage.sprite = frames[i];

                yield return wait;
            }
        }

        IsPlaying = false;
        _routine = null;

        if (hideOnFinish)
            SetImageVisible(false);

        onFinished?.Invoke();
    }

    private void SetImageVisible(bool visible)
    {
        if (targetImage != null)
            targetImage.gameObject.SetActive(visible);
    }
}