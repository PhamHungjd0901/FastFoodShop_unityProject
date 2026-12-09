using System;
using System.Linq;
using UnityEngine;
namespace FastFoodPrototype
{
    [Serializable] public sealed class ReputationSave
    {
        public float satisfaction=.7f;
        public int reviews,happy,unhappy;
        public double ratingTotal;
        public bool hasRatingTotal;
    }
    public sealed class CustomerReputation:MonoBehaviour
    {
        public ShopDay day;
        public float satisfaction=.7f;
        public int reviews,happy,unhappy;
        double ratingTotal;
        bool totalsReady;
        public float Cleanliness
        {
            get
            {
                var spots=day&&day.tasks?day.tasks.cleaning.Where(s=>s&&s.gameObject.activeInHierarchy).ToArray():new CleaningSpot[0];
                return spots.Length==0?1:Mathf.Clamp01(1-spots.Average(s=>s.dirt));
            }
        }
        public float Appeal=>Mathf.Clamp01(satisfaction*.65f+Cleanliness*.35f);
        public float ArrivalMultiplier=>Mathf.Lerp(.35f,1.8f,Appeal);
        public float NextArrivalSeconds(float baseSeconds)=>UnityEngine.Random.Range(.8f,1.2f)*baseSeconds/ArrivalMultiplier;
        // Fast service gets full marks. Interpolate between the agreed anchors:
        // one third of the waiting budget = 100%, two thirds = 50%, timeout = 0%.
        public static float RatingForWait(float waiting,float budget,bool served=true)
        {
            if(!served)return 0;
            float elapsed=Mathf.Clamp01(waiting/Mathf.Max(.001f,budget));
            return elapsed<=1f/3f?1:Mathf.Clamp01(1.5f*(1-elapsed));
        }
        void EnsureTotal()
        {
            if(totalsReady)return;
            ratingTotal=Mathf.Clamp01(satisfaction)*Mathf.Max(0,reviews);
            totalsReady=true;
        }
        public void Review(float waiting,float budget,float cleanliness,bool served)
        {
            EnsureTotal();
            float rating=RatingForWait(waiting,budget,served);
            ratingTotal+=rating;reviews++;
            satisfaction=Mathf.Clamp01((float)(ratingTotal/reviews));
            if(rating>=.6f)happy++;else unhappy++;
        }
        public ReputationSave Capture()
        {
            EnsureTotal();
            return new ReputationSave{satisfaction=satisfaction,reviews=reviews,happy=happy,unhappy=unhappy,ratingTotal=ratingTotal,hasRatingTotal=true};
        }
        public void Restore(ReputationSave data)
        {
            reviews=Mathf.Max(0,data?.reviews??0);happy=Mathf.Max(0,data?.happy??0);unhappy=Mathf.Max(0,data?.unhappy??0);
            satisfaction=Mathf.Clamp01(data?.satisfaction??.7f);
            // Older saves only stored a smoothed score, so retain that score as
            // the historical baseline; every new visit has equal weight from now on.
            ratingTotal=data!=null&&data.hasRatingTotal?Math.Max(0,Math.Min(reviews,data.ratingTotal)):satisfaction*reviews;
            if(reviews>0)satisfaction=(float)(ratingTotal/reviews);
            totalsReady=true;
        }
    }
}
