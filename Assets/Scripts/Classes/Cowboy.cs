using System.Collections;
using UnityEngine;

public class Cowboy : Stats{
    private float BuffPercent = 0.01f;
    private float CurrentInc = 0;
    private float Duration = 12f;
    private float BaseFR = 0;

    private void OnEnable(){
        KillRec = 70;
    }

    protected override void Passive<T>(T value){
        if(BaseFR == 0) BaseFR = PShoot.FireRate;

        CurrentInc += BuffPercent;
        CurrentRoutine = StartCoroutine(Buff(value));
    }

    protected override void Ultimate(){
        //WIP
    }

    private IEnumerator Buff<T>(T value) where T : Stats{
        PShoot.FireRate += CurrentInc * PShoot.FireRate;

        yield return new WaitForSeconds(Duration);

        PShoot.FireRate = BaseFR;
        CurrentRoutine = null;
    }
}
