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
        void Awake() { interaction = GetComponent<PlayerInteraction>(); player = GetComponent<FPSController>(); }
        void LateUpdate()
        {
            CurrentHint = null;
            var cutting=GetComponent<CookingPlayerAction>();
            if(cutting&&cutting.IsWorking&&!cutting.IsPaused){CurrentHint=GameBindings.FormatHint(cutting.Station.Prompt);return;}
            if (!player || !player.enabled || !player.CanControl || Cursor.lockState != CursorLockMode.Locked ||
                ControlsMenu.BlocksGameplay || StaffTaskUI.IsModal || BuildMenuUI.IsOpenNow ||
                interaction.computer && interaction.computer.IsVisible || interaction.placement && interaction.placement.IsPlacing) return;
            if (BicycleRide.Active && (BicycleRide.Active.IsRiding || BicycleRide.Active.IsNear)) return;
            var third = GetComponent<IUHThirdPerson>();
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
        }
        void OnGUI()
        {
            if (string.IsNullOrEmpty(CurrentHint)) return;
            if (style == null) style = new GUIStyle(GUI.skin.box) { fontSize = 17, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            float width = Mathf.Min(760, Screen.width - 36);
            GUI.Box(new Rect((Screen.width - width) * .5f, Screen.height - 72, width, 48), CurrentHint, style);
        }
    }
}
