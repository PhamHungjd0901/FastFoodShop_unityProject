using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace FastFoodPrototype
{
    [Serializable] public sealed class LayoutState
    {
        public string id, product; public bool spawned, active; public Vector3 position; public Quaternion rotation;
        public bool hasScenePose; public Vector3 scenePosition; public Quaternion sceneRotation; public string sceneGeometry;
    }
    [Serializable] public sealed class StockState
    { public string id, product, owner, employeeId; public bool spawned, active, held, employeeHeld, processed, washed,package,sealedBox,dropped; public int packageIndex,units, visualState; public IngredientKind ingredient; public float cost; public Vector3 position; public Quaternion rotation; }
    [Serializable] public sealed class ApplianceState { public string id,item; public bool ready; public float elapsed; }
    [Serializable] public sealed class DoorState { public string id; public bool open; }
    [Serializable] public sealed class DeliveryState { public bool busy,unloaded,boxed; public float elapsed; public int delivered,completed; public int[] manifest,equipment,pending; public string[] food; }
    [Serializable] public sealed class DaySaveData
    {
        public int version=1; public string scene,report; public int day,money,revenue,purchases,equipmentPurchases,sales,missed,fixedExpenses,unpaid; public double minutes; public float ingredientCost;
        public LayoutState[] layout; public StockState[] stock; public ApplianceState[] appliances; public DoorState[] doors;
        public DeliveryState delivery; public int[] cart; public BurgerStep burgerStep; public float burgerElapsed,batchCost; public int delivered; public bool[] trays; public float[] trayCosts; public Vector3 player; public Quaternion playerRotation;
        public RestaurantTaskSave restaurantTasks;
        public MealSave meals;
        public BuildSave build; public int totalSales,buildPurchases,hirePurchases;
        public BicycleSaveData[] bicycles;
        public int layoutRevision;
        public InventoryRecord inventory;
        public CityLifeSave cityLife;
        public OutcomeSave outcome;
        public int[] menuPrices;
        public string[] storeOwned;
    }
    public sealed class SceneSave : MonoBehaviour
    {
        public ShopDay day; public bool loadOnStart=true; public string pathOverride;
        public bool LoadedOnStart { get; private set; }
        public bool DaySelectionFailed { get; private set; }
        public int sceneLayoutRevision=1;
        public string[] revisedSceneLayoutIds=new string[0];
        readonly Dictionary<string,LayoutState> sceneLayout=new Dictionary<string,LayoutState>();
        public string SavePath => string.IsNullOrEmpty(pathOverride) ? Path.Combine(Application.persistentDataPath,"RestaurantStage4","slot1.json") : pathOverride;
        bool SupportsDays => gameObject.scene.name == "Restaurant_District1";
        static int selectedDay;
        static bool restartSelectedDay;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSelection() { selectedDay = 0; restartSelectedDay = false; }

        public static void SelectDay(int number, bool restart)
        {
            selectedDay = CampaignDays.Contains(number) ? number : 0;
            restartSelectedDay = restart;
        }

        string DayPath(int number, bool start)
        {
            var folder = Path.Combine(Path.GetDirectoryName(SavePath), Path.GetFileNameWithoutExtension(SavePath) + "-days");
            return Path.Combine(folder, $"day-{number}{(start ? "-start" : "")}.json");
        }

        public bool HasDaySave(int number) =>
            SupportsDays && CampaignDays.Contains(number) &&
            (TryRead(DayPath(number, false), number, out _) || HasDayStart(number));

        public bool HasDayStart(int number) => SupportsDays && CampaignDays.Contains(number) &&
            TryRead(DayPath(number, true), number, out _);

        public bool CanSelectDay(int number) => SupportsDays && (number == 1 || HasDaySave(number));
        static T[] All<T>() where T:UnityEngine.Object => FindObjectsByType<T>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        Dictionary<string,PersistIdentity> Map() => All<PersistIdentity>().Where(p=>!string.IsNullOrEmpty(p.id)).GroupBy(p=>p.id).ToDictionary(g=>g.Key,g=>g.First());
        public void Initialize()
        {
            RememberSceneLayout();
            if (SupportsDays && CampaignDays.Contains(selectedDay))
            {
                int number = selectedDay;
                bool restart = restartSelectedDay;
                selectedDay = 0;
                restartSelectedDay = false;
                LoadedOnStart = (!restart && LoadFrom(DayPath(number, false), number, reportError:false)) ||
                    LoadFrom(DayPath(number, true), number, reportError:false);
                if (LoadedOnStart || number == 1)
                {
                    LoadedOnStart = Save("Vào màn ngày " + number, startOfDay: !LoadedOnStart) || LoadedOnStart;
                    return;
                }
                DaySelectionFailed = true;
            }
            if(loadOnStart&&File.Exists(SavePath))LoadedOnStart = Load();
            else day.lastSave=SupportsDays?"Game tự lưu sau khi đóng quán và ngủ qua đêm":"Game tự lưu lúc 06:00";
            if (loadOnStart && CanSaveDay(day.day))
            {
                try
                {
                    if (!LoadedOnStart && !File.Exists(DayPath(day.day, true)))
                        WriteSnapshot(DayPath(day.day, true), JsonUtility.ToJson(Capture(), true));
                    else if (LoadedOnStart && !TryRead(DayPath(day.day, false), day.day, out _))
                        WriteSnapshot(DayPath(day.day, false), JsonUtility.ToJson(Capture(), true));
                }
                catch (Exception e) { Debug.LogWarning("Không tạo được mốc lưu ngày: " + e.Message); }
            }
        }
        void RememberSceneLayout()
        {
            if(sceneLayout.Count>0)return;
            foreach(var p in All<PersistIdentity>().Where(p=>!p.spawned&&!string.IsNullOrEmpty(p.id)&&p.GetComponent<MovableEquipment>()))
                sceneLayout[p.id]=new LayoutState{position=p.transform.position,rotation=p.transform.rotation,sceneGeometry=Geometry(p)};
        }
        static string Geometry(PersistIdentity identity)
        {
            var equipment=identity.GetComponent<MovableEquipment>();
            var parts=identity.GetComponentsInChildren<MeshFilter>(true).Where(m=>m.GetComponentInParent<MovableEquipment>()==equipment&&
                !m.GetComponentInParent<KitchenWorkPoint>()&&!m.GetComponentInParent<StockSlot>());
            var rows=new List<string>();
            foreach(var part in parts)
            {
                var matrix=identity.transform.worldToLocalMatrix*part.transform.localToWorldMatrix;
                var values=new string[16];for(int i=0;i<16;i++)values[i]=matrix[i].ToString("F3",System.Globalization.CultureInfo.InvariantCulture);
                rows.Add(part.name+"/"+(part.sharedMesh?part.sharedMesh.name:"")+":"+string.Join(",",values));
            }
            rows.Sort(StringComparer.Ordinal);
            return Hash128.Compute(string.Join("|",rows)).ToString();
        }
        LayoutState CaptureLayout(PersistIdentity p)
        {
            var state=new LayoutState{id=p.id,product=p.productId,spawned=p.spawned,active=p.gameObject.activeSelf,position=p.transform.position,rotation=p.transform.rotation};
            if(!p.spawned&&!string.IsNullOrEmpty(p.id)&&sceneLayout.TryGetValue(p.id,out var initial))
            {state.hasScenePose=true;state.scenePosition=initial.position;state.sceneRotation=initial.rotation;state.sceneGeometry=initial.sceneGeometry;}
            return state;
        }
        bool UseUpdatedSceneLayout(LayoutState saved,int savedRevision)
        {
            if(saved.spawned||!sceneLayout.TryGetValue(saved.id,out var initial))return false;
            if(!saved.hasScenePose)return savedRevision<sceneLayoutRevision&&revisedSceneLayoutIds.Contains(saved.id);
            return Vector3.Distance(initial.position,saved.scenePosition)>.015f||Quaternion.Angle(initial.rotation,saved.sceneRotation)>.1f||
                !string.IsNullOrEmpty(saved.sceneGeometry)&&initial.sceneGeometry!=saved.sceneGeometry;
        }
        static int Depth(Transform t){int n=0;while(t.parent){n++;t=t.parent;}return n;}
        public void Register(GameObject go,int product)
        {
            PersistIdentity.Ensure(go);var identity=go.GetComponent<PersistIdentity>();identity.spawned=true;identity.productId=day.delivery.catalogue.products[product].id;
            int n=0;foreach(var c in go.GetComponentsInChildren<StockSlot>(true)){PersistIdentity.Ensure(c.gameObject,identity.id+"/slot/"+n++);c.carry=day.burger.carry;}
            n=0;foreach(var c in go.GetComponentsInChildren<KitchenAppliance>(true)){PersistIdentity.Ensure(c.gameObject,identity.id+"/appliance/"+n++);c.carry=day.burger.carry;}
            n=0;foreach(var c in go.GetComponentsInChildren<KitchenFridge>(true))PersistIdentity.Ensure(c.gameObject,identity.id+"/fridge/"+n++);
            var stock=go.GetComponent<StockItem>();if(stock&&!go.GetComponent<DeliveryPackage>()){stock.ingredient=FoodInventory.KindForProduct(product);stock.units=FoodInventory.PackSize(product);stock.portionCost=(float)day.delivery.catalogue.products[product].price/stock.units;}
            var movable=go.GetComponent<MovableEquipment>();if(movable&&!go.GetComponent<DemolitionPart>()){var d=go.AddComponent<DemolitionPart>();d.title=movable.displayName;}
            var kitchen=go.GetComponent<ExpandableKitchen>();if(kitchen)kitchen.RegisterNow();
        }
        public DaySaveData Capture()
        {
            RememberSceneLayout();
            var slots=All<StockSlot>();var appliances=All<KitchenAppliance>();var carry=day.burger.carry;var flow=day.burger;
            var data=new DaySaveData{scene=gameObject.scene.path,day=day.day,minutes=day.minutes,money=day.shop.Money,revenue=day.revenue,purchases=day.purchases,equipmentPurchases=day.equipmentPurchases,sales=day.sales,missed=day.missed,fixedExpenses=day.fixedExpenses,unpaid=day.unpaid,ingredientCost=day.ingredientCost,report=day.lastReport,
                player=carry.transform.position,playerRotation=carry.transform.rotation,burgerStep=flow.Step,burgerElapsed=flow.Elapsed,delivered=flow.DeliveredCount,trays=flow.orderBurgers.Select(g=>g.activeSelf).ToArray(),batchCost=flow.batchCost,trayCosts=flow.orderCosts,delivery=day.delivery.Capture(),cart=day.computer.Cart};
            data.layoutRevision=sceneLayoutRevision;
            data.layout=All<PersistIdentity>().Where(p=>p.GetComponent<MovableEquipment>()||p.GetComponent<DemolitionPart>()||p.GetComponent<PunkDamage>()).Select(CaptureLayout).ToArray();
            data.stock=All<StockItem>().Where(i=>i.GetComponent<PersistIdentity>()).Select(i=>
            {
                var p=i.GetComponent<PersistIdentity>();var slot=slots.FirstOrDefault(s=>s.item==i);
                var employee=All<EmployeeWorker>().FirstOrDefault(e=>e.Held==i);bool staff=employee;
                var package=i.GetComponent<DeliveryPackage>();return new StockState{id=p.id,product=p.productId,spawned=p.spawned,active=i.gameObject.activeSelf,held=carry.Held==i,employeeHeld=staff,employeeId=employee&&employee.GetComponent<StaffMember>()?employee.GetComponent<StaffMember>().id:null,owner=staff?PersistIdentity.Id(employee.Origin):carry.Held==i?PersistIdentity.Id(carry.Origin):PersistIdentity.Id(slot),units=i.units,ingredient=i.ingredient,cost=i.portionCost,processed=i.processed,washed=i.washed,visualState=i.visualState,position=i.transform.position,rotation=i.transform.rotation,package=package,sealedBox=package&&package.sealedBox,packageIndex=package?package.productIndex:0,dropped=i.GetComponent<DroppedItem>()&&i.GetComponent<DroppedItem>().enabled};
            }).ToArray();
            data.appliances=appliances.Select(a=>new ApplianceState{id=PersistIdentity.Id(a),item=PersistIdentity.Id(a.Item),ready=a.Ready,elapsed=a.Elapsed}).ToArray();
            data.doors=All<InteractiveDoor>().Select(d=>new DoorState{id=PersistIdentity.Id(d),open=d.IsOpen}).Concat(All<KitchenFridge>().Select(f=>new DoorState{id=PersistIdentity.Id(f),open=f.IsOpen})).ToArray();
            if(day.tasks)data.restaurantTasks=day.tasks.Capture();
            if(MealService.Current)data.meals=MealService.Current.Capture();
            if(BuildSystem.Current)data.build=BuildSystem.Current.Capture();data.totalSales=day.totalSales;data.buildPurchases=day.buildPurchases;data.hirePurchases=day.hirePurchases;
            data.bicycles=All<BicycleRide>().Select(b=>b.Capture()).ToArray();
            if(PlayerInventory.Current)data.inventory=PlayerInventory.Current.Capture();
            var city=day.GetComponent<CityLifeController>();if(city)data.cityLife=city.Capture();
            data.outcome = GetComponent<GameOutcome>()?.Capture();data.menuPrices=MenuPrices.Capture();data.storeOwned=ComputerStore.Owned.ToArray();
            if(BicycleRide.Active){data.player=BicycleRide.Active.SavedPlayerPosition;data.playerRotation=BicycleRide.Active.transform.rotation;}
            return data;
        }
        bool CanSaveDay(int number)
        {
            var outcome = GetComponent<GameOutcome>();
            return SupportsDays && CampaignDays.Contains(number) && outcome && outcome.NightsCleared >= number - 1 &&
                outcome.Outcome == OutcomeState.None && !outcome.Endless;
        }

        static void WriteSnapshot(string path, string json)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            File.WriteAllText(temp, json);
            if (File.Exists(path))
            {
                try { File.Replace(temp, path, path + ".bak"); }
                catch (PlatformNotSupportedException) { File.Copy(path, path + ".bak", true); File.Copy(temp, path, true); File.Delete(temp); }
            }
            else File.Move(temp, path);
        }

        public bool Save(string reason, bool startOfDay = false)
        {
            try
            {
                string json = JsonUtility.ToJson(Capture(), true);
                if (CanSaveDay(day.day))
                {
                    if (startOfDay || !File.Exists(DayPath(day.day, true)) && day.minutes <= 360)
                        WriteSnapshot(DayPath(day.day, true), json);
                    WriteSnapshot(DayPath(day.day, false), json);
                }
                WriteSnapshot(SavePath, json);
                day.lastSave=reason+" · "+DateTime.Now.ToString("HH:mm:ss");return true;
            }
            catch(Exception e){day.lastSave="Lưu thất bại: "+e.Message;Debug.LogError(day.lastSave);return false;}
        }
        public bool Load() => LoadFrom(SavePath);

        bool TryRead(string path, int expectedDay, out DaySaveData data)
        {
            data = null;
            if(!File.Exists(path))return false;
            try
            {
                data=JsonUtility.FromJson<DaySaveData>(File.ReadAllText(path));
                if(data==null||data.version!=1||data.scene!=gameObject.scene.path||data.layout==null||data.stock==null) return false;
                if (expectedDay > 0 && (data.day != expectedDay || (data.outcome?.state ?? 0) != 0 || (data.outcome?.endless ?? false))) return false;
                if (SupportsDays && (data.outcome?.storyVersion ?? 0) > 0 && (data.outcome?.state ?? 0) == 0 && !(data.outcome?.endless ?? false))
                    return GameOutcome.ReadNightsCleared(data.outcome) >= data.day - 1;
                return expectedDay <= 1 || GameOutcome.ReadNightsCleared(data.outcome) >= expectedDay - 1;
            }
            catch (Exception) { return false; }
        }

        bool LoadFrom(string path, int expectedDay = 0, bool reportError = true)
        {
            RememberSceneLayout();
            if (!TryRead(path, expectedDay, out var data))
            {
                if (reportError && File.Exists(path)) day.lastSave = "Bản lưu này không hợp lệ hoặc chưa qua đêm để mở ngày đó.";
                return false;
            }
            Apply(data);day.lastSave="Đã tải ngày "+day.day+" · "+day.Clock;return true;
        }
        void Apply(DaySaveData data)
        {
            // New starter piles are for a new game. A legacy save must not gain phantom stock with no slot owner.
            var savedStockIds=new HashSet<string>(data.stock.Select(s=>s.id));
            foreach(var stock in All<StockItem>())
            {
                var identity=stock.GetComponent<PersistIdentity>();
                if(identity&&!identity.spawned&&identity.id?.StartsWith("district-kitchen/stock/")==true&&!savedStockIds.Contains(identity.id))stock.gameObject.SetActive(false);
            }
            ComputerStore.RestoreBikes(data.bicycles);
            foreach(var bike in All<BicycleRide>())
            {
                var saved=data.bicycles?.FirstOrDefault(b=>b.id==bike.saveId);
                bike.RestoreParkedPose(saved!=null?saved.position:bike.transform.position,saved!=null?saved.rotation:bike.transform.rotation);
            }
            if(day.tasks){day.tasks.ui.Close();day.tasks.EndDay();}else if(day.employee)day.employee.EndShift();if(day.police)day.police.ResetResponse();
            day.customers.ClearForLoad();if(day.placement.IsPlacing)day.placement.Cancel();if(day.computer.IsVisible)day.computer.Close();
            var carry=day.burger.carry;var cooking=carry.GetComponent<CookingPlayerAction>();if(cooking)cooking.Cancel();if(PlayerInventory.Current)PlayerInventory.Current.ClearForLoad();carry.Release();
            foreach(var item in All<StockItem>().Where(i=>i.GetComponent<PersistIdentity>()&&!i.GetComponent<PersistIdentity>().spawned))item.transform.SetParent(transform,true);
            foreach(var s in All<StockSlot>()){s.item=null;s.reserved=false;}
            foreach(var a in All<KitchenAppliance>())a.Restore(null,false,0);
            foreach(var old in All<PersistIdentity>().Where(p=>p.spawned).ToArray())
            {foreach(var id in old.GetComponentsInChildren<PersistIdentity>(true))id.id="discard/"+Guid.NewGuid().ToString("N");old.gameObject.SetActive(false);Destroy(old.gameObject);}
            var map=Map();
            foreach(var item in data.layout.Where(x=>x.spawned))
            {
                int index=Array.FindIndex(day.delivery.catalogue.products,p=>p.id==item.product);if(index<0){var store=ComputerStore.Rebuild(item.product);if(store)store.GetComponent<PersistIdentity>().id=item.id;continue;}
                var go=Instantiate(day.delivery.catalogue.products[index].equipment.gameObject);Register(go,index);go.GetComponent<PersistIdentity>().id=item.id;
                int n=0;foreach(var slot in go.GetComponentsInChildren<StockSlot>(true))slot.GetComponent<PersistIdentity>().id=item.id+"/slot/"+n++;
                n=0;foreach(var a in go.GetComponentsInChildren<KitchenAppliance>(true))a.GetComponent<PersistIdentity>().id=item.id+"/appliance/"+n++;
                n=0;foreach(var f in go.GetComponentsInChildren<KitchenFridge>(true))f.GetComponent<PersistIdentity>().id=item.id+"/fridge/"+n++;
            }
            map=Map();
            // Parents must be restored before nested movable fixtures. New editor layouts supersede only stale fixture poses.
            foreach(var item in data.layout.OrderBy(x=>map.TryGetValue(x.id,out var p)?Depth(p.transform):int.MaxValue))
                if(map.TryGetValue(item.id,out var p))
                {
                    var pose=UseUpdatedSceneLayout(item,data.layoutRevision)?sceneLayout[item.id]:item;
                    p.transform.SetPositionAndRotation(pose.position,pose.rotation);p.gameObject.SetActive(item.active);
                }
            foreach(var item in data.stock.Where(x=>x.spawned))
            {
                int index=Array.FindIndex(day.delivery.catalogue.products,p=>p.id==item.product);
                if (index < 0)
                {
                    var storeItem = ComputerStore.FindBoxedDecor(item.product);
                    if (item.package && storeItem != null && CargoDelivery.Current)
                        CargoDelivery.Current.CreateStorePackage(storeItem, item.sealedBox).GetComponent<PersistIdentity>().id = item.id;
                    continue;
                }
                var go=item.package?CargoDelivery.Current.Create(index,item.sealedBox).gameObject:Instantiate(day.delivery.catalogue.products[index].ingredient.gameObject);Register(go,index);go.GetComponent<PersistIdentity>().id=item.id;
            }
            map=Map();
            foreach(var state in data.stock)
            {
                if(!map.TryGetValue(state.id,out var p))continue;var item=p.GetComponent<StockItem>();if(!item)continue;
                int previousVisual=item.visualState;
                item.units=state.units;item.ingredient=state.ingredient;item.portionCost=state.cost;item.processed=state.processed;item.washed=state.washed;item.visualState=state.visualState;
                if(state.visualState==0&&previousVisual>0&&item.rawVisual)item.ReplaceVisual(item.rawVisual);
                if(state.visualState>0)item.ReplaceVisual(state.visualState==2?item.cutVisual:item.cookedVisual);
                item.gameObject.SetActive(state.active);
                StockSlot owner=null;if(!string.IsNullOrEmpty(state.owner)&&map.TryGetValue(state.owner,out var host))owner=host.GetComponent<StockSlot>();
                if(state.employeeHeld&&day.employee){var employee=day.tasks?day.tasks.staff.FirstOrDefault(s=>s.id==state.employeeId)?.worker:null;(employee?employee:day.employee).RestoreHeld(item,owner);}
                else if(state.held){if(owner)owner.reserved=true;carry.RestoreHeld(item,owner);}
                else if(owner&&state.active)
                {
                    if(!owner.HasRoomFor(item))owner=All<StockSlot>().Where(s=>!s.reserved&&s.HasRoomFor(item)&&!StockArea.IsWarehouse(s))
                        .OrderByDescending(s=>s.allowedIngredients.Length>0).FirstOrDefault();
                    if(owner)owner.Put(item, !(day.delivery&&day.delivery.IsReceivingSlot(owner)));
                    else {item.transform.SetParent(transform,true);item.transform.SetPositionAndRotation(state.position,state.rotation);}
                }
                else {item.transform.SetParent(transform,true);item.transform.SetPositionAndRotation(state.position,state.rotation);if(state.dropped&&state.active){item.transform.SetParent(null,true);DroppedItem.PreparePhysics(item.gameObject);var marker=item.GetComponent<DroppedItem>();if(!marker)marker=item.gameObject.AddComponent<DroppedItem>();marker.stock=item;marker.enabled=true;}}
            }
            foreach(var state in data.appliances)if(map.TryGetValue(state.id,out var p)&&p.TryGetComponent<KitchenAppliance>(out var appliance))appliance.Restore(!string.IsNullOrEmpty(state.item)&&map.TryGetValue(state.item,out var item)?item.GetComponent<StockItem>():null,state.ready,state.elapsed);
            foreach(var state in data.doors)if(map.TryGetValue(state.id,out var p)){var door=p.GetComponent<InteractiveDoor>();if(door)door.SetOpen(state.open,false);var fridge=p.GetComponent<KitchenFridge>();if(fridge)fridge.SetOpen(state.open,false);}
            day.day=data.day;day.minutes=data.minutes;day.shop.RestoreMoney(data.money);day.shop.SetOpen(false);day.revenue=data.revenue;day.purchases=data.purchases;day.equipmentPurchases=data.equipmentPurchases;day.sales=data.sales;day.missed=data.missed;day.fixedExpenses=data.fixedExpenses;day.unpaid=data.unpaid;day.ingredientCost=data.ingredientCost;day.lastReport=data.report;
            day.burger.Restore(data.burgerStep,data.burgerElapsed,data.delivered,data.trays,data.batchCost,data.trayCosts);day.computer.RestoreCart(data.cart);day.delivery.Restore(data.delivery,map);
            if(day.burger.requireCarriedMeat&&data.burgerStep==BurgerStep.RawHeld&&!carry.Held)
            {
                // Old recipes already charged for this meat. Convert the old carried visual to a real, prepaid portion.
                int beef=Array.FindIndex(day.delivery.catalogue.products,p=>p.ingredient&&p.ingredient.ingredient==IngredientKind.Beef);
                if(beef>=0)
                {
                    var portion=Instantiate(day.delivery.catalogue.products[beef].ingredient.gameObject).GetComponent<StockItem>();
                    Register(portion.gameObject,beef);portion.units=1;portion.portionCost=0;
                    day.burger.Restore(BurgerStep.Empty,0,data.delivered,data.trays,data.batchCost,data.trayCosts);
                    carry.RestoreHeld(portion,null);
                }
            }
            day.totalSales=data.totalSales;day.buildPurchases=data.buildPurchases;day.hirePurchases=data.hirePurchases;if(BuildSystem.Current)BuildSystem.Current.Restore(data.build);
            var cc=carry.GetComponent<CharacterController>();cc.enabled=false;carry.transform.SetPositionAndRotation(data.player,data.playerRotation);cc.enabled=true;
            day.customers.InvalidateNavigation();Physics.SyncTransforms();
            if(day.tasks)day.tasks.Restore(data.restaurantTasks);
            if(MealService.Current)MealService.Current.Restore(data.meals);
            if(PlayerInventory.Current)PlayerInventory.Current.Restore(data.inventory);
            var city=day.GetComponent<CityLifeController>();if(city)city.Restore(data.cityLife);
            GetComponent<GameOutcome>()?.Restore(data.outcome);MenuPrices.Set(data.menuPrices);ComputerStore.RestoreOwned(data.storeOwned);
        }
    }
}
