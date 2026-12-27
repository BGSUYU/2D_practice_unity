using System.Collections.Generic;
using Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-200)]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Persistent Objects")]
    public GameObject[] persistentObjects;

    private readonly List<GameObject> trackedPersistentObjects = new List<GameObject>();

    public Transform PersistentPlayer { get; private set; }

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

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Time.timeScale = 1f;

        Transform playerTransform = ResolvePersistentPlayer();
        RebindCamerasAndConfiners(scene, playerTransform);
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
}
