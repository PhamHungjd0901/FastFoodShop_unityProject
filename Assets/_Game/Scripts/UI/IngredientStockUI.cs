using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FastFoodPrototype
{
    [DefaultExecutionOrder(-200)]
    public sealed class IngredientStockUI : MonoBehaviour
    {
        public static IngredientStockUI Current {get;private set;}
        public static bool IsOpen=>Current&&Current.panel&&Current.panel.activeSelf;
        static int closedFrame=-10;
        public static bool BlocksGameplay=>IsOpen||Time.frameCount<=closedFrame+1;
        FoodInventory inventory;
        GameObject panel;
        TMP_FontAsset font;
        TMP_Text waitingText,footer,warehouseText;
        Image[] icons;
        TMP_Text[] iconLabels;
        TMP_Text[][] cells;
        Image[] rowBackgrounds;
        FPSController player;
        bool oldControl,oldCursor;
        float oldScale,nextRefresh;
        CursorLockMode oldLock;
        static readonly Color ReadyColor=new Color(.66f,.91f,.76f),WarningColor=new Color(1,.78f,.4f),MissingColor=new Color(1,.52f,.48f);
        static readonly float[] Columns={0,.18f,.27f,.36f,.45f,.55f,.63f,1};

        void Awake(){Current=this;inventory=GetComponent<FoodInventory>();}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession(){Current=null;closedFrame=-10;}
        void Update()
        {
            if(IsOpen)
            {
                var binding=GameBindings.Snapshot()[GameAction.StockOverview];
                if(binding.Pressed(false)||(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)){Close();return;}
                if(Time.unscaledTime>=nextRefresh){Refresh();nextRefresh=Time.unscaledTime+.2f;}
                return;
            }
            if(!StaffTaskUI.IsModal&&GameBindings.Pressed(GameAction.StockOverview)){GameBindings.Consume(GameAction.StockOverview);Open();} // đang gõ chat: C là chữ
        }
        public void Open()
        {
            var day=inventory?inventory.day:null;
            if(IsOpen||!day||!day.ready||day.sleeping||ControlsMenu.BlocksGameplay||StaffTaskUI.IsModal||BuildMenuUI.IsOpenNow||
                (day.computer&&day.computer.IsVisible)||(day.placement&&day.placement.IsPlacing)||BicycleRide.Active)return;
            player=day.burger.carry.GetComponent<FPSController>();if(!player||!player.isActiveAndEnabled)return;
            if(!panel)BuildUI();
            oldControl=player.CanControl;oldLock=Cursor.lockState;oldCursor=Cursor.visible;oldScale=Time.timeScale;
            panel.SetActive(true);player.CanControl=false;player.UnlockCursor();Time.timeScale=0;
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
            Refresh();
        }
        public void Close()
        {
            if(!panel||!panel.activeSelf)return;
            panel.SetActive(false);closedFrame=Time.frameCount;Time.timeScale=oldScale;
            if(player)player.CanControl=oldControl;
            Cursor.lockState=oldLock;Cursor.visible=oldCursor;
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
        }
        public void Refresh()
        {
            if(!panel)return;
            var rows=inventory.StockSnapshot();var warehouse=inventory.WarehouseSnapshot();var tasks=inventory.day.tasks;
            warehouseText.text=$"KHO SAU · {warehouse.occupied}/{warehouse.capacity} ô đã dùng · {warehouse.reserved} ô giữ chỗ · {warehouse.Free} ô trống";
            var staff=tasks?tasks.staff.Where(member=>member&&member.WaitingIngredients.Length>0).ToArray():new StaffMember[0];
            for(int i=0;i<rows.Length;i++)
            {
                var row=rows[i];bool needed=staff.Any(member=>member.WaitingIngredients.Contains(row.kind));
                string name=FoodInventory.Name(row.kind);cells[i][0].text="      "+char.ToUpperInvariant(name[0])+name.Substring(1);
                var catalogue=inventory.delivery?inventory.delivery.catalogue:null;
                var product=catalogue?catalogue.products.FirstOrDefault(p=>p!=null&&p.ingredient&&p.ingredient.ingredient==row.kind):null;
                icons[i].sprite=product!=null?product.icon:null;
                icons[i].color=icons[i].sprite?Color.white:new Color(.25f,.47f,.5f);
                iconLabels[i].text=icons[i].sprite?"":char.ToUpperInvariant(name[0]).ToString();
                cells[i][1].text=row.available+" / "+row.kitchen;cells[i][2].text=row.warehouse.ToString();
                cells[i][3].text=row.receiving.ToString();cells[i][4].text=row.other.ToString();cells[i][5].text=row.Total.ToString();
                cells[i][6].text=(needed?"Đang thiếu · ":"")+inventory.StockAdvice(row);
                cells[i][6].color=row.available>0?ReadyColor:row.Total>0?WarningColor:MissingColor;
                rowBackgrounds[i].color=needed?new Color(.28f,.16f,.12f):i%2==0?new Color(.10f,.14f,.18f):new Color(.075f,.105f,.14f);
            }
            var contents=warehouse.goods.Count==0?"Kho sau đang trống.":string.Join(" · ",warehouse.goods.OrderBy(x=>x.Key).Select(x=>x.Key+": "+x.Value));
            waitingText.text=contents+"\n"+(staff.Length==0?"Không có nhân viên đang chờ nguyên liệu.":string.Join("\n",staff.Select(member=>member.displayName+": "+member.IngredientWaitStatus+(member.IsPaused?" (tạm dừng)":""))));
            footer.text=GameBindings.Label(GameAction.StockOverview)+" / Esc / X để đóng · Mua thêm trên PC; giao nhân viên kho tiếp hàng. Có hàng trong bếp, nhân viên tự làm tiếp.";
        }
        RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max,Vector2 offsetMin,Vector2 offsetMax)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);
            rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=offsetMin;rect.offsetMax=offsetMax;return rect;
        }
        TMP_Text Text(string name,Transform parent,string value,float size,TextAlignmentOptions align=TextAlignmentOptions.MidlineLeft)
        {
            var rect=Rect(name,parent,Vector2.zero,Vector2.one,new Vector2(10,3),new Vector2(-10,-3));
            var text=rect.gameObject.AddComponent<TextMeshProUGUI>();text.font=font;text.fontSize=size;text.text=value;
            text.color=new Color(.92f,.95f,1);text.alignment=align;text.raycastTarget=false;text.textWrappingMode=TextWrappingModes.Normal;
            return text;
        }
        void BuildUI()
        {
            var hud=inventory.day.hud;font=inventory.day.tasks?inventory.day.tasks.font:hud&&hud.modeText?hud.modeText.font:TMP_Settings.defaultFontAsset;
            var canvasObject=new GameObject("Ingredient stock overlay",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvasObject.transform.SetParent(transform,false);
            var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=31000;
            var scaler=canvasObject.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,800);scaler.matchWidthOrHeight=1;
            var dim=Rect("Ingredient stock panel",canvasObject.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);panel=dim.gameObject;
            dim.gameObject.AddComponent<Image>().color=new Color(0,0,0,.8f);
            var box=Rect("Window",dim,new Vector2(.035f,.04f),new Vector2(.965f,.96f),Vector2.zero,Vector2.zero);box.gameObject.AddComponent<Image>().color=new Color(.045f,.07f,.10f,.99f);
            var title=Rect("Title",box,new Vector2(0,1),Vector2.one,new Vector2(16,-60),new Vector2(-90,-12));Text("Text",title,"NGUYÊN LIỆU TRONG QUÁN",28);
            var close=Rect("Close",box,Vector2.one,Vector2.one,new Vector2(-65,-56),new Vector2(-18,-16));close.gameObject.AddComponent<Image>().color=new Color(.2f,.28f,.36f);
            var button=close.gameObject.AddComponent<Button>();button.onClick.AddListener(Close);button.navigation=new Navigation{mode=Navigation.Mode.None};Text("X",close,"X",22,TextAlignmentOptions.Center);
            var note=Rect("Stock legend",box,new Vector2(0,1),Vector2.one,new Vector2(16,-108),new Vector2(-16,-62));
            warehouseText=Text("Text",note,"",16);
            var headers=Rect("Columns",box,new Vector2(0,1),Vector2.one,new Vector2(18,-153),new Vector2(-32,-112));
            string[] headings={"NGUYÊN LIỆU","BẾP\nSẵn / tổng","KHO SAU","CHƯA CẤT","NGOÀI KỆ\n/ TÚI","TỔNG","TRẠNG THÁI / CẦN LÀM"};
            for(int c=0;c<headings.Length;c++){var cell=Rect(headings[c],headers,new Vector2(Columns[c],0),new Vector2(Columns[c+1],1),Vector2.zero,Vector2.zero);Text("Text",cell,headings[c],14,c==0||c==6?TextAlignmentOptions.MidlineLeft:TextAlignmentOptions.Center);}
            var scrollRect=Rect("Stock rows",box,Vector2.zero,Vector2.one,new Vector2(18,178),new Vector2(-18,-158));
            var scroll=scrollRect.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=30;
            var viewport=Rect("Viewport",scrollRect,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-12,0));viewport.gameObject.AddComponent<RectMask2D>();viewport.gameObject.AddComponent<Image>().color=new Color(.07f,.10f,.14f);scroll.viewport=viewport;
            var content=Rect("Content",viewport,new Vector2(0,1),Vector2.one,Vector2.zero,Vector2.zero);content.pivot=new Vector2(.5f,1);content.sizeDelta=new Vector2(0,FoodInventory.Ingredients.Length*42);scroll.content=content;
            cells=new TMP_Text[FoodInventory.Ingredients.Length][];rowBackgrounds=new Image[cells.Length];icons=new Image[cells.Length];iconLabels=new TMP_Text[cells.Length];
            for(int i=0;i<cells.Length;i++)
            {
                var row=Rect(FoodInventory.Ingredients[i].ToString(),content,new Vector2(0,1),Vector2.one,new Vector2(0,-(i+1)*42),new Vector2(0,-i*42-2));rowBackgrounds[i]=row.gameObject.AddComponent<Image>();
                cells[i]=new TMP_Text[headings.Length];
                var icon=Rect("Item icon",row,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(8,-13),new Vector2(34,13));
                icons[i]=icon.gameObject.AddComponent<Image>();icons[i].preserveAspect=true;icons[i].raycastTarget=false;
                iconLabels[i]=Text("Initial",icon,"",15,TextAlignmentOptions.Center);iconLabels[i].rectTransform.offsetMin=Vector2.zero;iconLabels[i].rectTransform.offsetMax=Vector2.zero;
                for(int c=0;c<headings.Length;c++){var cell=Rect("Column "+c,row,new Vector2(Columns[c],0),new Vector2(Columns[c+1],1),Vector2.zero,Vector2.zero);cells[i][c]=Text("Text",cell,"",c==6?16:18,c==0||c==6?TextAlignmentOptions.MidlineLeft:TextAlignmentOptions.Center);if(c==5)cells[i][c].fontStyle=FontStyles.Bold;}
            }
            var bar=Rect("Scrollbar",scrollRect,new Vector2(1,0),Vector2.one,new Vector2(-9,0),Vector2.zero);bar.gameObject.AddComponent<Image>().color=new Color(.13f,.18f,.23f);
            var handle=Rect("Handle",bar,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);handle.gameObject.AddComponent<Image>().color=new Color(.42f,.59f,.65f);
            var scrollbar=bar.gameObject.AddComponent<Scrollbar>();scrollbar.handleRect=handle;scrollbar.targetGraphic=handle.GetComponent<Image>();scrollbar.direction=Scrollbar.Direction.BottomToTop;scroll.verticalScrollbar=scrollbar;
            var waitingTitle=Rect("Waiting title",box,Vector2.zero,new Vector2(1,0),new Vector2(18,140),new Vector2(-18,172));Text("Text",waitingTitle,"CHI TIẾT KHO VÀ NHÂN VIÊN ĐANG CHỜ",17);
            var waitingArea=Rect("Waiting staff",box,Vector2.zero,new Vector2(1,0),new Vector2(18,54),new Vector2(-18,140));
            var waitingScroll=waitingArea.gameObject.AddComponent<ScrollRect>();waitingScroll.horizontal=false;waitingScroll.movementType=ScrollRect.MovementType.Clamped;waitingScroll.scrollSensitivity=25;
            var waitingViewport=Rect("Viewport",waitingArea,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);waitingViewport.gameObject.AddComponent<RectMask2D>();waitingViewport.gameObject.AddComponent<Image>().color=new Color(.07f,.10f,.14f);waitingScroll.viewport=waitingViewport;
            waitingText=Text("Staff ingredient needs",waitingViewport,"",18);waitingText.color=WarningColor;
            var textRect=waitingText.rectTransform;textRect.anchorMin=new Vector2(0,1);textRect.anchorMax=Vector2.one;textRect.pivot=new Vector2(.5f,1);textRect.offsetMin=new Vector2(10,0);textRect.offsetMax=new Vector2(-10,0);
            var fit=waitingText.gameObject.AddComponent<ContentSizeFitter>();fit.verticalFit=ContentSizeFitter.FitMode.PreferredSize;waitingScroll.content=textRect;
            var footerRect=Rect("Footer",box,Vector2.zero,new Vector2(1,0),new Vector2(18,8),new Vector2(-18,49));footer=Text("Text",footerRect,"",15);
            panel.SetActive(false);
        }
        void OnDisable(){Close();if(Current==this)Current=null;}
    }
}
