using UnityEngine;

[CreateAssetMenu(fileName = "New Actor", menuName = "Dialogue/Actor")]
public class ActorSOs : ScriptableObject
{
    public string actorName;
    public Sprite portrait;

    [Header("Portrait Framing (Optional)")]
    [Tooltip("相对于默认 PortraitBox 尺寸的缩放倍率（<=0 或 1 表示保持默认）")]
    public float portraitScale = 1f;
    [Tooltip("相对于默认 Portrait 锚点位置的偏移（像素）")]
    public Vector2 portraitOffset = Vector2.zero;
}
