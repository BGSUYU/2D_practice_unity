using Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CinemachineConfiner2D))]
public class ConfinerFinder : MonoBehaviour
{
    [Header("Confiner Lookup")]
    public string confinerTag = "Confiner";
    public string fallbackObjectName = "Confiner";

    private CinemachineConfiner2D confiner;
    private CinemachineVirtualCamera virtualCamera;

    private void Awake()
    {
        confiner = GetComponent<CinemachineConfiner2D>();
        virtualCamera = GetComponent<CinemachineVirtualCamera>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        BindSceneConfiner(SceneManager.GetActiveScene());
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        BindSceneConfiner(scene);
        if (virtualCamera != null)
        {
            // Snap camera immediately to the player's new spawn position during fade-in.
            virtualCamera.PreviousStateIsValid = false;
        }
    }

    public void BindSceneConfiner(Scene scene)
    {
        if (confiner == null)
        {
            confiner = GetComponent<CinemachineConfiner2D>();
        }

        if (confiner == null)
        {
            return;
        }

        Collider2D targetBounds = FindConfinerInScene(scene);
        confiner.m_BoundingShape2D = targetBounds;
        confiner.InvalidateCache();
    }

    private Collider2D FindConfinerInScene(Scene scene)
    {
        if (!string.IsNullOrEmpty(confinerTag))
        {
            try
            {
                GameObject[] taggedObjects = GameObject.FindGameObjectsWithTag(confinerTag);
                foreach (GameObject candidate in taggedObjects)
                {
                    if (candidate != null && candidate.scene == scene &&
                        candidate.TryGetComponent(out PolygonCollider2D polygonCollider))
                    {
                        return polygonCollider;
                    }
                }

                foreach (GameObject candidate in taggedObjects)
                {
                    if (candidate != null && candidate.scene == scene &&
                        candidate.TryGetComponent(out Collider2D anyCollider))
                    {
                        return anyCollider;
                    }
                }
            }
            catch (UnityException)
            {
                // Fallback to name lookup if the tag is not registered yet.
            }
        }

        if (!string.IsNullOrEmpty(fallbackObjectName))
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root == null)
                {
                    continue;
                }

                Transform match = root.name == fallbackObjectName
                    ? root.transform
                    : root.transform.Find(fallbackObjectName);
                if (match != null && match.TryGetComponent(out Collider2D col))
                {
                    return col;
                }
            }
        }

        Debug.LogWarning($"[ConfinerFinder] 场景 '{scene.name}' 中未找到 Tag='{confinerTag}' 或名称为 '{fallbackObjectName}' 的边界限制器。", this);
        return null;
    }
}
