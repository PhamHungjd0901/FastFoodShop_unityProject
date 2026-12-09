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
    }

    public sealed class GameOutcome : MonoBehaviour
    {
        // Thắng trong 5 ngày. Mục tiêu tính theo tốc độ kiếm tiền thật (đo trong Play mode):
        // vốn đầu $2.500; chỉ để nhân viên tự làm thu ~$30/giờ game (~$480/ngày, lãi ròng ~$250 sau giá vốn, $40 chi phí quán và lương);
        // người chơi tự nướng, giao món và đi giao tận nơi thì lãi ~$600-700/ngày. $5.000 cần lãi ~$500/ngày: phải chăm quán, treo máy thì không đạt.
        [SerializeField, Min(1)] int targetMoney = 5000, deadlineDay = 5;
        [SerializeField, Range(0, 1)] float minSatisfactionToWin = .6f, loseSatisfaction = .2f;
        [SerializeField, Min(1)] int debtDays = 3, lowSatisfactionDays = 2;
        ShopDay day;
        CustomerReputation reputation;
        public int TargetMoney => targetMoney;
        public int DeadlineDay => deadlineDay;
        public int DaysLeft => Mathf.Max(0, deadlineDay - day.day + 1);
        public int DebtStrikes { get; private set; }
        public int ReputationStrikes { get; private set; }
        public OutcomeState Outcome { get; private set; }
        public string OutcomeReason { get; private set; }
        public bool Endless { get; private set; }
        public string Warning { get; private set; }
        public string Goal => $"Mục tiêu {Money(targetMoney)} · còn {DaysLeft} ngày";
        public string Summary => $"Đạt {Money(targetMoney)} trước khi hết ngày {deadlineDay}, hài lòng từ {minSatisfactionToWin:P0} và trả hết nợ.";
        public static string Money(int value) => "$" + value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));

        void Awake()
        {
            day = GetComponent<ShopDay>();
            reputation = GetComponent<CustomerReputation>();
        }

        public void Evaluate()
        {
            if (Outcome != OutcomeState.None) return;
            Warning = "";
            DebtStrikes = day.unpaid > 0 ? DebtStrikes + 1 : 0;
            ReputationStrikes = reputation.satisfaction < loseSatisfaction ? ReputationStrikes + 1 : 0;
            if (!Endless && day.day <= deadlineDay && day.shop.Money >= targetMoney &&
                day.unpaid == 0 && reputation.satisfaction >= minSatisfactionToWin)
            {
                Outcome = OutcomeState.Won;
                OutcomeReason = "Quán thành công";
                return;
            }
            if (DebtStrikes >= debtDays) OutcomeReason = "Phá sản";
            else if (ReputationStrikes >= lowSatisfactionDays) OutcomeReason = "Mất uy tín";
            else if (!Endless && day.day >= deadlineDay) OutcomeReason = $"Hết ngày {deadlineDay} nhưng chưa đạt mục tiêu {Money(targetMoney)}";
            else
            {
                if (DebtStrikes > 0) Warning = $"Cảnh báo: quán đang nợ {Money(day.unpaid)}. Nợ {debtDays} ngày liên tiếp sẽ phá sản (lần {DebtStrikes}/{debtDays}).";
                if (ReputationStrikes > 0) Warning += $" Cảnh báo: hài lòng dưới {loseSatisfaction:P0} (lần {ReputationStrikes}/{lowSatisfactionDays}).";
                return;
            }
            Outcome = OutcomeState.Lost;
        }

        public OutcomeSave Capture() => new OutcomeSave { state = (int)Outcome, reason = OutcomeReason,
            debtStrikes = DebtStrikes, reputationStrikes = ReputationStrikes, endless = Endless };

        public void Restore(OutcomeSave data)
        {
            Outcome = (OutcomeState)(data?.state ?? 0);
            OutcomeReason = data?.reason ?? "";
            DebtStrikes = data?.debtStrikes ?? 0;
            ReputationStrikes = data?.reputationStrikes ?? 0;
            Endless = data?.endless ?? false;
            Warning = "";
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
