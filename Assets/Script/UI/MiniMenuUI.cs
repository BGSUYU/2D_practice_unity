using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 左下角可展开迷你菜单控制器（挂载于 MiniMenuCanvas）：
///   点击蓝色 “+” 按钮展开/收起菜单，包含 Stats、Skill、Quest 三个快捷入口按钮，
///   支持在三者之间一键互斥切换，且在菜单暂停（Time.timeScale == 0）时依然可平滑展开与点击。
/// </summary>
public class MiniMenuUI : MonoBehaviour
{
    public static MiniMenuUI Instance { get; private set; }

    [Header("Toggle Button")]
    public Button toggleButton;
    public Image toggleIconImage;
    public Sprite expandIconSprite;
    public Sprite collapseIconSprite;

    [Header("Expandable Menu Drawer")]
    public CanvasGroup drawerCanvasGroup;
    public RectTransform drawerRectTransform;
    public Button statsButton;
    public Button skillButton;
    public Button questButton;

    [Header("Behavior")]
    public bool startExpanded = false;
    public bool collapseAfterSelect = true;
    [Min(0f)] public float animationDuration = 0.14f;
    public float collapsedOffsetY = -18f;

    private bool isExpanded;
    private Vector2 expandedAnchoredPosition;
    private Coroutine animateRoutine;

    public bool IsExpanded => isExpanded;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            return;
        }

        Instance = this;
        AutoResolveReferences();

        if (drawerRectTransform != null)
        {
            expandedAnchoredPosition = drawerRectTransform.anchoredPosition;
        }

        BindButtons();
    }

    private void Start()
    {
        SetExpanded(startExpanded, immediate: true);
    }

    private void OnDestroy()
    {
        UnbindButtons();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void ToggleMenu()
    {
        SetExpanded(!isExpanded, immediate: false);
    }

    public void CollapseMenu()
    {
        if (isExpanded)
        {
            SetExpanded(false, immediate: false);
        }
    }

    public void SetExpanded(bool expanded, bool immediate = false)
    {
        isExpanded = expanded;
        UpdateToggleIcon();

        if (animateRoutine != null)
        {
            StopCoroutine(animateRoutine);
            animateRoutine = null;
        }

        if (drawerCanvasGroup == null)
        {
            return;
        }

        if (immediate || animationDuration <= 0.001f || !isActiveAndEnabled)
        {
            ApplyDrawerState(expanded ? 1f : 0f, expanded);
            return;
        }

        animateRoutine = StartCoroutine(AnimateDrawerRoutine(expanded));
    }

    public void OpenStatsPanel()
    {
        if (!CanSwitchOverlayPanels())
        {
            return;
        }

        StatsUI statsUI = ResolveStatsUI();
        if (statsUI == null)
        {
            return;
        }

        if (statsUI.IsOpen)
        {
            statsUI.Close();
        }
        else
        {
            CloseOtherQuickPanels(excludeStats: true);
            statsUI.ToggleStats();
        }

        if (collapseAfterSelect)
        {
            CollapseMenu();
        }
    }

    public void OpenSkillPanel()
    {
        if (!CanSwitchOverlayPanels())
        {
            return;
        }

        SkillTreeManager skillTree = GameManager.GetSkillTree();
        if (skillTree == null)
        {
            return;
        }

        if (skillTree.IsOpen)
        {
            skillTree.SetSkillTreeOpen(false);
        }
        else
        {
            CloseOtherQuickPanels(excludeSkill: true);
            skillTree.SetSkillTreeOpen(true);
        }

        if (collapseAfterSelect)
        {
            CollapseMenu();
        }
    }

    public void OpenQuestPanel()
    {
        if (!CanSwitchOverlayPanels())
        {
            return;
        }

        QuestUI questUI = GameManager.GetQuestUI();
        if (questUI == null)
        {
            return;
        }

        if (questUI.IsOpen)
        {
            questUI.Close();
        }
        else
        {
            CloseOtherQuickPanels(excludeQuest: true);
            questUI.Open();
        }

        if (collapseAfterSelect)
        {
            CollapseMenu();
        }
    }

    private static bool CanSwitchOverlayPanels()
    {
        if (GameManager.IsTransitioningScene)
        {
            return false;
        }

        DialogueManager dialogue = GameManager.GetDialogue();
        if (dialogue != null && dialogue.IsDialogueActive)
        {
            return false;
        }

        if (ShopKeeper.CurrentShopKeeper != null && ShopKeeper.CurrentShopKeeper.IsShopOpen)
        {
            return false;
        }

        return true;
    }

    private static void CloseOtherQuickPanels(bool excludeStats = false, bool excludeSkill = false, bool excludeQuest = false)
    {
        if (!excludeStats)
        {
            StatsUI statsUI = ResolveStatsUI();
            if (statsUI != null && statsUI.IsOpen)
            {
                statsUI.Close();
            }
        }

        if (!excludeSkill)
        {
            SkillTreeManager skillTree = GameManager.GetSkillTree();
            if (skillTree != null && skillTree.IsOpen)
            {
                skillTree.SetSkillTreeOpen(false);
            }
        }

        if (!excludeQuest)
        {
            QuestUI questUI = GameManager.GetQuestUI();
            if (questUI != null && questUI.IsOpen)
            {
                questUI.Close();
            }
        }
    }

    private static StatsUI ResolveStatsUI()
    {
        StatsManager stats = GameManager.GetStats();
        if (stats != null && stats.statsUI != null)
        {
            return stats.statsUI;
        }

        return FindFirstObjectByType<StatsUI>(FindObjectsInactive.Include);
    }

    private IEnumerator AnimateDrawerRoutine(bool targetExpanded)
    {
        float startAlpha = drawerCanvasGroup.alpha;
        float targetAlpha = targetExpanded ? 1f : 0f;
        float elapsed = 0f;

        if (targetExpanded)
        {
            drawerCanvasGroup.interactable = true;
            drawerCanvasGroup.blocksRaycasts = true;
        }

        while (elapsed < animationDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / animationDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            float progress = Mathf.Lerp(startAlpha, targetAlpha, eased);
            ApplyDrawerState(progress, targetExpanded);
            yield return null;
        }

        ApplyDrawerState(targetAlpha, targetExpanded);
        animateRoutine = null;
    }

    private void ApplyDrawerState(float alphaProgress, bool interactive)
    {
        if (drawerCanvasGroup != null)
        {
            drawerCanvasGroup.alpha = alphaProgress;
            drawerCanvasGroup.interactable = interactive && alphaProgress > 0.01f;
            drawerCanvasGroup.blocksRaycasts = interactive && alphaProgress > 0.01f;
        }

        if (drawerRectTransform != null)
        {
            float yOffset = Mathf.Lerp(collapsedOffsetY, 0f, alphaProgress);
            drawerRectTransform.anchoredPosition = new Vector2(
                expandedAnchoredPosition.x,
                expandedAnchoredPosition.y + yOffset);
        }
    }

    private void UpdateToggleIcon()
    {
        if (toggleIconImage == null)
        {
            return;
        }

        Sprite target = isExpanded ? collapseIconSprite : expandIconSprite;
        if (target != null)
        {
            toggleIconImage.sprite = target;
        }
    }

    private void BindButtons()
    {
        if (toggleButton != null)
        {
            toggleButton.onClick.RemoveListener(ToggleMenu);
            toggleButton.onClick.AddListener(ToggleMenu);
        }

        if (statsButton != null)
        {
            statsButton.onClick.RemoveListener(OpenStatsPanel);
            statsButton.onClick.AddListener(OpenStatsPanel);
        }

        if (skillButton != null)
        {
            skillButton.onClick.RemoveListener(OpenSkillPanel);
            skillButton.onClick.AddListener(OpenSkillPanel);
        }

        if (questButton != null)
        {
            questButton.onClick.RemoveListener(OpenQuestPanel);
            questButton.onClick.AddListener(OpenQuestPanel);
        }
    }

    private void UnbindButtons()
    {
        if (toggleButton != null) toggleButton.onClick.RemoveListener(ToggleMenu);
        if (statsButton != null) statsButton.onClick.RemoveListener(OpenStatsPanel);
        if (skillButton != null) skillButton.onClick.RemoveListener(OpenSkillPanel);
        if (questButton != null) questButton.onClick.RemoveListener(OpenQuestPanel);
    }

    private void AutoResolveReferences()
    {
        if (toggleButton == null)
        {
            Transform t = transform.Find("MiniMenuRoot/ToggleButton");
            if (t != null) toggleButton = t.GetComponent<Button>();
        }

        if (toggleIconImage == null && toggleButton != null)
        {
            Transform t = toggleButton.transform.Find("PlusIcon");
            if (t != null) toggleIconImage = t.GetComponent<Image>();
        }

        Transform drawer = transform.Find("MiniMenuRoot/MenuDrawer");
        if (drawer != null)
        {
            if (drawerCanvasGroup == null) drawerCanvasGroup = drawer.GetComponent<CanvasGroup>();
            if (drawerRectTransform == null) drawerRectTransform = drawer as RectTransform;
            if (statsButton == null)
            {
                Transform b = drawer.Find("StatsButton");
                if (b != null) statsButton = b.GetComponent<Button>();
            }
            if (skillButton == null)
            {
                Transform b = drawer.Find("SkillButton");
                if (b != null) skillButton = b.GetComponent<Button>();
            }
            if (questButton == null)
            {
                Transform b = drawer.Find("QuestButton");
                if (b != null) questButton = b.GetComponent<Button>();
            }
        }
    }
}
