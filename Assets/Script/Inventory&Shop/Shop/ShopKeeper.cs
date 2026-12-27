using System.Collections.Generic;
using UnityEngine;

public class ShopKeeper : MonoBehaviour
{
    private const string PlayerInRangeParam = "playerInRange";

    public static ShopKeeper CurrentShopKeeper { get; private set; }

    [Header("Shop UI")]
    public ShopManager shopManager;
    public Animator promptAnimator;
    public RuntimeAnimatorController portraitController;

    [Header("Shop Stock")]
    public List<ShopItems> shopItems = new List<ShopItems>();
    public List<ShopItems> shopWeapons = new List<ShopItems>();
    public List<ShopItems> shopArmour = new List<ShopItems>();

    [Header("Interaction")]
    public string interactButtonName = "Interact";
    public bool closeOnEscape = true;

    private bool playerInRange;
    private bool isShopOpen;
    private float timeScaleBeforeOpening = 1f;

    public bool IsShopOpen => isShopOpen;

    private void Awake()
    {
        if (promptAnimator == null)
        {
            Transform promptTransform = transform.Find("PromptCanvas/InteractPrompt");
            if (promptTransform != null)
            {
                promptAnimator = promptTransform.GetComponent<Animator>();
            }
        }
    }

    private void Start()
    {
        ResolveShopManager();
        SetPromptVisible(false);
    }

    private void ResolveShopManager()
    {
        if (ShopManager.Instance != null && shopManager != ShopManager.Instance)
        {
            shopManager = ShopManager.Instance;
        }
        else if (shopManager == null)
        {
            shopManager = FindFirstObjectByType<ShopManager>(FindObjectsInactive.Include);
        }
    }

    private void Update()
    {
        if (isShopOpen && closeOnEscape && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseShop();
            return;
        }

        if (!playerInRange)
        {
            return;
        }

        if (Input.GetButtonDown(interactButtonName))
        {
            if (isShopOpen)
            {
                CloseShop();
            }
            else
            {
                OpenShop();
            }
        }
    }

    public void ToggleShop()
    {
        if (isShopOpen)
        {
            CloseShop();
        }
        else if (playerInRange)
        {
            OpenShop();
        }
    }

    public void OpenShop()
    {
        ResolveShopManager();
        if (isShopOpen || shopManager == null)
        {
            return;
        }

        // 与属性面板、技能树互斥，避免同时打开多个暂停菜单。
        if (!SkillTreeManager.TryAcquireMenu(this))
        {
            return;
        }

        CurrentShopKeeper = this;
        isShopOpen = true;
        timeScaleBeforeOpening = Time.timeScale;
        Time.timeScale = 0f;

        if (portraitController != null)
        {
            shopManager.SetShopkeeperPortrait(portraitController);
        }

        if (shopItems != null && shopItems.Count > 0)
        {
            shopManager.PopulateShopItems(shopItems);
        }
        else
        {
            shopManager.PopulateShopItems();
        }

        shopManager.SetShopUIVisible(true);
    }

    public void CloseShop()
    {
        if (!isShopOpen)
        {
            return;
        }

        isShopOpen = false;
        if (shopManager != null)
        {
            shopManager.SetShopUIVisible(false);
        }

        Time.timeScale = timeScaleBeforeOpening;
        SkillTreeManager.ReleaseMenu(this);

        if (CurrentShopKeeper == this)
        {
            CurrentShopKeeper = null;
        }
    }

    public void OpenItemShop()
    {
        if (shopManager != null)
        {
            shopManager.PopulateShopItems(shopItems);
        }
    }

    public void OpenWeaponShop()
    {
        if (shopManager != null)
        {
            shopManager.PopulateShopItems(shopWeapons);
        }
    }

    public void OpenArmourShop()
    {
        if (shopManager != null)
        {
            shopManager.PopulateShopItems(shopArmour);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision == null || !collision.CompareTag("Player"))
        {
            return;
        }

        playerInRange = true;
        SetPromptVisible(true);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision == null || !collision.CompareTag("Player"))
        {
            return;
        }

        playerInRange = false;
        SetPromptVisible(false);

        if (isShopOpen)
        {
            CloseShop();
        }
    }

    private void OnDisable()
    {
        if (isShopOpen)
        {
            CloseShop();
        }
    }

    private void SetPromptVisible(bool visible)
    {
        if (promptAnimator != null)
        {
            promptAnimator.SetBool(PlayerInRangeParam, visible);
        }
    }
}
