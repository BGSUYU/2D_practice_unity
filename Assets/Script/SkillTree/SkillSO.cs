using UnityEngine;

[CreateAssetMenu(fileName = "NewSkill", menuName = "Skill Tree/Skill")]
public class SkillSO : ScriptableObject
{
    public string skillName;
    [Min(1)] public int maxUpgradeCount = 5;
    [Min(1)] public int skillPointCost = 1;
    public Sprite icon;
}