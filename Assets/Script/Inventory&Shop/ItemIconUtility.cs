using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 根据 Sprite 的紧致网格（非透明像素包围盒）统一 UI 物品图标的实际可视大小并居中对齐，
/// 避免不同画布尺寸或透明留白导致图标在商店槽位/背包槽位中大小不一。
/// </summary>
public static class ItemIconUtility
{
    public static void ApplyFittedSprite(Image targetImage, Sprite sprite, Vector2 targetVisualSize, Vector2 centerOffset)
    {
        if (targetImage == null)
        {
            return;
        }

        targetImage.sprite = sprite;
        bool hasSprite = sprite != null;
        targetImage.enabled = hasSprite;

        if (!hasSprite)
        {
            return;
        }

        targetImage.preserveAspect = true;

        RectTransform rt = targetImage.rectTransform;
        if (rt == null || targetVisualSize.x <= 0f || targetVisualSize.y <= 0f)
        {
            return;
        }

        Rect rect = sprite.rect;
        if (rect.width <= 0f || rect.height <= 0f)
        {
            return;
        }

        float artWidth = rect.width;
        float artHeight = rect.height;
        Vector2 artCenterFromRectCenter = Vector2.zero;

        Vector2[] vertices = sprite.vertices;
        float ppu = sprite.pixelsPerUnit;
        if (vertices != null && vertices.Length > 0 && ppu > 0f)
        {
            Vector2 rectCenterFromPivot = (rect.size * 0.5f) - sprite.pivot;
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minY = float.MaxValue;
            float maxY = float.MinValue;

            for (int i = 0; i < vertices.Length; i++)
            {
                float cx = (vertices[i].x * ppu) - rectCenterFromPivot.x;
                float cy = (vertices[i].y * ppu) - rectCenterFromPivot.y;
                if (cx < minX) minX = cx;
                if (cx > maxX) maxX = cx;
                if (cy < minY) minY = cy;
                if (cy > maxY) maxY = cy;
            }

            float tightWidth = maxX - minX;
            float tightHeight = maxY - minY;
            if (tightWidth > 0.5f && tightHeight > 0.5f)
            {
                artWidth = tightWidth;
                artHeight = tightHeight;
                artCenterFromRectCenter = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
            }
        }

        float scale = Mathf.Min(targetVisualSize.x / artWidth, targetVisualSize.y / artHeight);
        rt.sizeDelta = new Vector2(rect.width * scale, rect.height * scale);
        rt.anchoredPosition = centerOffset - (artCenterFromRectCenter * scale);
    }
}
