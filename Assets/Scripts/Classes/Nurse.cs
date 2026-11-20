using UnityEngine;

public class Nurse : ClassFeature{
    public int KillRec {get;} = 60;

    public void Passive<T>(T value) where T : MonoBehaviour, EntityStats{

    }

    public void Ultimate(){
        //WIP
    }
}
