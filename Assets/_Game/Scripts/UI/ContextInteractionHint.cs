using UnityEngine;

namespace FastFoodPrototype
{
    [RequireComponent(typeof(PlayerInteraction))]
    public sealed class ContextInteractionHint : MonoBehaviour
    {
        PlayerInteraction interaction;
        FPSController player;
        GUIStyle style;
        public string CurrentHint { get; private set; }
        public string CurrentFeedback { get; private set; }
        public bool FeedbackNeedsSeparateRow => !string.IsNullOrEmpty(CurrentFeedback)&&(string.IsNullOrEmpty(CurrentHint)||!Normalize(CurrentHint).EndsWith(Normalize(CurrentFeedback),System.StringComparison.OrdinalIgnoreCase));
        void Awake() { interaction = GetComponent<PlayerInteraction>(); player = GetComponent<FPSController>(); }
        void LateUpdate()
        {
            CurrentHint = null;
            CurrentFeedback=null;
            if(!player||!player.enabled||ControlsMenu.BlocksGameplay||PlayerInventory.IsOpen||StaffTaskUI.IsModal||BuildMenuUI.IsOpenNow||
                interaction.computer&&interaction.computer.IsVisible||interaction.placement&&interaction.placement.IsPlacing)return;
            var hud=ShopDay.Current?ShopDay.Current.hud:null;
            if(hud)CurrentFeedback=Compact(GameBindings.FormatHint(hud.ActiveFeedback));
            interaction.RefreshTarget();
            var cutting=GetComponent<CookingPlayerAction>();
            if(cutting&&cutting.IsWorking&&!cutting.IsPaused){CurrentHint=cutting.Station?GameBindings.FormatHint(cutting.Station.Prompt):"Đang thao tác · "+GameBindings.Label(GameAction.Cancel)+" để dừng";return;}
            if (!player || !player.enabled || !player.CanControl ||
                ControlsMenu.BlocksGameplay || StaffTaskUI.IsModal || BuildMenuUI.IsOpenNow ||
                interaction.computer && interaction.computer.IsVisible || interaction.placement && interaction.placement.IsPlacing) return;
            if (BicycleRide.Active && (BicycleRide.Active.IsRiding || BicycleRide.Active.IsNear)) return;
            var damage = GetComponent<PunkDamageControls>();
            if (damage && damage.Target)
            {
                CurrentHint = damage.Target.Hint;
                return;
            }
            if (interaction.TrayPlacementHint != null)
            {
                CurrentHint = GameBindings.FormatHint(interaction.TrayPlacementHint.Replace("[E]", "E ·"));
                return;
            }
            var third = GetComponent<IUHThirdPerson>();
            if(interaction.Target is PunkActor||interaction.Target is PoliceCaseInteraction){CurrentHint=GameBindings.FormatHint(interaction.Target.Prompt);return;}
            var stock = interaction.Target is StockSlot slot ? slot.item : interaction.Target is DroppedItem drop ? drop.stock : null;
            var box = stock ? stock.GetComponent<DeliveryPackage>() : null;
            if (box && box.sealedBox)
            {
                CurrentHint = GameBindings.FormatHint(interaction.Target.Prompt.Replace("[E]", "E ·"));
                return;
            }
            if (third && !string.IsNullOrEmpty(third.ContextHint)) { CurrentHint = GameBindings.FormatHint(third.ContextHint); return; }
            if(StaffTaskUI.Current&&StaffTaskUI.Current.Target)
            {
                CurrentHint=GameBindings.Label(GameAction.ContextAction)+" · Nói chuyện với "+StaffTaskUI.Current.Target.displayName;
                return;
            }
            if(NpcChatUI.Current&&NpcChatUI.Current.Target)
            {
                var npc=NpcChatUI.Current.Target;
                CurrentHint=GameBindings.Label(GameAction.ContextAction)+" · Nói chuyện với "+npc.displayName+" ("+npc.kind.ToLower()+")";
                return;
            }
            if (interaction.Target)
            {
                var target = interaction.Target;
                CurrentHint = GameBindings.FormatHint(target.Prompt.Replace("[E]", "E ·").Replace("\n", " · "));
                if (!string.IsNullOrEmpty(target.stationName)) CurrentHint = target.stationName + "   |   " + CurrentHint;
            }
            else if(interaction.placement&&interaction.placement.Target)
                CurrentHint=GameBindings.FormatHint(interaction.placement.Hint.Replace("\n"," · "));
            if(MealService.Current&&MealService.Current.Held==MealKind.Drink)
                CurrentHint=(string.IsNullOrEmpty(CurrentHint)?"":CurrentHint+" · ")+GameBindings.Label(GameAction.Drink)+" uống nước";
            if(string.IsNullOrEmpty(CurrentHint)&&GetComponent<KitchenCarry>()&&!GetComponent<KitchenCarry>().HandsFree)
                CurrentHint=GameBindings.Label(GameAction.StowItem)+" cất vào túi · "+GameBindings.Label(GameAction.Inventory)+" mở túi đồ";
        }
        void OnGUI()
        {
            if (string.IsNullOrEmpty(CurrentHint)) return;
            if (style == null) style = new GUIStyle(GUI.skin.box) { fontSize = 17, alignment = TextAnchor.MiddleCenter, wordWrap = true,richText=false,padding=new RectOffset(14,14,7,7) };
            style.fontSize=Mathf.Clamp(Mathf.RoundToInt(Screen.height/45f),14,19);
            float width = Mathf.Min(760, Screen.width - 36);
            if(!string.IsNullOrEmpty(CurrentHint))GUI.Box(new Rect((Screen.width-width)*.5f,Screen.height-72,width,48),Compact(CurrentHint),style);
        }
        static string Normalize(string text)=>text.Trim().TrimEnd('.','!',' ');
        static string Compact(string text)
        {
            if(string.IsNullOrWhiteSpace(text))return null;text=text.Replace("\n"," · ").Trim();
            return text.Length>170?text.Substring(0,167)+"…":text;
        }
    }
}
