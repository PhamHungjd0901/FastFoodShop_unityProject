using System;
using System.Linq;
using UnityEngine;
namespace FastFoodPrototype
{
    [Serializable] public sealed class ReputationSave {public float satisfaction=.7f;public int reviews,happy,unhappy;}
    public sealed class CustomerReputation:MonoBehaviour
    {
        public ShopDay day;
        public float satisfaction=.7f;
        public int reviews,happy,unhappy;
        public float Cleanliness
        {
            get
            {
                var spots=day.tasks?day.tasks.cleaning.Where(s=>s&&s.gameObject.activeInHierarchy).ToArray():new CleaningSpot[0];
                return spots.Length==0?1:Mathf.Clamp01(1-spots.Average(s=>s.dirt));
            }
        }
        public float Appeal=>Mathf.Clamp01(satisfaction*.65f+Cleanliness*.35f);
        public float ArrivalMultiplier=>Mathf.Lerp(.35f,1.8f,Appeal);
        public float NextArrivalSeconds(float baseSeconds)=>UnityEngine.Random.Range(.8f,1.2f)*baseSeconds/ArrivalMultiplier;
        public void Review(float waiting,float budget,float cleanliness,bool served)
        {
            float speed=Mathf.Clamp01(1-waiting/Mathf.Max(1,budget));
            float rating=served?Mathf.Clamp01(.20f+speed*.50f+cleanliness*.30f):Mathf.Clamp01(cleanliness*.12f);
            satisfaction=Mathf.Lerp(satisfaction,rating,reviews<5?.25f:.15f);reviews++;if(rating>=.6f)happy++;else unhappy++;
        }
        public ReputationSave Capture()=>new ReputationSave{satisfaction=satisfaction,reviews=reviews,happy=happy,unhappy=unhappy};
        public void Restore(ReputationSave data){satisfaction=Mathf.Clamp01(data?.satisfaction??.7f);reviews=data?.reviews??0;happy=data?.happy??0;unhappy=data?.unhappy??0;}
    }
}
