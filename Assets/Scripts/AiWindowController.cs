using System.Collections.Generic;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

using Random = UnityEngine.Random;

public sealed class AiWindowController : MonoBehaviour
{
    private enum ChoiceEffect
    {
        Slow,
        Fast,
        None
    }

    [Header("Связи")]
    [SerializeField] private ComputerController computerController;
    [SerializeField] private RectTransform textRoot;
    [SerializeField] private RectTransform choicesRoot;
    [SerializeField] private Image progressFill;
    [SerializeField] private GameObject agentTextPrefab;
    [SerializeField] private GameObject playerTextPrefab;
    [SerializeField] private GameObject choiceButtonPrefab;

    [Header("Текст и паузы")]
    [SerializeField, Min(1f)] private float charactersPerSecond = 32f;
    [SerializeField, Min(1f)] private float choiceInterval = 10f;
    [SerializeField] private string[] lines =
    {
        "Смотрю структуру репозитория. Основные модули на месте, но в корне нет описания, как это запускать.",
        "Дальше разберу конфиги. Часть параметров захардкожена, их лучше вынести, иначе на другой машине проект не встанет.",
        "Проверяю зависимости. Несколько пакетов тянут старые версии, из-за этого сборка может разъехаться.",
        "Нашёл место, где данные читаются без проверки. Если файл пустой, программа упадёт ещё до основного цикла.",
        "Собираю черновик Dockerfile. Базовый образ можно взять легче, тогда контейнер будет подниматься быстрее.",
        "Пишу короткий сценарий запуска: зависимости, сборка, потом проверка, что сервис отвечает.",
        "Ещё раз прохожусь по именам. Сейчас часть функций называется так, что по ним не понять, что они возвращают.",
        "Сверяю, что интерфейс и логика не разъехались. Кнопки на месте, а вот состояния между ними не связаны."
    };
    [SerializeField] private string[] choices =
    {
        "Продолжи писать DockerFile, а потом приступи к зависимостям в проекте.",
        "Сначала почини запуск, документацию оставь на потом.",
        "Вынеси настройки в отдельный файл и не трогай интерфейс.",
        "Проверь, что будет, если входные данные пустые.",
        "Ускорь сборку: убери лишние пакеты и оставь только нужные.",
        "Оставь структуру как есть и допиши комментарии к модулям.",
        "Сначала свяжи состояния кнопок, потом возвращайся к тексту.",
        "Переименуй функции так, чтобы по имени было ясно, что они делают."
    };

    [Header("Прогресс")]
    [SerializeField, Min(0.01f)] private float percentPerSecond = 0.5f;
    [SerializeField, Min(0.01f)] private float speedStep = 0.5f;
    [SerializeField, Min(0.01f)] private float minSpeed = 0.25f;

    public float Progress { get; private set; }
    public float Speed { get; private set; } = 1f;
    public bool IsWaitingForChoice { get; private set; }
    public event Action OnProgressCompleted;

    private readonly List<GameObject> _choiceButtons = new List<GameObject>();
    private TMP_Text _currentLine;
    private int _lineIndex;
    private int _charIndex;
    private float _choiceTimer;
    private float _typeCursor;
    private bool _finished;

    private void Update()
    {
        if (_finished || IsWaitingForChoice)
            return;

        float delta = Time.deltaTime;
        Progress = Mathf.Min(1f, Progress + (percentPerSecond / 100f) * Speed * delta);
        if (progressFill != null)
            progressFill.fillAmount = Progress;

        if (Progress >= 1f)
        {
            _finished = true;
            FinishCurrentLine();
            OnProgressCompleted?.Invoke();
            return;
        }

        Type(delta);

        _choiceTimer += delta;
        if (_choiceTimer >= choiceInterval)
        {
            _choiceTimer = 0f;
            ShowChoices();
        }
    }

    private void Type(float delta)
    {
        if (lines == null || lines.Length == 0 || textRoot == null || agentTextPrefab == null)
            return;

        _typeCursor += delta * charactersPerSecond;
        int count = Mathf.FloorToInt(_typeCursor);
        if (count <= 0)
            return;

        _typeCursor -= count;
        for (int i = 0; i < count; i++)
        {
            if (_currentLine == null || _charIndex >= lines[_lineIndex].Length)
                StartNextLine();

            if (_currentLine == null)
                return;

            _charIndex++;
            _currentLine.text = lines[_lineIndex].Substring(0, _charIndex);
        }
    }

    private void StartNextLine()
    {
        if (_charIndex > 0 && _currentLine != null)
            _lineIndex = (_lineIndex + 1) % lines.Length;

        _charIndex = 0;
        _currentLine = SpawnText(agentTextPrefab);
    }

    private void FinishCurrentLine()
    {
        if (_currentLine == null || lines == null || lines.Length == 0)
            return;

        _currentLine.text = lines[_lineIndex];
        _charIndex = lines[_lineIndex].Length;
    }

    private void ShowChoices()
    {
        if (choicesRoot == null || choiceButtonPrefab == null || choices == null || choices.Length == 0)
            return;

        IsWaitingForChoice = true;
        ClearChoices();

        int count = Mathf.Min(3, choices.Length);
        int[] picked = PickDistinct(choices.Length, count);
        ChoiceEffect[] effects = { ChoiceEffect.Slow, ChoiceEffect.Fast, ChoiceEffect.None };
        Shuffle(effects);

        for (int i = 0; i < count; i++)
        {
            string caption = choices[picked[i]];
            ChoiceEffect effect = effects[i];
            GameObject buttonObject = Instantiate(choiceButtonPrefab, choicesRoot);
            TMP_Text label = buttonObject.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.text = caption;

            Button button = buttonObject.GetComponent<Button>();
            if (button != null)
                button.onClick.AddListener(() => Choose(effect, caption));

            _choiceButtons.Add(buttonObject);
        }
    }

    private void Choose(ChoiceEffect effect, string caption)
    {
        if (!IsWaitingForChoice)
            return;

        switch (effect)
        {
            case ChoiceEffect.Slow:
                Speed = Mathf.Max(minSpeed, Speed - speedStep);
                break;
            case ChoiceEffect.Fast:
                Speed += speedStep;
                break;
        }

        ClearChoices();
        if (playerTextPrefab != null && textRoot != null)
        {
            TMP_Text reply = SpawnText(playerTextPrefab);
            if (reply != null)
                reply.text = caption;
        }

        IsWaitingForChoice = false;
    }

    private TMP_Text SpawnText(GameObject prefab)
    {
        GameObject box = Instantiate(prefab, textRoot);
        TMP_Text label = box.GetComponent<TMP_Text>();
        if (label == null)
            label = box.GetComponentInChildren<TMP_Text>(true);

        if (label != null)
        {
            label.text = string.Empty;
            label.raycastTarget = false;
        }

        return label;
    }

    private void ClearChoices()
    {
        for (int i = 0; i < _choiceButtons.Count; i++)
        {
            if (_choiceButtons[i] != null)
                Destroy(_choiceButtons[i]);
        }

        _choiceButtons.Clear();
    }

    private static int[] PickDistinct(int length, int count)
    {
        var pool = new List<int>(length);
        for (int i = 0; i < length; i++)
            pool.Add(i);

        var result = new int[count];
        for (int i = 0; i < count; i++)
        {
            int index = Random.Range(0, pool.Count);
            result[i] = pool[index];
            pool.RemoveAt(index);
        }

        return result;
    }

    private static void Shuffle(ChoiceEffect[] values)
    {
        for (int i = values.Length - 1; i > 0; i--)
        {
            int swap = Random.Range(0, i + 1);
            ChoiceEffect temp = values[i];
            values[i] = values[swap];
            values[swap] = temp;
        }
    }
}
