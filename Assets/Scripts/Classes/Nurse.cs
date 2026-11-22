using System.Collections;
using UnityEngine;

public class Nurse : Stats{
    private int TartgetHP;
    private int HealStrength = 3;
    private float Duration = 3f;

    private void OnEnable(){
        maxHealth = (maxHealth * 10) / 100;
        KillRec = 60;
    }

    protected override void Passive<T>(T target){
        if (target.CurrentHealth < target.MaxHealth){
            if(TartgetHP == null)TartgetHP = target.CurrentHealth;
            else if(TartgetHP > target.CurrentHealth){
                TartgetHP = target.CurrentHealth;
                CurrentRoutine = null;
            }
            else return;

            CurrentRoutine = StartCoroutine(Heal(target));
        }
    }

    protected override void Ultimate(){
        //WIP
    }

    private IEnumerator Heal<T>(T target) where T : Stats{
        float timer = 0;

        while(timer < Duration){
            target.CurrentHealth += HealStrength;
            TartgetHP = target.CurrentHealth;
            timer += Time.deltaTime;
            yield return null;
        }

        CurrentRoutine = null;
    }

}
