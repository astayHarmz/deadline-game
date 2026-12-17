
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

[RequireComponent(typeof(Button))]
[RequireComponent(typeof(Image))]
public class ButtonOctopusStateAnimator : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [Header("Sprites")]
    [SerializeField] private Sprite defaultSprite;
    [SerializeField] private Sprite hoverSprite;
    [SerializeField] private Sprite pressedSprite;

    [Header("Text")]
    [SerializeField] private TMP_Text buttonText;

    [SerializeField] private Color defaultTextColor = Color.white;
    [SerializeField] private Color hoverTextColor = Color.white;
    [SerializeField] private Color pressedTextColor = Color.white;

    [Header("Animation Settings")]
    [SerializeField] private float hoverDuration = 0.4f;
    [SerializeField] private float pressedHoldDuration = 0.15f;
    [SerializeField] private float pressedTransitionDuration = 0.05f;

    private Image baseImage;
    private Image overlayImage;

    private bool isPointerInside;
    private bool isPressed;
    private bool isWaitingForRelease;

    private Coroutine animationCoroutine;
    private Coroutine releaseCoroutine;

    private void Awake()
    {
        baseImage = GetComponent<Image>();

        if (buttonText == null)
            buttonText = GetComponentInChildren<TMP_Text>(true);

        if (buttonText == null)
        {
            Debug.LogError("ButtonStateAnimator: TMP Text not found!", this);
            enabled = false;
            return;
        }

        GameObject overlayObject = new GameObject(
            "ButtonStateOverlay",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        overlayObject.transform.SetParent(transform, false);

        RectTransform overlayRect =
            overlayObject.GetComponent<RectTransform>();

        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        overlayRect.localScale = Vector3.one;

        overlayImage = overlayObject.GetComponent<Image>();

        overlayImage.raycastTarget = false;
        overlayImage.preserveAspect = baseImage.preserveAspect;
        overlayImage.type = baseImage.type;

        // –асполагаем изображение под текстом.
        overlayObject.transform.SetAsFirstSibling();
        buttonText.transform.SetAsLastSibling();

        baseImage.sprite = defaultSprite;

        overlayImage.sprite = hoverSprite;
        SetOverlayAlpha(0f);

        buttonText.color = defaultTextColor;

        GetComponent<Button>().transition =
            Selectable.Transition.None;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isPointerInside = true;

        if (!isPressed && !isWaitingForRelease)
            ShowState(hoverSprite, hoverTextColor, hoverDuration);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isPointerInside = false;

        if (!isPressed && !isWaitingForRelease)
            ShowState(null, defaultTextColor, hoverDuration);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (releaseCoroutine != null)
        {
            StopCoroutine(releaseCoroutine);
            releaseCoroutine = null;
        }

        isPressed = true;
        isWaitingForRelease = false;

        ShowState(
            pressedSprite,
            pressedTextColor,
            pressedTransitionDuration
        );
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        isWaitingForRelease = true;

        releaseCoroutine = StartCoroutine(ReleaseAfterDelay());
    }

    private IEnumerator ReleaseAfterDelay()
    {
        yield return new WaitForSecondsRealtime(pressedHoldDuration);

        isWaitingForRelease = false;

        if (isPointerInside)
        {
            ShowState(hoverSprite, hoverTextColor, hoverDuration);
        }
        else
        {
            ShowState(null, defaultTextColor, hoverDuration);
        }

        releaseCoroutine = null;
    }

    private void ShowState(
        Sprite sprite,
        Color textColor,
        float duration)
    {
        if (animationCoroutine != null)
            StopCoroutine(animationCoroutine);

        animationCoroutine = StartCoroutine(
            AnimateState(sprite, textColor, duration)
        );
    }

    private IEnumerator AnimateState(
        Sprite sprite,
        Color targetTextColor,
        float duration)
    {
        float startAlpha = overlayImage.color.a;
        float targetAlpha = sprite == null ? 0f : 1f;

        Color startTextColor = buttonText.color;

        overlayImage.sprite = sprite != null ? sprite : hoverSprite;

        if (duration <= 0f)
        {
            SetOverlayAlpha(targetAlpha);
            buttonText.color = targetTextColor;
            animationCoroutine = null;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            SetOverlayAlpha(
                Mathf.Lerp(startAlpha, targetAlpha, t)
            );

            buttonText.color = Color.Lerp(
                startTextColor,
                targetTextColor,
                t
            );

            yield return null;
        }

        SetOverlayAlpha(targetAlpha);
        buttonText.color = targetTextColor;

        animationCoroutine = null;
    }

    private void SetOverlayAlpha(float alpha)
    {
        Color color = overlayImage.color;
        color.a = alpha;
        overlayImage.color = color;
    }

    private void OnDisable()
    {
        if (animationCoroutine != null)
            StopCoroutine(animationCoroutine);

        if (releaseCoroutine != null)
            StopCoroutine(releaseCoroutine);

        animationCoroutine = null;
        releaseCoroutine = null;

        isPointerInside = false;
        isPressed = false;
        isWaitingForRelease = false;

        if (overlayImage != null)
            SetOverlayAlpha(0f);

        if (buttonText != null)
            buttonText.color = defaultTextColor;
    }
}
