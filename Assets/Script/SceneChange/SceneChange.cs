using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider2D))]
public class SceneChange : MonoBehaviour
{
    private const string FadeTriggerName = "FadeToBlack";

    [Header("Target Scene")]
    public string sceneToLoad;
    public Vector2 newPlayerPosition;

    [Header("Fade Transition")]
    public Animator fadeAnim;
    [Min(0f)] public float fadeTime = 0.5f;

    [Header("Trigger Settings")]
    public string playerTag = "Player";

    private Transform player;
    private bool isTransitioning;

    private void Reset()
    {
        BoxCollider2D triggerCollider = GetComponent<BoxCollider2D>();
        if (triggerCollider != null)
        {
            triggerCollider.isTrigger = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (isTransitioning || collision == null || !collision.CompareTag(playerTag))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(sceneToLoad))
        {
            Debug.LogWarning($"[SceneChange] '{name}' 未配置目标场景名称 sceneToLoad。", this);
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneToLoad))
        {
            Debug.LogWarning($"[SceneChange] 目标场景 '{sceneToLoad}' 未加入 Build Settings，无法切换。", this);
            return;
        }

        player = collision.transform;
        isTransitioning = true;
        Time.timeScale = 1f;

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

        if (fadeTime > 0f)
        {
            StartCoroutine(DelayFade());
        }
        else
        {
            MovePlayerToTargetPosition();
            SceneManager.LoadScene(sceneToLoad);
        }
    }

    private IEnumerator DelayFade()
    {
        yield return new WaitForSeconds(fadeTime);
        MovePlayerToTargetPosition();
        SceneManager.LoadScene(sceneToLoad);
    }

    private void MovePlayerToTargetPosition()
    {
        if (player == null)
        {
            return;
        }

        Vector3 currentPosition = player.position;
        player.position = new Vector3(newPlayerPosition.x, newPlayerPosition.y, currentPosition.z);

        if (player.TryGetComponent(out Rigidbody2D body))
        {
            body.velocity = Vector2.zero;
        }
    }
}
