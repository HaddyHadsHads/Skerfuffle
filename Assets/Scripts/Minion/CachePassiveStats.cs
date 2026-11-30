
using UnityEngine;

[CreateAssetMenu(
    fileName = "New Cache Passive",
    menuName = "Game/Cache Passive"
)]
public class CachePassiveData : ScriptableObject
{
    [Header("Passive Information")]
    public string passiveName;
    [TextArea(2, 4)]
    public string description;
}
