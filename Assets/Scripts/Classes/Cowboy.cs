using System.Collections;
using UnityEngine;

public class Cowboy : MonoBehaviour, ClassFeature{
    public int KillRec {get;} = 70;
    private float BuffPercent = 0.01f;
    private float CurrentInc = 0f;
    private float Duration = 12f;
    private float BaseFR = 0f;

    private Coroutine CurrentBuff;

    public void Passive<T>(T value) where T : MonoBehaviour, EntityStats{
        if(BaseFR == 0) BaseFR = value.FireRate;

        //Hypothetically if T is the Player Script
        CurrentInc += BuffPercent;
        CurrentBuff = StartCoroutine(Buff(value));
    }

    public void Ultimate(){
        //WIP
    }

    private IEnumerator Buff<T>(T value) where T : MonoBehaviour, EntityStats{
        value.FireRate += CurrentInc * value.FireRate;

        yield return new WaitForSeconds(Duration);

        value.FireRate = BaseFR;
        CurrentBuff = null;
    }
}
