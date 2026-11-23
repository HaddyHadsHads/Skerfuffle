using UnityEngine;

public class HighRoller : Stats{
    private void OnEnable(){
        KillRec = 33;
    }

    protected override void Passive<T>(T target){
        //Needs Point and Cache system working
    }

    protected override void Ultimate(){
        //WIP
    }

    #region Effects
        private void Fragile(){

        }

        private void MagicBullet(){

        }

        private void CritHits(){

        }

        private void KillAura(){

        }
    #endregion
}
