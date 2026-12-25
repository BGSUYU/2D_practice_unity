using System.Collections;
using UnityEngine;

public class UseItem
{
    public bool ApplyItemEffects(ItemSO item)
    {
        StatsManager stats = StatsManager.Instance;
        if (item == null || stats == null || item.isgold ||
            (item.HealsOnly && stats.currentHealth >= stats.maxHealth))
        {
            return false;
        }

        if (item.duration > 0f)
        {
            // 由角色属性管理器计时，关闭背包不会中断效果。
            stats.StartCoroutine(EffectTime(item, item.duration));
        }
        else
        {
            ApplyStats(stats, item);
        }

        return true;
    }

    private static void ApplyStats(StatsManager stats, ItemSO item)
    {
        if (item.maxHealth != 0)
        {
            stats.AdjustMaxHealth(item.maxHealth);
        }
        if (item.currentHealth != 0)
        {
            stats.UpdateHealth(item.currentHealth);
        }
        if (item.speed != 0f)
        {
            stats.UpdateSpeed(item.speed);
        }
        if (item.damage != 0)
        {
            stats.UpdateDamage(item.damage);
        }
    }

    private static IEnumerator EffectTime(ItemSO item, float itemDuration)
    {
        StatsManager stats = StatsManager.Instance;
        int oldMaxHealth = stats.maxHealth;
        int oldHealth = stats.currentHealth;
        float oldSpeed = stats.moveSpeed;
        int oldDamage = stats.damage;

        ApplyStats(stats, item);

        // 每次使用单独记录实际变化，避免把溢出的治疗量也扣掉。
        int maxHealthChange = stats.maxHealth - oldMaxHealth;
        int healthChange = stats.currentHealth - oldHealth;
        float speedChange = stats.moveSpeed - oldSpeed;
        int damageChange = stats.damage - oldDamage;

        yield return new WaitForSeconds(itemDuration);

        // 恢复上限时先扩容，降低上限时先扣除临时生命值。
        if (maxHealthChange < 0)
        {
            stats.AdjustMaxHealth(-maxHealthChange);
        }
        stats.UpdateHealth(-healthChange);
        if (maxHealthChange > 0)
        {
            stats.AdjustMaxHealth(-maxHealthChange);
        }
        if (speedChange != 0f)
        {
            stats.UpdateSpeed(-speedChange);
        }
        if (damageChange != 0)
        {
            stats.UpdateDamage(-damageChange);
        }
    }
}
