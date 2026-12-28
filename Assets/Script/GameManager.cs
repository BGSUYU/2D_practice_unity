using System;
using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 全局游戏协调器（GameManager）：
///   1. 跨场景持久化对象生命周期管理与重复实例清理
///   2. 核心持久化子系统（Dialogue / DialogueHistory / Inventory / Shop / Stats / SkillTree / Exp）统一服务入口与缓存
///   3. 全局模态菜单互斥锁与游戏暂停（Time.timeScale）统一管理
///   4. 场景切换协调（切换前自动关闭对话/商店、释放菜单锁、防止重复触发、完成后重绑相机边界）
/// </summary>
[DefaultExecutionOrder(-200)]
public class GameManager : MonoBehaviour
{
    private const string FadeTriggerName = "FadeToBlack";

    public static GameManager Instance { get; private set; }

    public static event Action<bool> OnPauseStateChanged;
    public static event Action<string> OnSceneTransitionStarted;
    public static event Action<Scene> OnSceneLoaded;

    private static object activeMenuOwner;
    private static bool isPausedByMenu;
    private static float timeScaleBeforeMenuPause = 1f;
    private static bool isTransitioningScene;

    [Header("Persistent Objects")]
    public GameObject[] persistentObjects;

    private readonly List<GameObject> trackedPersistentObjects = new List<GameObject>();
    private Coroutine sceneTransitionRoutine;

    private DialogueManager dialogue;
    private DialogueHistoryTracker dialogueHistory;
    private InventoryManager inventory;
    private ShopManager shop;
    private StatsManager stats;
    private SkillTreeManager skillTree;
    private ExpManager exp;
    private QuestUI questUI;
    private QuestManager questManager;
    private MiniMenuUI miniMenuUI;

    public Transform PersistentPlayer { get; private set; }
    public DialogueManager Dialogue => dialogue;
    public DialogueHistoryTracker DialogueHistory => dialogueHistory;
    public InventoryManager Inventory => inventory;
    public ShopManager Shop => shop;
    public StatsManager Stats => stats;
    public SkillTreeManager SkillTree => skillTree;
    public ExpManager Exp => exp;
    public QuestUI QuestUI => questUI;
    public QuestManager QuestManager => questManager;
    public MiniMenuUI MiniMenuUI => miniMenuUI;

    public static object ActiveMenuOwner
    {
        get
        {
            CleanupDestroyedMenuOwner();
            return activeMenuOwner;
        }
    }

    public static bool IsMenuOpen => ActiveMenuOwner != null;
    public static bool IsPaused => Time.timeScale <= 0f || isPausedByMenu;
    public static bool IsTransitioningScene => isTransitioningScene;
    public static bool IsGameplayBlocked => IsPaused || IsMenuOpen || isTransitioningScene;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        Instance = null;
        activeMenuOwner = null;
        isPausedByMenu = false;
        timeScaleBeforeMenuPause = 1f;
        isTransitioningScene = false;
        OnPauseStateChanged = null;
        OnSceneTransitionStarted = null;
        OnSceneLoaded = null;
    }

    #region 生命周期与持久化管理

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            CleanupDuplicateObjects();
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        MarkPersistentObjects();
        RefreshCoreServices();
    }

    private void OnEnable()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            ForceReleaseMenuLock();
            isTransitioningScene = false;
            Instance = null;
        }
    }

    public void RegisterPersistentObject(GameObject obj)
    {
        if (obj == null || obj == gameObject || trackedPersistentObjects.Contains(obj))
        {
            return;
        }

        // DontDestroyOnLoad only works on root GameObjects.
        if (obj.transform.parent != null)
        {
            obj.transform.SetParent(null, true);
        }

        DontDestroyOnLoad(obj);
        trackedPersistentObjects.Add(obj);

        if (PersistentPlayer == null && obj.CompareTag("Player"))
        {
            PersistentPlayer = obj.transform;
        }

        CacheServicesFromObject(obj);
    }

    private void MarkPersistentObjects()
    {
        if (persistentObjects == null)
        {
            return;
        }

        foreach (GameObject obj in persistentObjects)
        {
            RegisterPersistentObject(obj);
        }
    }

    private void CleanupDuplicateObjects()
    {
        if (persistentObjects != null)
        {
            foreach (GameObject obj in persistentObjects)
            {
                if (obj != null && obj != gameObject)
                {
                    obj.SetActive(false);
                    Destroy(obj);
                }
            }
        }

        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    #endregion

    #region 核心子系统服务入口

    public void RefreshCoreServices()
    {
        for (int i = trackedPersistentObjects.Count - 1; i >= 0; i--)
        {
            GameObject obj = trackedPersistentObjects[i];
            if (obj == null)
            {
                trackedPersistentObjects.RemoveAt(i);
                continue;
            }

            CacheServicesFromObject(obj);
        }

        ResolvePersistentPlayer();
    }

    private void CacheServicesFromObject(GameObject obj)
    {
        if (obj == null)
        {
            return;
        }

        if (dialogue == null) dialogue = obj.GetComponentInChildren<DialogueManager>(true);
        if (dialogueHistory == null) dialogueHistory = obj.GetComponentInChildren<DialogueHistoryTracker>(true);
        if (inventory == null) inventory = obj.GetComponentInChildren<InventoryManager>(true);
        if (shop == null) shop = obj.GetComponentInChildren<ShopManager>(true);
        if (stats == null) stats = obj.GetComponentInChildren<StatsManager>(true);
        if (skillTree == null) skillTree = obj.GetComponentInChildren<SkillTreeManager>(true);
        if (exp == null) exp = obj.GetComponentInChildren<ExpManager>(true);
        if (questUI == null) questUI = obj.GetComponentInChildren<QuestUI>(true);
        if (questManager == null) questManager = obj.GetComponentInChildren<QuestManager>(true);
        if (miniMenuUI == null) miniMenuUI = obj.GetComponentInChildren<MiniMenuUI>(true);
    }

    public static DialogueManager GetDialogue()
    {
        if (Instance != null)
        {
            return ResolveCached(ref Instance.dialogue, DialogueManager.Instance);
        }

        return ResolveStandalone(DialogueManager.Instance);
    }

    public static DialogueHistoryTracker GetDialogueHistory()
    {
        if (Instance != null)
        {
            return ResolveCached(ref Instance.dialogueHistory, DialogueHistoryTracker.Instance);
        }

        return ResolveStandalone(DialogueHistoryTracker.Instance);
    }

    public static InventoryManager GetInventory()
    {
        if (Instance != null)
        {
            return ResolveCached(ref Instance.inventory, InventoryManager.Instance);
        }

        return ResolveStandalone(InventoryManager.Instance);
    }

    public static ShopManager GetShop()
    {
        if (Instance != null)
        {
            return ResolveCached(ref Instance.shop, ShopManager.Instance);
        }

        return ResolveStandalone(ShopManager.Instance);
    }

    public static StatsManager GetStats()
    {
        if (Instance != null)
        {
            return ResolveCached(ref Instance.stats, StatsManager.Instance);
        }

        return ResolveStandalone(StatsManager.Instance);
    }

    public static SkillTreeManager GetSkillTree()
    {
        if (Instance != null)
        {
            return ResolveCached(ref Instance.skillTree, SkillTreeManager.Instance);
        }

        return ResolveStandalone(SkillTreeManager.Instance);
    }

    public static ExpManager GetExp()
    {
        if (Instance != null)
        {
            return ResolveCached(ref Instance.exp, null);
        }

        return FindFirstObjectByType<ExpManager>(FindObjectsInactive.Include);
    }

    public static QuestUI GetQuestUI()
    {
        if (Instance != null)
        {
            return ResolveCached(ref Instance.questUI, QuestUI.Instance);
        }

        return ResolveStandalone(QuestUI.Instance);
    }

    public static QuestManager GetQuestManager()
    {
        if (Instance != null)
        {
            return ResolveCached(ref Instance.questManager, QuestManager.Instance);
        }

        return ResolveStandalone(QuestManager.Instance);
    }

    public static MiniMenuUI GetMiniMenuUI()
    {
        if (Instance != null)
        {
            return ResolveCached(ref Instance.miniMenuUI, MiniMenuUI.Instance);
        }

        return ResolveStandalone(MiniMenuUI.Instance);
    }

    public static Transform GetPlayer()
    {
        if (Instance != null)
        {
            return Instance.ResolvePersistentPlayer();
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        return playerObj != null ? playerObj.transform : null;
    }

    private static T ResolveCached<T>(ref T cache, T singletonInstance) where T : UnityEngine.Object
    {
        if (cache != null)
        {
            return cache;
        }

        cache = singletonInstance != null
            ? singletonInstance
            : FindFirstObjectByType<T>(FindObjectsInactive.Include);
        return cache;
    }

    private static T ResolveStandalone<T>(T singletonInstance) where T : UnityEngine.Object
    {
        return singletonInstance != null
            ? singletonInstance
            : FindFirstObjectByType<T>(FindObjectsInactive.Include);
    }

    #endregion

    #region 模态菜单互斥锁与暂停管理

    public static bool TryAcquireMenu(object owner, bool pauseGame = true)
    {
        if (owner == null || isTransitioningScene)
        {
            return false;
        }

        CleanupDestroyedMenuOwner();

        if (activeMenuOwner != null && !ReferenceEquals(activeMenuOwner, owner))
        {
            return false;
        }

        activeMenuOwner = owner;

        if (pauseGame && !isPausedByMenu)
        {
            timeScaleBeforeMenuPause = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            isPausedByMenu = true;
            OnPauseStateChanged?.Invoke(true);
        }

        return true;
    }

    public static void ReleaseMenu(object owner)
    {
        CleanupDestroyedMenuOwner();

        if (owner == null || !ReferenceEquals(activeMenuOwner, owner))
        {
            return;
        }

        activeMenuOwner = null;
        RestoreTimeScaleAfterMenu();
    }

    public static void ForceReleaseMenuLock()
    {
        activeMenuOwner = null;
        if (isPausedByMenu)
        {
            isPausedByMenu = false;
            Time.timeScale = 1f;
            OnPauseStateChanged?.Invoke(false);
        }
        else if (Time.timeScale <= 0f)
        {
            Time.timeScale = 1f;
        }
    }

    private static void CleanupDestroyedMenuOwner()
    {
        if (activeMenuOwner is UnityEngine.Object unityObj && unityObj == null)
        {
            activeMenuOwner = null;
            RestoreTimeScaleAfterMenu();
        }
    }

    private static void RestoreTimeScaleAfterMenu()
    {
        if (!isPausedByMenu)
        {
            return;
        }

        isPausedByMenu = false;
        Time.timeScale = timeScaleBeforeMenuPause > 0f ? timeScaleBeforeMenuPause : 1f;
        OnPauseStateChanged?.Invoke(false);
    }

    #endregion

    #region 场景切换与全局进度管理

    public bool TransitionToScene(
        string sceneName,
        Vector2 targetPlayerPosition,
        Transform playerOverride = null,
        Animator fadeAnim = null,
        float fadeTime = 0f)
    {
        if (isTransitioningScene)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning("[GameManager] 尝试切换场景失败：sceneName 为空。", this);
            return false;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning($"[GameManager] 目标场景 '{sceneName}' 未加入 Build Settings，无法切换。", this);
            return false;
        }

        CloseActiveOverlaySystems();
        ForceReleaseMenuLock();
        isTransitioningScene = true;
        OnSceneTransitionStarted?.Invoke(sceneName);

        if (fadeAnim != null)
        {
            if (fadeAnim.TryGetComponent(out FadeController fadeController))
            {
                fadeController.TriggerFadeToBlack();
            }
            else
            {
                fadeAnim.enabled = true;
                fadeAnim.SetTrigger(FadeTriggerName);
            }
        }

        Transform targetPlayer = playerOverride != null ? playerOverride : ResolvePersistentPlayer();

        if (fadeTime > 0f)
        {
            if (sceneTransitionRoutine != null)
            {
                StopCoroutine(sceneTransitionRoutine);
            }

            sceneTransitionRoutine = StartCoroutine(SceneTransitionRoutine(sceneName, targetPlayerPosition, targetPlayer, fadeTime));
        }
        else
        {
            CompleteSceneTransition(sceneName, targetPlayerPosition, targetPlayer);
        }

        return true;
    }

    public void ResetWorldProgress()
    {
        CloseActiveOverlaySystems();
        ForceReleaseMenuLock();

        DialogueHistoryTracker history = GetDialogueHistory();
        if (history != null)
        {
            history.ResetHistory();
        }

        QuestManager activeQuestManager = GetQuestManager();
        if (activeQuestManager != null)
        {
            activeQuestManager.ResetAllQuests();
        }
    }

    private IEnumerator SceneTransitionRoutine(
        string sceneName,
        Vector2 targetPlayerPosition,
        Transform targetPlayer,
        float fadeTime)
    {
        yield return new WaitForSecondsRealtime(fadeTime);
        sceneTransitionRoutine = null;
        CompleteSceneTransition(sceneName, targetPlayerPosition, targetPlayer);
    }

    private void CompleteSceneTransition(string sceneName, Vector2 targetPlayerPosition, Transform targetPlayer)
    {
        MovePlayerToPosition(targetPlayer, targetPlayerPosition);
        SceneManager.LoadScene(sceneName);
    }

    private static void MovePlayerToPosition(Transform targetPlayer, Vector2 targetPosition)
    {
        if (targetPlayer == null)
        {
            return;
        }

        Vector3 currentPosition = targetPlayer.position;
        targetPlayer.position = new Vector3(targetPosition.x, targetPosition.y, currentPosition.z);

        if (targetPlayer.TryGetComponent(out Rigidbody2D body))
        {
            body.velocity = Vector2.zero;
        }
    }

    private void CloseActiveOverlaySystems()
    {
        DialogueManager dialogueManager = GetDialogue();
        if (dialogueManager != null && dialogueManager.IsDialogueActive)
        {
            dialogueManager.EndDialogue();
        }

        if (ShopKeeper.CurrentShopKeeper != null && ShopKeeper.CurrentShopKeeper.IsShopOpen)
        {
            ShopKeeper.CurrentShopKeeper.CloseShop();
        }

        SkillTreeManager activeSkillTree = GetSkillTree();
        if (activeSkillTree != null && activeSkillTree.IsOpen)
        {
            activeSkillTree.SetSkillTreeOpen(false);
        }

        StatsManager activeStats = GetStats();
        if (activeStats != null && activeStats.statsUI != null && activeStats.statsUI.IsOpen)
        {
            activeStats.statsUI.Close();
        }

        QuestUI activeQuestUI = GetQuestUI();
        if (activeQuestUI != null && activeQuestUI.IsOpen)
        {
            activeQuestUI.Close();
        }

        MiniMenuUI activeMiniMenu = GetMiniMenuUI();
        if (activeMiniMenu != null && activeMiniMenu.IsExpanded)
        {
            activeMiniMenu.CollapseMenu();
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        isTransitioningScene = false;
        sceneTransitionRoutine = null;
        ForceReleaseMenuLock();
        Time.timeScale = 1f;

        RefreshCoreServices();
        Transform playerTransform = ResolvePersistentPlayer();
        RebindCamerasAndConfiners(scene, playerTransform);
        OnSceneLoaded?.Invoke(scene);
    }

    private void RebindCamerasAndConfiners(Scene scene, Transform playerTransform)
    {
        CinemachineVirtualCamera[] virtualCameras = FindObjectsByType<CinemachineVirtualCamera>(FindObjectsSortMode.None);
        foreach (CinemachineVirtualCamera vcam in virtualCameras)
        {
            if (vcam == null)
            {
                continue;
            }

            if (playerTransform != null && vcam.Follow == null)
            {
                vcam.Follow = playerTransform;
            }

            if (vcam.TryGetComponent(out ConfinerFinder confinerFinder))
            {
                confinerFinder.BindSceneConfiner(scene);
            }

            // Snap camera immediately to the player's new spawn location.
            vcam.PreviousStateIsValid = false;
        }
    }

    private Transform ResolvePersistentPlayer()
    {
        if (PersistentPlayer != null)
        {
            return PersistentPlayer;
        }

        foreach (GameObject obj in trackedPersistentObjects)
        {
            if (obj != null && obj.CompareTag("Player"))
            {
                PersistentPlayer = obj.transform;
                return PersistentPlayer;
            }
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        PersistentPlayer = playerObj != null ? playerObj.transform : null;
        return PersistentPlayer;
    }

    #endregion
}
