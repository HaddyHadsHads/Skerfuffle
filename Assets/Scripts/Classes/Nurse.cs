using System.Collections;
using UnityEngine;

public class Nurse : MonoBehaviour, ClassFeature{
    public int KillRec {get;} = 60;
    private int TartgetHP;
    private int HealStrength = 3;
    private float Duration = 3f;

    private Coroutine CurrentTarget;

    public void Passive<T>(T target) where T : MonoBehaviour, EntityStats{
        if (target.CurrentHealth < target.MaxHealth){
            if(TartgetHP == null)TartgetHP = target.CurrentHealth;
            else if(TartgetHP > target.CurrentHealth){
                TartgetHP = target.CurrentHealth;
                CurrentTarget = null;
            }
            else return;

            CurrentTarget = StartCoroutine(Heal(target));
        }
    }

    public void Ultimate(){
        //WIP
    }

    private IEnumerator Heal<T>(T target) where T : MonoBehaviour, EntityStats{
        float timer = 0f;

        while(timer < Duration){
            target.CurrentHealth += HealStrength;
            TartgetHP = target.CurrentHealth;
            timer += Time.deltaTime;
            yield return null;
        }

        CurrentTarget = null;
    }
}
