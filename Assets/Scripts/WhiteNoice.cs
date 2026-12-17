
using UnityEngine;
using UnityEngine.UI;

public class WhiteNoice : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image glitchImage;

    [Header("Animation Frames")]
    [SerializeField] private Sprite[] glitchFrames;

    [Header("Animation Settings")]
    [SerializeField] private float frameDuration = 0.05f;

    private int currentFrame;
    private float timer;

    private void Awake()
    {
        if (glitchImage == null)
            glitchImage = GetComponent<Image>();

        if (glitchImage == null)
        {
            Debug.LogError("Glitch Image is not assigned!", this);
            enabled = false;
            return;
        }

        if (glitchFrames == null || glitchFrames.Length == 0)
        {
            Debug.LogError("Glitch frames are not assigned!", this);
            enabled = false;
            return;
        }

        if (frameDuration <= 0f)
        {
            Debug.LogError("Frame Duration must be greater than zero!", this);
            enabled = false;
            return;
        }

        glitchImage.raycastTarget = false;
        glitchImage.enabled = true;

        currentFrame = 0;
        timer = 0f;

        glitchImage.sprite = glitchFrames[currentFrame];
    }

    private void Update()
    {
        timer += Time.unscaledDeltaTime;

        if (timer >= frameDuration)
        {
            timer -= frameDuration;

            currentFrame++;

            // ѕосле последнего кадра возвращаемс€ к первому.
            if (currentFrame >= glitchFrames.Length)
            {
                currentFrame = 0;
            }

            glitchImage.sprite = glitchFrames[currentFrame];
        }
    }
}
