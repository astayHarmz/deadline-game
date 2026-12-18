using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SavvaMinigameController : MonoBehaviour
{
    private sealed class MathTask
    {
        public TMP_InputField Input;
        public int Answer;
        public bool Solved;
    }

    [Header("Связи")]
    [SerializeField] private SavvaController savvaController;
    [SerializeField] private ComputerController computerController;
    [SerializeField] private GameObject computerRoot;
    [SerializeField] private RectTransform messagesRoot;

    [Header("Мессенджер")]
    [SerializeField] private GameObject sauwuaMessagePrefab;
    [SerializeField] private GameObject playerMessagePrefab;
    [SerializeField] private GameObject buttonsPrefab;
    [SerializeField] private GameObject questionTextPrefab;

    [Header("Мини-игра")]
    [SerializeField] private GameObject minigameRoot;
    [SerializeField] private GameObject mathBlockPrefab;
    [SerializeField, Min(1)] private int taskCount = 4;
    [SerializeField, Min(0)] private int minNumber = 0;
    [SerializeField, Min(0)] private int maxNumber = 10;
    [SerializeField, Min(0.1f)] private float timerDuration = 25f;
    [SerializeField] private string acceptReply = "Да";
    [SerializeField] private string declineReply = "Нет";

    private readonly List<MathTask> _tasks = new List<MathTask>();
    private GameObject _minigameInstance;
    private GameObject _buttonsInstance;
    private RectTransform _mathRoot;
    private Button _submitButton;
    private Image _timeFill;
    private bool _permanentBsodTriggered;
    private bool _choiceMade;
    private bool _minigameOpen;
    private float _elapsed;

    private void Awake()
    {
        BindMinigameUi();

        if (minigameRoot != null)
            minigameRoot.SetActive(false);
    }

    private void BindMinigameUi()
    {
        if (minigameRoot == null)
            return;

        _mathRoot = FindNamed(minigameRoot.transform, "MathBlock") as RectTransform;
        _timeFill = FindImage(minigameRoot.transform, "TimeBarFilled");

        Transform submit = FindNamed(minigameRoot.transform, "SubmitButton");
        if (submit != null)
            _submitButton = submit.GetComponent<Button>();

        if (_submitButton != null)
        {
            _submitButton.onClick.RemoveListener(SubmitTasks);
            _submitButton.onClick.AddListener(SubmitTasks);
        }
    }

    private void OnEnable()
    {
        if (savvaController == null)
            return;

        savvaController.OnHackPromptRequested += ShowInvite;
        savvaController.OnMinigameRequested += OpenMinigame;
        savvaController.OnComputerDisabled += HandleComputerDisabled;
        savvaController.OnHackSucceeded += HandleHackSucceeded;
    }

    private void OnDisable()
    {
        if (savvaController != null)
        {
            savvaController.OnHackPromptRequested -= ShowInvite;
            savvaController.OnMinigameRequested -= OpenMinigame;
            savvaController.OnComputerDisabled -= HandleComputerDisabled;
            savvaController.OnHackSucceeded -= HandleHackSucceeded;
        }

        CloseMinigame();
    }

    private void Update()
    {
        if (!_minigameOpen || _timeFill == null)
            return;

        _elapsed += Time.deltaTime;
        _timeFill.fillAmount = 1f - Mathf.Clamp01(_elapsed / timerDuration);
    }

    private void ShowInvite()
    {
        _choiceMade = false;
        ClearButtons();

        string question = ReadQuestion();
        SpawnMessage(sauwuaMessagePrefab, messagesRoot, question);
        if (questionTextPrefab != null && messagesRoot != null)
            Instantiate(questionTextPrefab, messagesRoot);

        if (buttonsPrefab == null || messagesRoot == null)
            return;

        _buttonsInstance = Instantiate(buttonsPrefab, messagesRoot);
        Button accept = FindButton(_buttonsInstance.transform, "ButtonAccept");
        Button decline = FindButton(_buttonsInstance.transform, "ButtonDecline");

        if (accept != null)
            accept.onClick.AddListener(AcceptInvite);
        if (decline != null)
            decline.onClick.AddListener(DeclineInvite);
    }

    private void TriggerPermanentBsod()
    {
        if (_permanentBsodTriggered)
            return;

        _permanentBsodTriggered = true;
        CloseMinigame();

        if (computerController != null)
            computerController.TriggerPermanentBlueScreen();
    }

    private void AcceptInvite()
    {
        if (_choiceMade || savvaController == null || savvaController.State != SavvaController.HackState.PromptWaiting)
            return;

        _choiceMade = true;
        ClearButtons();
        SpawnPlayerReply(acceptReply);
        savvaController.AcceptHackInvite();
    }

    private void DeclineInvite()
    {
        if (_choiceMade || savvaController == null || savvaController.State != SavvaController.HackState.PromptWaiting)
            return;

        _choiceMade = true;
        ClearButtons();
        SpawnPlayerReply(declineReply);
        savvaController.DeclineHackInvite();
        TriggerPermanentBsod();
    }

    private void OpenMinigame()
    {
        if (minigameRoot == null)
            return;

        if (_mathRoot == null || _timeFill == null || _submitButton == null)
            BindMinigameUi();

        if (computerRoot != null && !computerRoot.activeSelf)
            computerRoot.SetActive(true);

        _elapsed = 0f;
        if (_timeFill != null)
            _timeFill.fillAmount = 1f;

        BuildTasks();
        minigameRoot.transform.SetAsLastSibling();
        minigameRoot.SetActive(true);
        _minigameOpen = true;

        if (computerController != null)
            computerController.SetCloseLocked(true);
    }

    private void CloseMinigame()
    {
        _minigameOpen = false;
        ClearTasks();

        if (minigameRoot != null)
            minigameRoot.SetActive(false);

        if (computerController != null)
            computerController.SetCloseLocked(false);
    }

    private void SubmitTasks()
    {
        if (!_minigameOpen || savvaController == null)
            return;

        for (int i = 0; i < _tasks.Count; i++)
        {
            MathTask task = _tasks[i];
            if (task.Solved)
                continue;

            if (task.Input == null || !int.TryParse(task.Input.text, out int value) || value != task.Answer)
            {
                savvaController.CompleteMinigame(false);
                TriggerPermanentBsod();
                return;
            }

            task.Solved = true;
            task.Input.interactable = false;
        }

        if (_tasks.Count > 0)
            savvaController.CompleteMinigame(true);
    }

    private void HandleHackSucceeded()
    {
        CloseMinigame();
    }

    private void HandleComputerDisabled()
    {
        _choiceMade = true;
        ClearButtons();
        TriggerPermanentBsod();
    }

    private void BuildTasks()
    {
        ClearTasks();
        if (_mathRoot == null || mathBlockPrefab == null)
            return;

        for (int i = 0; i < taskCount; i++)
        {
            int left = UnityEngine.Random.Range(minNumber, maxNumber + 1);
            int right = UnityEngine.Random.Range(minNumber, maxNumber + 1);
            int operation = UnityEngine.Random.Range(0, 3);

            int answer;
            string symbol;
            switch (operation)
            {
                case 0:
                    answer = left + right;
                    symbol = "+";
                    break;
                case 1:
                    answer = left - right;
                    symbol = "-";
                    break;
                default:
                    answer = left * right;
                    symbol = "*";
                    break;
            }

            GameObject block = Instantiate(mathBlockPrefab, _mathRoot);
            TMP_InputField input = block.GetComponentInChildren<TMP_InputField>(true);
            if (input != null)
            {
                input.contentType = TMP_InputField.ContentType.IntegerNumber;
                input.text = string.Empty;
            }

            SetExpression(block.transform, input, left + " " + symbol + " " + right + " =");
            _tasks.Add(new MathTask { Input = input, Answer = answer });
        }
    }

    private void ClearTasks()
    {
        _tasks.Clear();
        if (_mathRoot == null)
            return;

        for (int i = _mathRoot.childCount - 1; i >= 0; i--)
        {
            Transform child = _mathRoot.GetChild(i);
            child.SetParent(null);
            Destroy(child.gameObject);
        }
    }

    private void SpawnPlayerReply(string text)
    {
        if (playerMessagePrefab == null || messagesRoot == null)
            return;

        GameObject instance = Instantiate(playerMessagePrefab);
        Transform bubble = FindYouMessage(instance);
        if (bubble == null)
        {
            Destroy(instance);
            return;
        }

        bubble.SetParent(messagesRoot, false);
        SetMessageBody(bubble, text);

        if (bubble.gameObject != instance)
            Destroy(instance);
    }

    private GameObject SpawnMessage(GameObject prefab, Transform parent, string text)
    {
        if (prefab == null || parent == null)
            return null;

        GameObject message = Instantiate(prefab, parent);
        SetMessageBody(message.transform, text);
        return message;
    }

    private string ReadQuestion()
    {
        if (questionTextPrefab != null)
        {
            TMP_Text label = questionTextPrefab.GetComponent<TMP_Text>();
            if (label != null && !string.IsNullOrWhiteSpace(label.text))
                return label.text;
        }

        return "Хотите поиграть с SaUwUa в его игру?";
    }

    private void ClearButtons()
    {
        if (_buttonsInstance == null)
            return;

        Destroy(_buttonsInstance);
        _buttonsInstance = null;
    }

    private static void SetMessageBody(Transform root, string text)
    {
        string time = DateTime.Now.ToString("HH:mm");
        foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (label.gameObject.name == "Message_Text")
                label.text = text;
            else if (label.gameObject.name == "Message_Time")
                label.text = time;
        }
    }

    private static void SetExpression(Transform root, TMP_InputField input, string expression)
    {
        foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (input != null && label.transform.IsChildOf(input.transform))
                continue;

            label.text = expression;
            return;
        }
    }

    private static Transform FindYouMessage(GameObject instance)
    {
        foreach (TMP_Text label in instance.GetComponentsInChildren<TMP_Text>(true))
        {
            if (label.gameObject.name != "Message_Username" || label.text.IndexOf("Вы", StringComparison.Ordinal) < 0)
                continue;

            Transform current = label.transform;
            while (current.parent != null && current.parent.name != "Messages_Container2")
                current = current.parent;

            return current;
        }

        return null;
    }

    private static Transform FindNamed(Transform root, string objectName)
    {
        if (root.name == objectName)
            return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindNamed(root.GetChild(i), objectName);
            if (found != null)
                return found;
        }

        return null;
    }

    private static Image FindImage(Transform root, string objectName)
    {
        Transform named = FindNamed(root, objectName);
        return named != null ? named.GetComponent<Image>() : null;
    }

    private static Button FindButton(Transform root, string objectName)
    {
        Transform named = FindNamed(root, objectName);
        return named != null ? named.GetComponent<Button>() : null;
    }
}
