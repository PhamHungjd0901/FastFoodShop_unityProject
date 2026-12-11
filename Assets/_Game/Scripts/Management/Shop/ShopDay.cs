using System;
using UnityEngine;
namespace FastFoodPrototype
{
    [DefaultExecutionOrder(-200)]
    public sealed class ShopDay : MonoBehaviour
    {
        public static ShopDay Current { get; private set; }
        public ShopManagement shop; public PrototypeHUD hud; public FoodInventory inventory; public SceneSave saves; public CustomerDirector customers;
        public BurgerWorkflow burger; public TruckDelivery delivery; public GridPlacement placement; public PurchasingComputer computer;
        public EmployeeWorker employee; public PoliceResponse police;
        public RestaurantTasks tasks;
        public int day = 1; public double minutes = 360; public float gameMinutesPerSecond = 2;
        public int revenue, purchases, equipmentPurchases, sales, missed, fixedExpenses, unpaid;
        public float ingredientCost; public int fixedDailyCost = 40;
        public int buildPurchases, totalSales, hirePurchases;
        public bool ready; public bool sleeping; public string lastReport = "Chưa kết ca. Mở quán để đón khách.";
        public event Action<int> SalePaid;
        public string lastSave = "Chưa có bản lưu";
        public bool lastSaveSucceeded = true;
        public Light sun;
        public const int SleepFromHour = 18;
        public const int LastOrdersHour = 22;
        const int LastNightMinute = 1439;
        GameOutcome rules;
        public float Profit => revenue - ingredientCost - fixedExpenses;
        public int Hour => (int)(minutes % 1440) / 60;
        public string Clock => $"NGÀY {day}  ·  {Hour:00}:{(int)minutes % 60:00}";
        void Awake() { Current = this; BuildSystem.Ensure(this); SaleMoneyFeedback.Ensure(this); if(gameObject.scene.name=="Restaurant_District1"&&!GetComponent<CityLifeController>())gameObject.AddComponent<CityLifeController>(); }
        void Start() { rules = GetComponent<GameOutcome>(); saves.Initialize(); ready = true; GetComponent<GameMenuUI>()?.Begin(); }
        void OnDestroy() { if (Current == this) Current = null; }
        void Update() { if (ready && !sleeping && Time.timeScale > 0) Advance(Time.deltaTime * gameMinutesPerSecond); UpdateLighting(); }
        void UpdateLighting()
        {
            if(!sun)return;float angle=((float)(minutes%1440)-360)/1440*360;
            float daylight=Mathf.Clamp01(Mathf.Sin(angle*Mathf.Deg2Rad));
            sun.transform.rotation=Quaternion.Euler(angle,-30,0);sun.intensity=daylight*1.3f;
            sun.color=Color.Lerp(new Color(1,.67f,.42f),new Color(1,.96f,.86f),Mathf.Clamp01(daylight*2));
            RenderSettings.ambientIntensity=.2f+daylight*.8f;
        }
        public void Advance(double amount)
        {
            if (amount <= 0) return;
            if (rules && rules.UsesCampaign)
            {
                if (rules.Outcome == OutcomeState.None) minutes = Math.Min(LastNightMinute, minutes + amount);
                return;
            }
            // Each interval is measured from 06:00, so the rollover fires once per day even across midnight.
            double remaining = amount;
            var outcome = GetComponent<GameOutcome>();
            while (remaining > 0 && (!outcome || outcome.Outcome == OutcomeState.None))
            {
                double toMorning = 1800 - minutes;
                if (remaining < toMorning) { minutes += remaining; break; }
                remaining -= toMorning; minutes = 360; EndDay();
            }
        }
        void EndDay()
        {
            var city=GetComponent<CityLifeController>();if(city)city.EndDay();
            if (placement.IsPlacing) placement.Cancel();
            if (BuildSystem.Current) { BuildSystem.Current.menu.Close(); BuildSystem.Current.StopHolding(); }
            if(tasks){tasks.ui.Close();tasks.EndDay();}else if(employee)employee.EndShift();
            if(police)police.ResetResponse();
            shop.SetOpen(false); customers.EndService();
            var outcome = GetComponent<GameOutcome>();
            if (outcome && unpaid > 0)
            {
                int repayment = Math.Min(shop.Money, unpaid);
                shop.Spend(repayment);
                unpaid -= repayment;
            }
            // Lương nhân viên gộp vào cùng khoản chi cố định: thiếu tiền thì cộng vào unpaid như cũ (GameOutcome đếm ngày nợ).
            int wages = tasks ? tasks.TotalDailyWages : 0, owed = fixedDailyCost + wages;
            int paid = Math.Min(shop.Money, owed); shop.Spend(paid); unpaid += owed - paid; fixedExpenses += owed;
            lastReport = $"KẾT CA NGÀY {day}\nĐã bán {sales} đơn · Khách bỏ đi {missed}\nDoanh thu ${revenue:N0} · Giá vốn ${ingredientCost:N1}\nChi phí quán ${fixedExpenses:N0} · Lãi/lỗ ${Profit:N1}\nLương nhân viên ${wages:N0} · Chi phí cố định ${fixedDailyCost:N0}\nTiền nhập hàng ${purchases:N0} · Mua thiết bị ${equipmentPurchases:N0}\nVật liệu xây và mặt bằng ${buildPurchases:N0}" + (hirePurchases > 0 ? $" · Tuyển nhân viên ${hirePurchases:N0}" : "") + (unpaid > 0 ? $"\nKhoản chi còn thiếu ${unpaid:N0}" : "");
            if(city&&city.data.lastPaidDay==day)lastReport+="\nTrong chi phí có phí bảo kê $"+city.data.paidAmount;
            if (outcome)
            {
                int closingBalance = shop.Money;
                outcome.Evaluate();
                string metric = outcome.UsesDailyRevenue ? $"Doanh thu ngày ${revenue:N0}"
                    : outcome.UsesBalance ? $"Số dư cuối ca ${closingBalance:N0}" : $"Lãi cuối ca ${Profit:N0}";
                if (!outcome.Endless) lastReport+=$"\n{metric} / ${outcome.LastTarget:N0} · "+(outcome.LastTargetMet?"ĐẠT":"CHƯA ĐẠT");
                if (outcome.UsesDailyRevenue) lastReport += $"\nQuỹ trước khi trả nợ ${closingBalance:N0} / ${outcome.TargetMoney:N0}";
                lastReport+=$"\nTrả nợ ${outcome.LastRepayment:N0} · Còn nợ ${outcome.RemainingDebt:N0}";
                if (!outcome.Endless) lastReport += "\n" + outcome.Summary;
                if (!string.IsNullOrEmpty(outcome.Warning)) lastReport += "\n" + outcome.Warning;
            }
            if (city) city.RecordBusinessDay(day, Profit, sales + missed);
            bool finished = outcome && outcome.Outcome != OutcomeState.None;
            if (!outcome || !outcome.UsesCampaign || outcome.Outcome != OutcomeState.Lost)
            {
                day++;
                minutes = 360;
                revenue = purchases = equipmentPurchases = buildPurchases = hirePurchases = sales = missed = fixedExpenses = 0;
                ingredientCost = 0;
                if (city && !finished) city.BeginDay(day);
            }
            lastSaveSucceeded = saves.Save(finished ? "Đã lưu kết quả ca" : "Tự lưu sau khi qua đêm", startOfDay: !finished);
            hud.Notify(lastSaveSucceeded && !finished ? "Đã sang ngày " + day + ". Quán đóng; kiểm tra báo cáo trên PC." : lastSave);
            if (outcome && outcome.Outcome != OutcomeState.None) GetComponent<GameMenuUI>().ShowEnd();
            else if (outcome && !string.IsNullOrEmpty(outcome.Warning)) hud.Notify(outcome.Warning);
        }
        public string SleepBlockReason()
        {
            if (rules && rules.Outcome != OutcomeState.None) return "Lượt chơi đã kết thúc.";
            if (sleeping || shop.IsOpen || customers.ActiveCount > 0 || placement.IsPlacing || !burger.carry.HandsFree)
                return "Đóng quán, chờ khách rời đi và đặt đồ đang cầm xuống trước khi ngủ.";
            if (rules && rules.UsesCampaign)
            {
                if (minutes < SleepFromHour * 60) return $"Chờ trời tối ({SleepFromHour}:00) rồi ngủ qua đêm.";
                if (!rules.Endless && minutes < LastOrdersHour * 60 && (!rules.DailyTargetMet || !rules.CanSettleDebt))
                    return "Còn thời gian bán để đạt mục tiêu. " + rules.Goal;
            }
            else if (rules && !rules.Endless && !rules.DailyTargetMet)
                return "Chưa đạt mục tiêu cuối ngày. " + rules.Goal;
            return null;
        }

        public bool Sleep()
        {
            string blocked = SleepBlockReason();
            if (blocked != null) { hud.Notify(blocked); return false; }
            if (computer.IsVisible) computer.Close();
            sleeping = true;
            if (rules && rules.UsesCampaign) EndDay();
            else Advance(1800 - minutes);
            sleeping = false;
            var outcome = GetComponent<GameOutcome>();
            if (outcome && (outcome.Outcome != OutcomeState.None || !string.IsNullOrEmpty(outcome.Warning))) return lastSaveSucceeded;
            hud.Notify(lastSaveSucceeded ? "Đã ngủ tới 06:00 ngày " + day + ". Đã lưu game." : lastSave); return lastSaveSucceeded;
        }
        public void RecordPurchase(int ingredients, int equipment) { purchases += ingredients; equipmentPurchases += equipment; }
        public int RecordSale(int price)
        {
            var outcome = GetComponent<GameOutcome>();
            price *= outcome ? outcome.SaleMultiplier : 1;
            shop.Earn(price); revenue += price; sales++; totalSales++;
            if(price>0)SalePaid?.Invoke(price);
            return price;
        }
    }
}
