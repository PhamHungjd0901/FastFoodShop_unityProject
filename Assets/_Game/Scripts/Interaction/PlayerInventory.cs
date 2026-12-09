using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FastFoodPrototype
{
    [Serializable] public sealed class InventoryRecord { public string[] stocks, tools; public InventoryMeal[] meals; }
    [Serializable] public sealed class InventoryMeal { public MealKind kind; public float cost; }
    public sealed class PlayerInventory : MonoBehaviour
    {
        public static PlayerInventory Current {get;private set;}
        public static bool IsOpen => Current && Current.open;
        public int capacity = 8;
        public readonly List<StockItem> items = new List<StockItem>();
        readonly List<KitchenStation> tools = new List<KitchenStation>();
        readonly List<InventoryMeal> meals = new List<InventoryMeal>();
        KitchenCarry carry; FPSController player; bool open,oldControl,oldCursor; float oldScale; CursorLockMode oldLock;
        public int Count => items.Count+tools.Count+meals.Count;
        void Awake(){Current=this;carry=GetComponent<KitchenCarry>();player=GetComponent<FPSController>();}
        void Update()
        {
            if(ControlsMenu.IsOpen||CityDialogueUI.IsOpen||IngredientStockUI.BlocksGameplay||BicycleRide.Active||StaffTaskUI.IsModal)return;
            var binding=GameBindings.Snapshot()[GameAction.Inventory];
            if(binding.Pressed(false)){if(open)Close();else Open();return;}
            if(open)
            {
                if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)Close();
                else if(GameBindings.Pressed(GameAction.StowItem))Stow();
                return;
            }
            if(GameBindings.Pressed(GameAction.StowItem))Stow();
        }
        public bool Contains(StockItem item)=>items.Contains(item);
        public bool TryStoreDropped(DroppedItem dropped)
        {
            if(!dropped||!dropped.enabled||!dropped.gameObject.activeInHierarchy)return false;
            if(!dropped.stock&&dropped.meal==MealKind.None)return false;
            if(Count>=capacity){Tell("Túi đồ đã đầy ("+capacity+" ô).");return false;}
            if(dropped.stock)
            {
                var stock=dropped.stock;
                if(items.Contains(stock))return false;
                Store(stock);
                Destroy(dropped);
                Tell("Đã nhặt "+stock.displayName+" và cất vào túi.");
                return true;
            }
            if(dropped.meal==MealKind.None)return false;
            var name=dropped.meal==MealKind.Burger?"burger":dropped.meal==MealKind.Fries?"khoai chiên":"nước uống";
            meals.Add(new InventoryMeal{kind=dropped.meal,cost=dropped.mealCost});
            dropped.gameObject.SetActive(false);
            Destroy(dropped.gameObject);
            Tell("Đã nhặt "+name+" và cất vào túi.");
            return true;
        }
        void Tell(string message)
        {
            if(carry)carry.Tell(message);
            else if(ShopDay.Current&&ShopDay.Current.hud)ShopDay.Current.hud.Notify(message);
        }
        public bool Stow()
        {
            if(Count>=capacity){carry.Tell("Túi đồ đã đầy ("+capacity+" ô).");return false;}
            var action=GetComponent<CookingPlayerAction>();if(action&&action.IsWorking){carry.Tell("Dừng thao tác bếp trước khi cất đồ.");return false;}
            if(carry.Held){var item=carry.Release();Store(item);carry.Tell("Đã cất "+item.displayName+" vào túi.");return true;}
            var third=GetComponent<IUHThirdPerson>();
            if(third&&third.HasHandTool)
            {
                KitchenStation tool=third.equippedFlashlight?(KitchenStation)third.equippedFlashlight:third.equippedPickaxe;
                if(third.equippedFlashlight&&third.equippedFlashlight.IsOn)third.equippedFlashlight.Toggle();
                third.equippedFlashlight=null;third.equippedPickaxe=null;tool.transform.SetParent(transform,true);tool.gameObject.SetActive(false);tools.Add(tool);carry.Tell("Đã cất dụng cụ vào túi.");return true;
            }
            var service=MealService.Current;
            if(service&&service.Held!=MealKind.None){meals.Add(new InventoryMeal{kind=service.Held,cost=service.heldCost});service.StowPlayer();carry.Tell("Đã cất món vào túi.");return true;}
            var flow=carry.PlayerBurger;
            if(flow&&flow.Step==BurgerStep.CompleteHeld)
            {meals.Add(new InventoryMeal{kind=MealKind.Burger,cost=flow.batchCost});flow.StowPrepared();carry.Tell("Đã cất dĩa burger vào túi.");return true;}
            carry.Tell("Cầm nguyên liệu, dụng cụ hoặc món hoàn chỉnh trước khi cất.");return false;
        }
        public void Store(StockItem item){if(!item||items.Contains(item))return;items.Add(item);item.transform.SetParent(transform,true);item.gameObject.SetActive(false);}
        public bool Equip(int index)
        {
            if(!carry.HandsFree){carry.Tell("Tay đang bận. Cất món đang cầm trước.");return false;}
            if(index<0||index>=Count)return false;
            if(index<items.Count){var item=items[index];item.gameObject.SetActive(true);if(!carry.TakeFromAppliance(item))return false;items.RemoveAt(index);}
            else if(index<items.Count+tools.Count)
            {int at=index-items.Count;var tool=tools[at];tool.gameObject.SetActive(true);var third=GetComponent<IUHThirdPerson>();if(tool is IUHFlashlight light)third.Equip(light);else if(tool is IUHPickaxe pick)third.Equip(pick);tools.RemoveAt(at);}
            else
            {
                int at=index-items.Count-tools.Count;var meal=meals[at];
                if(meal.kind==MealKind.Burger){if(carry.burger.Step!=BurgerStep.Empty||carry.burger.EmployeeOwns){carry.Tell("Bàn burger đang có món khác. Hoàn tất món đó trước.");return false;}carry.burger.EquipPrepared(meal.cost);}
                else MealService.Current.EquipPlayer(meal.kind,meal.cost);
                meals.RemoveAt(at);
            }
            Close();return true;
        }
        public void Open()
        {
            if(open||ControlsMenu.IsOpen||CityDialogueUI.IsOpen||IngredientStockUI.IsOpen||StaffTaskUI.IsModal||!player.enabled)return;
            oldControl=player.CanControl;oldLock=Cursor.lockState;oldCursor=Cursor.visible;oldScale=Time.timeScale;
            open=true;player.CanControl=false;Time.timeScale=0;player.UnlockCursor();
        }
        public void Close(){if(!open)return;open=false;Time.timeScale=oldScale;player.CanControl=oldControl;Cursor.lockState=oldLock;Cursor.visible=oldCursor;}
        public InventoryRecord Capture()=>new InventoryRecord{stocks=items.Select(i=>PersistIdentity.Id(i)).ToArray(),tools=tools.Select(ToolKey).ToArray(),meals=meals.ToArray()};
        public void ClearForLoad()
        {
            Close();items.Clear();
            foreach(var tool in tools)if(tool)
            {
                tool.transform.SetParent(null,true);tool.transform.position=transform.position+transform.forward*.8f+Vector3.up*.43f;
                foreach(var t in tool.GetComponentsInChildren<Transform>(true))t.gameObject.layer=0;
                foreach(var c in tool.GetComponentsInChildren<Collider>(true))c.enabled=true;
                tool.gameObject.SetActive(true);
            }
            tools.Clear();meals.Clear();
        }
        public void Restore(InventoryRecord data)
        {
            if(data==null)return;
            foreach(var id in data.stocks??new string[0]){var item=FindObjectsByType<StockItem>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault(s=>PersistIdentity.Id(s)==id);if(item)Store(item);}
            foreach(var path in data.tools??new string[0])
            {
                var tool=FindObjectsByType<KitchenStation>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault(t=>ToolKey(t)==path);
                if(tool)
                {
                    var third=GetComponent<IUHThirdPerson>();
                    if(third.equippedFlashlight==tool){if(third.equippedFlashlight.IsOn)third.equippedFlashlight.Toggle();third.equippedFlashlight=null;}
                    if(third.equippedPickaxe==tool)third.equippedPickaxe=null;
                    tools.Add(tool);tool.gameObject.SetActive(false);
                }
            }
            meals.AddRange(data.meals??new InventoryMeal[0]);
        }
        static string Path(Transform t)=>t.parent?Path(t.parent)+"/"+t.name:t.name;
        static string ToolKey(KitchenStation tool)=>tool.GetType().Name+"/"+tool.name;
        void OnGUI()
        {
            if(!open)return;float width=Mathf.Min(620,Screen.width-30),height=Mathf.Min(580,Screen.height-30);
            var area=new Rect((Screen.width-width)/2,(Screen.height-height)/2,width,height);
            GUILayout.BeginArea(area,GUI.skin.box);GUILayout.Label("TÚI ĐỒ · "+Count+" / "+capacity);
            GUILayout.Label(GameBindings.Label(GameAction.StowItem)+" cất đồ · Chọn món để cầm · "+GameBindings.Label(GameAction.Inventory)+" đóng");
            if(GUILayout.Button("Cất đồ đang cầm",GUILayout.Height(34)))Stow();
            int selected=-1;
            var labels=items.Select(i=>i.Status).Concat(tools.Select(t=>t is IUHFlashlight?"Đèn pin":"Cuốc")).Concat(meals.Select(m=>m.kind==MealKind.Burger?"Dĩa burger":m.kind==MealKind.Fries?"Khoai chiên":"Nước uống")).ToArray();
            for(int i=0;i<labels.Length;i++)if(GUILayout.Button((i+1)+". "+labels[i],GUILayout.Height(34)))selected=i;
            if(Count==0)GUILayout.Label("Túi đang trống.");if(GUILayout.Button("Đóng",GUILayout.Height(32)))Close();GUILayout.EndArea();
            if(selected>=0)Equip(selected);
        }
        void OnDisable(){Close();if(Current==this)Current=null;}
    }
}
