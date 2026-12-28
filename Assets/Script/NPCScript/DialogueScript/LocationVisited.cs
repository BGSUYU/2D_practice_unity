using System;
using UnityEngine;

/// <summary>
/// 位置区域触发器（LocationVisited）：
///   挂载于带有 Trigger Collider2D 的地图区域对象上；
///   当玩家进入该区域时，自动向 DialogueHistoryTracker 记录已到达过该 LocationSOs，
///   供 DialogueSOs.requiredLocations / forbiddenLocations 条件对话判定。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class LocationVisited : MonoBehaviour
{
    [Header("位置配置")]
    public LocationSOs locationSO;
    public string playerTag = "Player";
    [Tooltip("首次进入该区域时在 Console 输出提示日志")]
    public bool logFirstVisit = true;

    [Header("Scene 视图范围显示")]
    public Color gizmoFillColor = new Color(1f, 0.85f, 0.2f, 0.22f);
    public Color gizmoWireColor = new Color(1f, 0.85f, 0.2f, 0.95f);

    public event Action<LocationSOs> OnLocationVisited;

    private bool recordedLocally;

    private void Reset()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null && !col.isTrigger)
        {
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        TryRecordVisit(collision);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (!recordedLocally)
        {
            TryRecordVisit(collision);
        }
    }

    private void TryRecordVisit(Collider2D collision)
    {
        if (locationSO == null || collision == null || !collision.CompareTag(playerTag))
        {
            return;
        }

        DialogueHistoryTracker tracker = GameManager.GetDialogueHistory();
        if (tracker == null)
        {
            return;
        }

        bool isFirstVisit = !tracker.HasVisitedLocation(locationSO);
        tracker.RecordLocation(locationSO);
        recordedLocally = true;

        if (isFirstVisit)
        {
            if (logFirstVisit)
            {
                string label = !string.IsNullOrEmpty(locationSO.displayName) ? locationSO.displayName : locationSO.name;
                Debug.Log($"[LocationVisited] Player visited location: {label}", this);
            }

            OnLocationVisited?.Invoke(locationSO);
        }
    }

    private void OnDrawGizmos()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box != null)
        {
            Matrix4x4 prevMatrix = Gizmos.matrix;
            Color prevColor = Gizmos.color;

            Gizmos.matrix = transform.localToWorldMatrix;
            Vector3 center = new Vector3(box.offset.x, box.offset.y, 0f);
            Vector3 size = new Vector3(box.size.x, box.size.y, 0.05f);

            Gizmos.color = gizmoFillColor;
            Gizmos.DrawCube(center, size);
            Gizmos.color = gizmoWireColor;
            Gizmos.DrawWireCube(center, size);

            Gizmos.color = prevColor;
            Gizmos.matrix = prevMatrix;
            return;
        }

        CircleCollider2D circle = GetComponent<CircleCollider2D>();
        if (circle != null)
        {
            Color prevColor = Gizmos.color;
            Vector3 worldCenter = transform.TransformPoint(circle.offset);
            float scale = Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
            Gizmos.color = gizmoWireColor;
            Gizmos.DrawWireSphere(worldCenter, circle.radius * scale);
            Gizmos.color = prevColor;
        }
    }
}
