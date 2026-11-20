using UnityEngine;

public interface ClassFeature{
    int KillRec {get;}

    void Passive<T>(T value) where T : MonoBehaviour, EntityStats;
    void Ultimate(); 
}
