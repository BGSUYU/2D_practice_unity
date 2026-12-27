using UnityEngine;

[CreateAssetMenu(fileName = "New Actor", menuName = "Dialogue/Actor")]
public class ActorSOs : ScriptableObject
{
    public string actorName;
    public Sprite portrait;
}
