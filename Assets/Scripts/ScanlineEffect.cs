
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ScanlineEffect : MonoBehaviour
{
    [Header("Appearance")]
    [SerializeField]
    private Color lineColor =
        new Color(0.15f, 0.55f, 1f, 0.18f);

    [SerializeField] private int lineCount = 14;

    [Header("Line Size")]
    [SerializeField] private float minHeight = 2f;
    [SerializeField] private float maxHeight = 7f;

    [Header("Vertical Movement")]
    [SerializeField] private float minSpeed = 15f;
    [SerializeField] private float maxSpeed = 65f;

    [Header("Teleport")]
    [SerializeField] private float minTeleportDelay = 1f;
    [SerializeField] private float maxTeleportDelay = 4f;
    [SerializeField] private float teleportChance = 0.35f;

    private class Scanline
    {
        public RectTransform rect;
        public float speed;
        public float height;
    }

    private readonly List<Scanline> lines = new();

    private RectTransform container;

    private void Start()
    {
        container = GetComponent<RectTransform>();

        CreateLines();
        StartCoroutine(TeleportRoutine());
    }

    private void CreateLines()
    {
        for (int i = 0; i < lineCount; i++)
        {
            GameObject lineObject = new GameObject(
                "BlueScanline_" + i,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image)
            );

            lineObject.transform.SetParent(transform, false);

            RectTransform rect =
                lineObject.GetComponent<RectTransform>();

            Image image = lineObject.GetComponent<Image>();

            image.color = lineColor;
            image.raycastTarget = false;

            // Центрируем полосу относительно экрана.
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);

            float height = Random.Range(minHeight, maxHeight);

            // Ширина полосы равна ширине всего экрана.
            rect.sizeDelta = new Vector2(
                container.rect.width,
                height
            );

            rect.anchoredPosition = GetRandomPosition();

            lines.Add(new Scanline
            {
                rect = rect,
                height = height,
                speed = Random.Range(minSpeed, maxSpeed)
            });
        }
    }

    private Vector2 GetRandomPosition()
    {
        return new Vector2(
            0f,
            Random.Range(
                -container.rect.height * 0.5f,
                container.rect.height * 0.5f
            )
        );
    }

    private void Update()
    {
        foreach (Scanline line in lines)
        {
            Vector2 position = line.rect.anchoredPosition;

            // Перемещение по вертикали.
            position.y -= line.speed * Time.unscaledDeltaTime;

            // Если полоса вышла за нижнюю границу,
            // возвращаем её наверх.
            if (position.y <
                -container.rect.height * 0.5f - line.height)
            {
                position.y =
                    container.rect.height * 0.5f + line.height;
            }

            line.rect.anchoredPosition = position;
        }
    }

    private IEnumerator TeleportRoutine()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(
                Random.Range(minTeleportDelay, maxTeleportDelay)
            );

            if (lines.Count == 0 || Random.value > teleportChance)
                continue;

            int index = Random.Range(0, lines.Count);

            Scanline line = lines[index];

            // Мгновенное перемещение на случайную высоту.
            line.rect.anchoredPosition = GetRandomPosition();

            line.speed = Random.Range(minSpeed, maxSpeed);
        }
    }
}
