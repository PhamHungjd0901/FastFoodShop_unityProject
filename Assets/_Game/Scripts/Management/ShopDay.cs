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
        public bool ready; public bool sleeping; public string lastReport = "Chưa kết ca. Mở quán để đón khách.";
        public string lastSave = "Chưa có bản lưu";
        public bool lastSaveSucceeded = true;
        public Light sun;
        public float Profit => revenue - ingredientCost - fixedExpenses;
        public int Hour => (int)(minutes % 1440) / 60;
        public string Clock => $"NGÀY {day}  ·  {Hour:00}:{(int)minutes % 60:00}";
        void Awake() { Current = this; }
        void Start() { saves.Initialize(); ready = true; SetupSky(); }
        // Bầu trời HDRI (Skybox/Panoramic) tối dần theo giờ; dùng bản sao để không sửa asset vật liệu.
        Material skyInstance; float skyExposure = 1f; Color fogBase;
        static readonly Color SkyNight = new Color(.2f, .25f, .45f), SkyDusk = new Color(.62f, .44f, .34f), SkyDay = new Color(.5f, .5f, .5f);
        void SetupSky()
        {
            var source = RenderSettings.skybox;
            if (!source || !source.HasProperty("_Exposure") || !source.HasProperty("_Tint")) return;
            skyInstance = new Material(source) { name = source.name + " (runtime)" };
            skyExposure = source.GetFloat("_Exposure");
            RenderSettings.skybox = skyInstance;
            fogBase = RenderSettings.fogColor;
        }
        void UpdateSky(float daylight)
        {
            if (!skyInstance) return;
            float light = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(daylight * 1.6f));
            skyInstance.SetFloat("_Exposure", skyExposure * Mathf.Lerp(.06f, 1f, light));
            var tint = daylight < .2f ? Color.Lerp(SkyNight, SkyDusk, daylight / .2f) : Color.Lerp(SkyDusk, SkyDay, Mathf.Clamp01((daylight - .2f) / .3f));
            skyInstance.SetColor("_Tint", tint);
            RenderSettings.fogColor = fogBase * Mathf.Lerp(.12f, 1f, light);
        }
        void OnDestroy() { if (Current == this) Current = null; }
        void Update() { if (ready && !sleeping && Time.timeScale > 0) Advance(Time.deltaTime * gameMinutesPerSecond); UpdateLighting(); }
        void UpdateLighting()
        {
            if(!sun)return;float angle=((float)(minutes%1440)-360)/1440*360;
            float daylight=Mathf.Clamp01(Mathf.Sin(angle*Mathf.Deg2Rad));
            sun.transform.rotation=Quaternion.Euler(angle,-30,0);sun.intensity=daylight*1.3f;
            sun.color=Color.Lerp(new Color(1,.67f,.42f),new Color(1,.96f,.86f),Mathf.Clamp01(daylight*2));
            RenderSettings.ambientIntensity=.2f+daylight*.8f;
            UpdateSky(daylight);
        }
        public void Advance(double amount)
        {
            if (amount <= 0) return;
            // Each interval is measured from 06:00, so the rollover fires once per day even across midnight.
            double remaining = amount;
            while (remaining > 0)
            {
                double toMorning = 1800 - minutes;
                if (remaining < toMorning) { minutes += remaining; break; }
                remaining -= toMorning; minutes = 360; EndDay();
            }
        }
        void EndDay()
        {
            if (placement.IsPlacing) placement.Cancel();
            if(tasks){tasks.ui.Close();tasks.EndDay();}else if(employee)employee.EndShift();
            if(police)police.ResetResponse();
            shop.SetOpen(false); customers.EndService();
            int paid = Math.Min(shop.Money, fixedDailyCost); shop.Spend(paid); unpaid += fixedDailyCost - paid; fixedExpenses += fixedDailyCost;
            lastReport = $"KẾT CA NGÀY {day}\nĐã bán {sales} đơn · Khách bỏ đi {missed}\nDoanh thu ${revenue:N0} · Giá vốn ${ingredientCost:N1}\nChi phí quán ${fixedExpenses:N0} · Lãi/lỗ ${Profit:N1}\nTiền nhập hàng ${purchases:N0} · Mua thiết bị ${equipmentPurchases:N0}" + (unpaid > 0 ? $"\nKhoản chi còn thiếu ${unpaid:N0}" : "");
            day++; revenue = purchases = equipmentPurchases = sales = missed = fixedExpenses = 0; ingredientCost = 0;
            lastSaveSucceeded = saves.Save("Tự lưu lúc 06:00"); hud.Notify(lastSaveSucceeded ? "Đã sang ngày " + day + ". Quán đóng; kiểm tra báo cáo trên PC." : lastSave);
        }
        public bool Sleep()
        {
            if (sleeping || shop.IsOpen || customers.ActiveCount > 0 || placement.IsPlacing || !burger.carry.HandsFree)
            { hud.Notify("Đóng quán, chờ khách rời đi và đặt đồ đang cầm xuống trước khi ngủ."); return false; }
            if (computer.IsVisible) computer.Close();
            sleeping = true; AdvanceToMorning(); sleeping = false;
            hud.Notify(lastSaveSucceeded ? "Đã ngủ tới 06:00 ngày " + day + ". Đã lưu game." : lastSave); return lastSaveSucceeded;
        }
        void AdvanceToMorning() => Advance(1800 - minutes);
        public void RecordPurchase(int ingredients, int equipment) { purchases += ingredients; equipmentPurchases += equipment; }
        public void RecordSale(int price) { shop.Earn(price); revenue += price; sales++; }
    }
}
