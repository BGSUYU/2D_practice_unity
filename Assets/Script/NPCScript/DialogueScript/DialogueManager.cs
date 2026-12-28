using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 对话文本管理器（DialogueManager）：
///   1. 启动时自动隐藏 DialogueCanvas；仅当玩家处于 NPC 交互范围（NPC 进入 Talk 停止状态）时，按下 Interact（E）才弹出对话框
///   2. 对话开启后，按下 Interact（E）逐句跳转至下一段话，支持可选打字机逐字显示效果，并依据每句 DialogueLine.speaker 更新头像与说话者姓名
///   3. 当节点配置了 DialogueSOs.options 时，在 Choice 面板中动态生成选项按钮并支持分支跳转
/// </summary>
public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("对话 UI 引用")]
    public CanvasGroup canvasGroup;
    public Image portrait;
    public TMP_Text actorName;
    public TMP_Text dialogueText;

    [Header("当前对话数据")]
    public DialogueSOs currentDialogue;

    [Header("分支选项 UI")]
    public CanvasGroup choiceCanvasGroup;
    public Transform choiceContainer;
    public Button choiceButtonTemplate;

    [Header("文本显示设置")]
    public bool useTypewriter = false;
    [Min(0.005f)] public float typingSpeed = 0.03f;

    [Header("交互控制")]
    [Tooltip("Input Manager 中的交互按键名称（与 ShopKeeper 一致，默认为 Interact / E）")]
    public string interactButtonName = "Interact";
    public bool pauseGameDuringDialogue = false;
    public bool closeOnEscape = true;

    public event Action<DialogueSOs> OnDialogueStarted;
    public event Action<DialogueSOs> OnDialogueEnded;

    private DialogueSOs defaultDialogue;
    private int dialogueIndex;
    private bool isDialogueActive;
    private bool isTyping;
    private bool choicesVisible;
    private string currentFullLine = string.Empty;
    private Coroutine typingRoutine;
    private bool acquiredMenuLock;
    private int lastInteractFrame = -1;
    private bool hasRecordedCurrentNodeCompletion;

    private readonly List<NPC_Talk> talkTargetsInRange = new List<NPC_Talk>();
    private NPC_Talk activeTalkTarget;
    private readonly List<Button> spawnedChoiceButtons = new List<Button>();
    private GraphicRaycaster rootRaycaster;
    private Vector2 defaultPortraitSize;
    private Vector2 defaultPortraitPosition;
    private bool hasCachedPortraitTransform;

    public bool IsDialogueActive => isDialogueActive;
    public bool IsTyping => isTyping;
    public bool AreChoicesVisible => choicesVisible;
    public bool IsPlayerInTalkRange => GetActiveTalkTarget() != null;
    public DialogueSOs CurrentDialogue => currentDialogue;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            return;
        }

        Instance = this;
        defaultDialogue = currentDialogue;
        if (GetComponent<DialogueHistoryTracker>() == null && DialogueHistoryTracker.Instance == null)
        {
            gameObject.AddComponent<DialogueHistoryTracker>();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RefreshCoreServices();
            }
        }
        AutoResolveReferences();
        CacheDefaultPortraitTransform();
        rootRaycaster = GetComponent<GraphicRaycaster>();

        // 一开始即隐藏 DialogueCanvas，确保未触发交互时界面不可见
        SetChoicesVisible(false);
        SetDialogueUIVisible(false);
    }

    private void Start()
    {
        if (choiceButtonTemplate != null && choiceButtonTemplate.gameObject.scene.IsValid())
        {
            choiceButtonTemplate.gameObject.SetActive(false);
        }

        ClearSpawnedChoices();
        SetChoicesVisible(false);
        SetDialogueUIVisible(false);
    }

    private void Update()
    {
        if (isDialogueActive && closeOnEscape && Input.GetKeyDown(KeyCode.Escape))
        {
            EndDialogue();
            return;
        }

        if (!string.IsNullOrEmpty(interactButtonName) && Input.GetButtonDown(interactButtonName))
        {
            HandleInteractInput();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        ReleasePauseIfNeeded();
    }

    private void AutoResolveReferences()
    {
        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
        }

        if (portrait == null)
        {
            Transform t = transform.Find("PortraitBox/Mask/Portrait") ?? transform.Find("PortraitBox/Portrait");
            if (t != null) portrait = t.GetComponent<Image>();
        }

        if (actorName == null)
        {
            Transform t = transform.Find("ActorName/ActorNameText");
            if (t != null) actorName = t.GetComponent<TMP_Text>();
        }

        if (dialogueText == null)
        {
            Transform t = transform.Find("DialogueBox/DialogueText");
            if (t != null) dialogueText = t.GetComponent<TMP_Text>();
        }

        if (choiceContainer == null)
        {
            choiceContainer = transform.Find("Choice");
        }

        if (choiceCanvasGroup == null && choiceContainer != null)
        {
            choiceCanvasGroup = choiceContainer.GetComponent<CanvasGroup>();
        }

        if (choiceButtonTemplate == null && choiceContainer != null)
        {
            Transform t = choiceContainer.Find("Option");
            if (t != null) choiceButtonTemplate = t.GetComponent<Button>();
        }
    }

    public void RegisterTalkTarget(NPC_Talk talkTarget)
    {
        if (talkTarget == null)
        {
            return;
        }

        talkTargetsInRange.Remove(talkTarget);
        talkTargetsInRange.Add(talkTarget);
    }

    public void UnregisterTalkTarget(NPC_Talk talkTarget)
    {
        if (talkTarget == null)
        {
            return;
        }

        talkTargetsInRange.Remove(talkTarget);
        if (activeTalkTarget == talkTarget && isDialogueActive)
        {
            EndDialogue();
        }
    }

    public void InteractFromTalkTarget(NPC_Talk talkTarget)
    {
        if (Time.frameCount == lastInteractFrame)
        {
            return;
        }

        if (isDialogueActive)
        {
            lastInteractFrame = Time.frameCount;
            AdvanceDialogue();
            return;
        }

        if (talkTarget == null || !talkTarget.CanInteractNow || !IsExternalUIUnblocked())
        {
            return;
        }

        BeginDialogueForTarget(talkTarget);
    }

    private void HandleInteractInput()
    {
        if (Time.frameCount == lastInteractFrame)
        {
            return;
        }

        // 对话已打开时，按 Interact（E）跳转至下一段话
        if (isDialogueActive)
        {
            lastInteractFrame = Time.frameCount;
            AdvanceDialogue();
            return;
        }

        // 仅当玩家处于 NPC 对话触发范围（NPC 停止并处于 Talk 状态）且未被其他界面占用时，按 E 弹出对话框
        if (!CanStartDialogueInRange(out NPC_Talk target))
        {
            return;
        }

        BeginDialogueForTarget(target);
    }

    private void BeginDialogueForTarget(NPC_Talk target)
    {
        DialogueSOs dialogueToStart = target.GetDialogueToPlay() ?? currentDialogue;
        if (dialogueToStart == null)
        {
            Debug.LogWarning($"[DialogueManager] '{target.name}' 未分配满足条件的 DialogueSOs，且 DialogueManager.currentDialogue 为空。", target);
            return;
        }

        activeTalkTarget = target;
        lastInteractFrame = Time.frameCount;
        StartDialogue(dialogueToStart);

        if (isDialogueActive)
        {
            target.NotifyDialogueStarted();
        }
        else
        {
            activeTalkTarget = null;
        }
    }

    private bool CanStartDialogueInRange(out NPC_Talk target)
    {
        target = GetActiveTalkTarget();
        if (target == null)
        {
            return false;
        }

        return IsExternalUIUnblocked();
    }

    private static bool IsExternalUIUnblocked()
    {
        return !GameManager.IsGameplayBlocked;
    }

    private NPC_Talk GetActiveTalkTarget()
    {
        for (int i = talkTargetsInRange.Count - 1; i >= 0; i--)
        {
            NPC_Talk candidate = talkTargetsInRange[i];
            if (candidate == null)
            {
                talkTargetsInRange.RemoveAt(i);
                continue;
            }

            if (candidate.CanInteractNow)
            {
                return candidate;
            }
        }

        return null;
    }

    public void SetCurrentDialogue(DialogueSOs dialogueSO)
    {
        currentDialogue = dialogueSO;
    }

    public void StartDialogue()
    {
        StartDialogue(currentDialogue);
    }

    public void StartDialogue(DialogueSOs dialogueSO)
    {
        if (dialogueSO == null || dialogueSO.lines == null || dialogueSO.lines.Length == 0)
        {
            Debug.LogWarning("[DialogueManager] 尝试启动空的 DialogueSOs 对话数据。", this);
            return;
        }

        if (!isDialogueActive && pauseGameDuringDialogue)
        {
            if (!GameManager.TryAcquireMenu(this, true))
            {
                return;
            }

            acquiredMenuLock = true;
        }

        StopTypingRoutine();
        ClearSpawnedChoices();
        SetChoicesVisible(false);

        currentDialogue = dialogueSO;
        dialogueIndex = 0;
        isDialogueActive = true;
        hasRecordedCurrentNodeCompletion = false;
        lastInteractFrame = Time.frameCount;

        SetDialogueUIVisible(true);
        OnDialogueStarted?.Invoke(dialogueSO);
        ShowDialogue();
    }

    public void AdvanceDialogue()
    {
        if (!isDialogueActive || currentDialogue == null)
        {
            return;
        }

        if (isTyping)
        {
            FinishCurrentLineImmediately();
            return;
        }

        if (choicesVisible)
        {
            return;
        }

        if (dialogueIndex < currentDialogue.lines.Length)
        {
            ShowDialogue();
        }
        else if (HasValidOptions(currentDialogue))
        {
            ShowChoices();
        }
        else
        {
            EndDialogue();
        }
    }

    private void ShowDialogue()
    {
        if (currentDialogue == null || dialogueIndex < 0 || dialogueIndex >= currentDialogue.lines.Length)
        {
            EndDialogue();
            return;
        }

        DialogueLine line = currentDialogue.lines[dialogueIndex];
        dialogueIndex++;

        if (line != null && line.speaker != null)
        {
            DialogueHistoryTracker tracker = GameManager.GetDialogueHistory();
            if (tracker != null)
            {
                tracker.RecordNPC(line.speaker);
            }
        }

        if (dialogueIndex >= currentDialogue.lines.Length)
        {
            RecordCurrentNodeCompletion();
        }

        if (actorName != null)
        {
            actorName.text = line != null && line.speaker != null ? line.speaker.actorName : string.Empty;
        }

        if (portrait != null)
        {
            Sprite speakerPortrait = line != null && line.speaker != null ? line.speaker.portrait : null;
            portrait.sprite = speakerPortrait;
            portrait.enabled = speakerPortrait != null;
            ApplyPortraitFraming(line != null ? line.speaker : null);
        }

        currentFullLine = line != null && line.text != null ? line.text : string.Empty;
        StopTypingRoutine();

        if (useTypewriter && dialogueText != null && typingSpeed > 0f)
        {
            typingRoutine = StartCoroutine(TypeLineRoutine(currentFullLine));
        }
        else
        {
            if (dialogueText != null)
            {
                dialogueText.text = currentFullLine;
            }

            TryRevealChoicesIfAtEnd();
        }
    }

    private IEnumerator TypeLineRoutine(string fullText)
    {
        isTyping = true;
        dialogueText.text = string.Empty;

        for (int i = 0; i < fullText.Length; i++)
        {
            dialogueText.text += fullText[i];
            yield return new WaitForSecondsRealtime(typingSpeed);
        }

        isTyping = false;
        typingRoutine = null;
        TryRevealChoicesIfAtEnd();
    }

    private void FinishCurrentLineImmediately()
    {
        StopTypingRoutine();
        if (dialogueText != null)
        {
            dialogueText.text = currentFullLine;
        }

        TryRevealChoicesIfAtEnd();
    }

    private void TryRevealChoicesIfAtEnd()
    {
        if (currentDialogue != null &&
            dialogueIndex >= currentDialogue.lines.Length &&
            HasValidOptions(currentDialogue))
        {
            ShowChoices();
        }
    }

    private void ShowChoices()
    {
        ClearSpawnedChoices();

        if (choiceContainer == null || choiceButtonTemplate == null || !HasValidOptions(currentDialogue))
        {
            SetChoicesVisible(false);
            return;
        }

        for (int i = 0; i < currentDialogue.options.Length; i++)
        {
            DialogueOption option = currentDialogue.options[i];
            if (option == null)
            {
                continue;
            }

            Button btn = Instantiate(choiceButtonTemplate, choiceContainer);
            btn.name = $"Option_{i + 1}";
            btn.gameObject.SetActive(true);

            TMP_Text label = btn.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = option.optionText;
            }

            DialogueSOs nextNode = option.nextDialogue;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => ChooseOption(nextNode));
            spawnedChoiceButtons.Add(btn);
        }

        SetChoicesVisible(spawnedChoiceButtons.Count > 0);
    }

    public void ChooseOption(DialogueSOs nextDialogue)
    {
        ClearSpawnedChoices();
        SetChoicesVisible(false);

        if (nextDialogue != null)
        {
            StartDialogue(nextDialogue);
        }
        else
        {
            EndDialogue();
        }
    }

    public void EndDialogue()
    {
        if (!isDialogueActive)
        {
            SetChoicesVisible(false);
            SetDialogueUIVisible(false);
            return;
        }

        DialogueSOs finishedDialogue = currentDialogue;
        NPC_Talk finishedTarget = activeTalkTarget;

        StopTypingRoutine();
        ClearSpawnedChoices();
        SetChoicesVisible(false);
        SetDialogueUIVisible(false);

        isDialogueActive = false;
        dialogueIndex = 0;
        currentDialogue = defaultDialogue;
        currentFullLine = string.Empty;
        activeTalkTarget = null;

        if (finishedTarget != null)
        {
            finishedTarget.EndTalk();
        }

        ReleasePauseIfNeeded();
        OnDialogueEnded?.Invoke(finishedDialogue);
    }

    private void StopTypingRoutine()
    {
        if (typingRoutine != null)
        {
            StopCoroutine(typingRoutine);
            typingRoutine = null;
        }

        isTyping = false;
    }

    private void ClearSpawnedChoices()
    {
        for (int i = 0; i < spawnedChoiceButtons.Count; i++)
        {
            if (spawnedChoiceButtons[i] != null)
            {
                Destroy(spawnedChoiceButtons[i].gameObject);
            }
        }

        spawnedChoiceButtons.Clear();
    }

    private void SetDialogueUIVisible(bool visible)
    {
        if (rootRaycaster != null)
        {
            rootRaycaster.enabled = visible;
        }

        if (canvasGroup == null)
        {
            return;
        }

        canvasGroup.alpha = visible ? 1f : 0f;
        canvasGroup.interactable = visible;
        canvasGroup.blocksRaycasts = visible;
    }

    private void SetChoicesVisible(bool visible)
    {
        choicesVisible = visible;
        if (choiceCanvasGroup == null)
        {
            return;
        }

        choiceCanvasGroup.alpha = visible ? 1f : 0f;
        choiceCanvasGroup.interactable = visible;
        choiceCanvasGroup.blocksRaycasts = visible;
    }

    private void ReleasePauseIfNeeded()
    {
        if (!acquiredMenuLock)
        {
            return;
        }

        acquiredMenuLock = false;
        GameManager.ReleaseMenu(this);
    }

    private void RecordCurrentNodeCompletion()
    {
        if (hasRecordedCurrentNodeCompletion || currentDialogue == null)
        {
            return;
        }

        hasRecordedCurrentNodeCompletion = true;
        DialogueHistoryTracker tracker = GameManager.GetDialogueHistory();
        if (tracker != null)
        {
            tracker.RecordDialogue(currentDialogue);
            if (currentDialogue.grantFlagsOnComplete != null)
            {
                for (int i = 0; i < currentDialogue.grantFlagsOnComplete.Length; i++)
                {
                    tracker.SetFlag(currentDialogue.grantFlagsOnComplete[i]);
                }
            }
        }

        if (currentDialogue.consumeItemsOnComplete != null && currentDialogue.consumeItemsOnComplete.Length > 0)
        {
            InventoryManager inventory = GameManager.GetInventory();
            if (inventory != null)
            {
                for (int i = 0; i < currentDialogue.consumeItemsOnComplete.Length; i++)
                {
                    DialogueItemRequirement req = currentDialogue.consumeItemsOnComplete[i];
                    if (req != null && req.item != null && req.requiredQuantity > 0)
                    {
                        inventory.RemoveItem(req.item, Mathf.Max(1, req.requiredQuantity));
                    }
                }
            }
        }

        QuestManager questManager = GameManager.GetQuestManager();
        if (questManager != null)
        {
            if (currentDialogue.completeQuestOnComplete != null)
            {
                questManager.CompleteQuest(currentDialogue.completeQuestOnComplete);
            }

            if (currentDialogue.acceptQuestOnComplete != null)
            {
                questManager.AcceptQuest(currentDialogue.acceptQuestOnComplete);
            }
        }
    }

    private static bool HasValidOptions(DialogueSOs dialogue)
    {
        return dialogue != null && dialogue.options != null && dialogue.options.Length > 0;
    }

    private void CacheDefaultPortraitTransform()
    {
        if (portrait == null || hasCachedPortraitTransform)
        {
            return;
        }

        RectTransform rt = portrait.rectTransform;
        if (rt != null)
        {
            defaultPortraitSize = rt.sizeDelta;
            defaultPortraitPosition = rt.anchoredPosition;
            hasCachedPortraitTransform = true;
        }
    }

    private void ApplyPortraitFraming(ActorSOs speaker)
    {
        if (portrait == null)
        {
            return;
        }

        CacheDefaultPortraitTransform();
        if (!hasCachedPortraitTransform)
        {
            return;
        }

        float scale = speaker != null && speaker.portraitScale > 0.01f ? speaker.portraitScale : 1f;
        Vector2 offset = speaker != null ? speaker.portraitOffset : Vector2.zero;

        RectTransform rt = portrait.rectTransform;
        rt.sizeDelta = defaultPortraitSize * scale;
        rt.anchoredPosition = defaultPortraitPosition + offset;
    }
}
