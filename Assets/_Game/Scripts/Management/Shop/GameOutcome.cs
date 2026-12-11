using System;
using System.Globalization;
using UnityEngine;

namespace FastFoodPrototype
{
    public static class CampaignDays
    {
        public const int Count = 5;
        static readonly int[] Targets = { 500, 10000, 30000, 50000, 60000 };
        static readonly int[] SaleMultipliers = { 1, 8, 16, 24, 45 };
        static readonly string[] Titles = { "Khai trương", "Tiếp hàng", "Giao món", "Vận hành quán", "Trả nợ" };
        static readonly string[] Descriptions =
        {
            "Mở quán, nhận order và phục vụ những khách đầu tiên.",
            "Nhập hàng cho ca bán. Punk có thể ghé đòi bảo kê.",
            "Phục vụ tại bàn và nhận thêm đơn giao tận nơi.",
            "Phân công nhân viên cho bếp, quầy và kho. Đề phòng Punk quay lại.",
            "Hoàn tất ca cuối và chốt khoản nợ của Hân."
        };
        public static bool Contains(int number) => number >= 1 && number <= Count;
        public static int Target(int number) => Targets[Mathf.Clamp(number, 1, Count) - 1];
        public static int SaleMultiplier(int number) => Contains(number) ? SaleMultipliers[number - 1] : 1;
        public static string Title(int number) => Titles[number - 1];
        public static string Description(int number) => Descriptions[number - 1];
        public static string TargetLabel(int number) => number == 1 ? "Lãi sau chi phí" : number == Count ? "Doanh thu trong ngày" : "Số dư cuối ngày";
        public static string Goal(int number) => TargetLabel(number) + " " + GameOutcome.Money(Target(number));
    }

    public enum OutcomeState { None, Won, Lost }

    [Serializable]
    public sealed class OutcomeSave
    {
        public int state, debtStrikes, reputationStrikes;
        public string reason;
        public bool endless;
        public int storyVersion, remainingDebt, totalRepaid, lastRepayment, lastTarget, lastEvaluatedDay;
        public int nightsCleared;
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
        public bool UsesCampaign => gameObject.scene.name == "Restaurant_District1";
        public int DailyTargetFor(int number)=>UsesCampaign?CampaignDays.Target(number):firstDayTarget+Mathf.Max(0,number-1)*dailyTargetIncrease;
        public int DailyTarget=>DailyTargetFor(day.day);
        public float DailyProfit=>day.Profit-day.fixedDailyCost-(day.tasks?day.tasks.TotalDailyWages:0); // dự trù cả phí cố định lẫn lương nhân viên trả lúc cuối ngày
        public bool UsesBalance => UsesCampaign && day.day > 1 && day.day < CampaignDays.Count;
        public bool UsesDailyRevenue => UsesCampaign && day.day == CampaignDays.Count;
        public int EstimatedClosingBalance => Mathf.Max(0, day.shop.Money - day.unpaid - day.fixedDailyCost - (day.tasks ? day.tasks.TotalDailyWages : 0));
        public float CurrentDailyValue => UsesDailyRevenue ? day.revenue : UsesBalance ? EstimatedClosingBalance : DailyProfit;
        public bool DailyTargetMet=>Endless || CurrentDailyValue>=DailyTarget;
        public bool CanSettleDebt => !UsesDailyRevenue || EstimatedClosingBalance >= TargetMoney;
        public int NightsCleared { get; private set; }
        public int LastEvaluatedDay => lastEvaluatedDay;
        public int SaleMultiplier => UsesCampaign && !Endless ? CampaignDays.SaleMultiplier(day.day) : 1;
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
        public string Goal => Endless ? "Chơi tự do" : (UsesDailyRevenue ? "Doanh thu ngày" : UsesBalance ? "Dư cuối ca dự kiến" : "Lãi ngày") +
            $" {Mathf.FloorToInt(CurrentDailyValue):N0}/{DailyTarget:N0}\nNợ còn {Money(RemainingDebt)}" +
            (UsesDailyRevenue ? $" · Dư dự kiến {Money(EstimatedClosingBalance)}/{Money(TargetMoney)}" : "");
        public string Summary => UsesCampaign ? "Bán hàng qua 5 ngày tại Quận 1.\nĐóng quán và ngủ qua đêm để chốt mốc, lưu tiền và đồ đạc."
            : $"Giúp Hân trả {Money(targetMoney)}.\nNgày 1 lãi {Money(firstDayTarget)} · Mỗi ngày tăng {Money(dailyTargetIncrease)}.";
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
            LastTargetMet=(UsesDailyRevenue ? day.revenue : UsesBalance ? day.shop.Money : day.Profit)>=LastTarget;
            LastRepayment = 0;
            if (UsesCampaign && !Endless)
            {
                if (!LastTargetMet)
                {
                    Outcome=OutcomeState.Lost;
                    OutcomeReason=$"Ngày {day.day} chưa đạt mục tiêu {Money(LastTarget)}.";
                    return;
                }
                if (day.day >= CampaignDays.Count)
                {
                    if (day.unpaid > 0 || day.shop.Money < TargetMoney)
                    {
                        Outcome=OutcomeState.Lost;
                        OutcomeReason=$"Đã đạt doanh thu ngày 5. Quỹ còn {Money(day.shop.Money)}, cần {Money(TargetMoney)} để trả hết nợ.";
                        return;
                    }
                    LastRepayment=RemainingDebt;
                    if (LastRepayment>0) day.shop.Spend(LastRepayment);
                    TotalRepaid+=LastRepayment;
                    RemainingDebt=0;
                    Outcome=OutcomeState.Won;
                    OutcomeReason="Hân đã trả hết khoản nợ "+Money(targetMoney)+"!";
                    NightsCleared=CampaignDays.Count;
                    return;
                }
                NightsCleared=Mathf.Max(NightsCleared,day.day);
            }
            else if (!Endless)
            {
            LastRepayment=Math.Min(RemainingDebt,Math.Min(Mathf.FloorToInt(Mathf.Max(0,day.Profit)),Math.Max(0,day.shop.Money-workingCapital)));
            if(LastRepayment>0&&day.shop.Spend(LastRepayment)){RemainingDebt-=LastRepayment;TotalRepaid+=LastRepayment;}
            else LastRepayment=0;
            }
            DebtStrikes = day.unpaid > 0 ? DebtStrikes + 1 : 0;
            ReputationStrikes = reputation.satisfaction < loseSatisfaction ? ReputationStrikes + 1 : 0;
            if (!UsesCampaign && !Endless && RemainingDebt<=0 &&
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
                if(!Endless&&!LastTargetMet)Warning+=$" Chưa đạt lợi nhuận ngày: {Mathf.FloorToInt(day.Profit):N0}/{LastTarget:N0}.";
                return;
            }
            if (!Endless) Outcome = OutcomeState.Lost;
        }

        public OutcomeSave Capture() => new OutcomeSave { state = (int)Outcome, reason = OutcomeReason,
            debtStrikes = DebtStrikes, reputationStrikes = ReputationStrikes, endless = Endless,
            storyVersion=2,remainingDebt=RemainingDebt,totalRepaid=TotalRepaid,lastRepayment=LastRepayment,lastTarget=LastTarget,lastTargetMet=LastTargetMet,lastEvaluatedDay=lastEvaluatedDay,nightsCleared=NightsCleared };

        internal static int ReadNightsCleared(OutcomeSave data)
        {
            if (data == null) return 0;
            if (data.storyVersion >= 2) return Mathf.Clamp(data.nightsCleared, 0, CampaignDays.Count);
            if (data.state == (int)OutcomeState.Won || data.endless) return CampaignDays.Count;
            return data.state == 0 && data.lastTargetMet ? Mathf.Clamp(data.lastEvaluatedDay, 0, CampaignDays.Count) : 0;
        }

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
            NightsCleared=ReadNightsCleared(data);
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
