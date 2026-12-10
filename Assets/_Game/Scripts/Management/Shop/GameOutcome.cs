using System;
using System.Globalization;
using UnityEngine;

namespace FastFoodPrototype
{
    public enum OutcomeState { None, Won, Lost }

    [Serializable]
    public sealed class OutcomeSave
    {
        public int state, debtStrikes, reputationStrikes;
        public string reason;
        public bool endless;
        public int storyVersion, remainingDebt, totalRepaid, lastRepayment, lastTarget, lastEvaluatedDay;
        public bool lastTargetMet;
    }

    public sealed class GameOutcome : MonoBehaviour
    {
        [SerializeField, Min(1)] int targetMoney = 100000;
        [SerializeField, Min(1)] int firstDayTarget = 500, dailyTargetIncrease = 100;
        [SerializeField, Min(0)] int workingCapital = 500;
        [SerializeField, Range(0, 1)] float minSatisfactionToWin = .6f, loseSatisfaction = .2f;
        [SerializeField, Min(1)] int debtDays = 3, lowSatisfactionDays = 2;
        ShopDay day;
        CustomerReputation reputation;
        public int TargetMoney => targetMoney;
        public int DailyTargetFor(int number)=>firstDayTarget+Mathf.Max(0,number-1)*dailyTargetIncrease;
        public int DailyTarget=>DailyTargetFor(day.day);
        public float DailyProfit=>day.Profit-day.fixedDailyCost-(day.tasks?day.tasks.TotalDailyWages:0); // dự trù cả phí cố định lẫn lương nhân viên trả lúc cuối ngày
        public bool DailyTargetMet=>DailyProfit>=DailyTarget;
        public int RemainingDebt {get;private set;}=100000;
        public int TotalRepaid {get;private set;}
        public int LastRepayment {get;private set;}
        public int LastTarget {get;private set;}
        public bool LastTargetMet {get;private set;}
        int lastEvaluatedDay;
        public int DebtStrikes { get; private set; }
        public int ReputationStrikes { get; private set; }
        public OutcomeState Outcome { get; private set; }
        public string OutcomeReason { get; private set; }
        public bool Endless { get; private set; }
        public string Warning { get; private set; }
        public string Goal => $"Lãi ngày {Mathf.FloorToInt(DailyProfit):N0}/{DailyTarget:N0}\nNợ còn {Money(RemainingDebt)}";
        public string Summary => $"Giúp Hân trả {Money(targetMoney)}.\nNgày 1 lãi {Money(firstDayTarget)} · Mỗi ngày tăng {Money(dailyTargetIncrease)}\nTrả hết nợ, không thiếu phí vận hành và hài lòng từ {minSatisfactionToWin:P0} để thắng.";
        public static string Money(int value) => "$" + value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));

        void Awake()
        {
            day = GetComponent<ShopDay>();
            reputation = GetComponent<CustomerReputation>();
            var story=Resources.Load<HanStorySettings>("HanStorySettings");
            if(story){targetMoney=Mathf.Max(1,story.initialDebt);firstDayTarget=Mathf.Max(1,story.firstDayProfitTarget);dailyTargetIncrease=Mathf.Max(0,story.dailyTargetIncrease);workingCapital=Mathf.Max(0,story.retainedWorkingCapital);}
            RemainingDebt=targetMoney;
        }

        public void Evaluate()
        {
            if (Outcome != OutcomeState.None||lastEvaluatedDay==day.day) return;
            lastEvaluatedDay=day.day;
            Warning = "";
            LastTarget=DailyTarget;
            LastTargetMet=day.Profit>=LastTarget;
            LastRepayment=Math.Min(RemainingDebt,Math.Min(Mathf.FloorToInt(Mathf.Max(0,day.Profit)),Math.Max(0,day.shop.Money-workingCapital)));
            if(LastRepayment>0&&day.shop.Spend(LastRepayment)){RemainingDebt-=LastRepayment;TotalRepaid+=LastRepayment;}
            else LastRepayment=0;
            DebtStrikes = day.unpaid > 0 ? DebtStrikes + 1 : 0;
            ReputationStrikes = reputation.satisfaction < loseSatisfaction ? ReputationStrikes + 1 : 0;
            if (!Endless && RemainingDebt<=0 &&
                day.unpaid == 0 && reputation.satisfaction >= minSatisfactionToWin)
            {
                Outcome = OutcomeState.Won;
                OutcomeReason = "Hân đã trả hết khoản nợ "+Money(targetMoney)+"!";
                return;
            }
            if (DebtStrikes >= debtDays) OutcomeReason = "Phá sản";
            else if (ReputationStrikes >= lowSatisfactionDays) OutcomeReason = "Mất uy tín";
            else
            {
                if (DebtStrikes > 0) Warning = $"Cảnh báo: quán đang nợ {Money(day.unpaid)}. Nợ {debtDays} ngày liên tiếp sẽ phá sản (lần {DebtStrikes}/{debtDays}).";
                if (ReputationStrikes > 0) Warning += $" Cảnh báo: hài lòng dưới {loseSatisfaction:P0} (lần {ReputationStrikes}/{lowSatisfactionDays}).";
                if(!LastTargetMet)Warning+=$" Chưa đạt lợi nhuận ngày: {Mathf.FloorToInt(day.Profit):N0}/{LastTarget:N0}. Ngày sau cần cố gắng hơn.";
                return;
            }
            Outcome = OutcomeState.Lost;
        }

        public OutcomeSave Capture() => new OutcomeSave { state = (int)Outcome, reason = OutcomeReason,
            debtStrikes = DebtStrikes, reputationStrikes = ReputationStrikes, endless = Endless,
            storyVersion=1,remainingDebt=RemainingDebt,totalRepaid=TotalRepaid,lastRepayment=LastRepayment,lastTarget=LastTarget,lastTargetMet=LastTargetMet,lastEvaluatedDay=lastEvaluatedDay };

        public void Restore(OutcomeSave data)
        {
            Outcome = (OutcomeState)(data?.state ?? 0);
            OutcomeReason = data?.reason ?? "";
            DebtStrikes = data?.debtStrikes ?? 0;
            ReputationStrikes = data?.reputationStrikes ?? 0;
            Endless = data?.endless ?? false;
            Warning = "";
            RemainingDebt=data!=null&&data.storyVersion>=1?Mathf.Clamp(data.remainingDebt,0,targetMoney):targetMoney;
            TotalRepaid=data!=null&&data.storyVersion>=1?Mathf.Max(0,data.totalRepaid):0;
            LastRepayment=data?.lastRepayment??0;LastTarget=data?.lastTarget??0;LastTargetMet=data?.lastTargetMet??false;
            lastEvaluatedDay=data?.lastEvaluatedDay??0;
        }

        public void ContinueEndless()
        {
            if (Outcome != OutcomeState.Won) return;
            Endless = true;
            Outcome = OutcomeState.None;
            OutcomeReason = "";
        }
    }
}
