
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Main Screen")]
    [SerializeField] private Image mainScreenImage;

    [Header("Character 1")]
    [SerializeField] private Sprite character1Normal;
    [SerializeField] private Sprite character1Blink;

    [Header("Character 2")]
    [SerializeField] private Sprite character2Normal;
    [SerializeField] private Sprite character2Blink;

    [Header("Blink Settings")]
    [SerializeField] private float cycleDuration = 6f;
    [SerializeField] private int blinksPerCycle = 5;

    [SerializeField] private int blinkFrameCount = 5;

    private Sprite selectedNormalSprite;
    private Sprite selectedBlinkSprite;

    private Coroutine blinkCoroutine;

    private void Start()
    {
        if (mainScreenImage == null)
        {
            Debug.LogError("MainScreen Image is not assigned!");
            return;
        }

        if (blinksPerCycle <= 0 || cycleDuration <= 0f)
        {
            Debug.LogError("Blink settings must be greater than zero!");
            return;
        }

        SelectRandomCharacter();

        blinkCoroutine = StartCoroutine(BlinkRoutine());
    }

    private void SelectRandomCharacter()
    {
        int characterIndex = Random.Range(0, 2);

        if (characterIndex == 0)
        {
            selectedNormalSprite = character1Normal;
            selectedBlinkSprite = character1Blink;
        }
        else
        {
            selectedNormalSprite = character2Normal;
            selectedBlinkSprite = character2Blink;
        }

        mainScreenImage.sprite = selectedNormalSprite;

        Debug.Log("Selected character: " + (characterIndex + 1));
    }

    private IEnumerator BlinkRoutine()
    {
        float blinkInterval = cycleDuration / blinksPerCycle;

        // Примерное время одного кадра.
        float frameDuration = Time.unscaledDeltaTime;

        while (true)
        {
            for (int i = 0; i < blinksPerCycle; i++)
            {
                yield return new WaitForSecondsRealtime(blinkInterval);

                // Показываем альтернативное изображение.
                mainScreenImage.sprite = selectedBlinkSprite;

                // Удерживаем его заданное количество кадров.
                for (int frame = 0; frame < blinkFrameCount; frame++)
                {
                    yield return null;
                }

                // Возвращаем обычное изображение.
                mainScreenImage.sprite = selectedNormalSprite;
            }
        }
    }

    private void OnDisable()
    {
        if (blinkCoroutine != null)
            StopCoroutine(blinkCoroutine);
    }
}
