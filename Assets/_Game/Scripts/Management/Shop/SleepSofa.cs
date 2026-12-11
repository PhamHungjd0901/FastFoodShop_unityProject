using UnityEngine;
using UnityEngine.InputSystem;
namespace FastFoodPrototype
{
    public sealed class SleepSofa : KitchenStation
    {
        public ShopDay day; public PlayerInteraction interaction;
        public Transform liePoint, wakePoint;
        public bool IsNapping {get;private set;}
        public override string Prompt
        {
            get
            {
                string blocked = day.SleepBlockReason();
                if (blocked != null) return blocked;
                var rules = day.GetComponent<GameOutcome>();
                bool missesTarget = rules && !rules.Endless && (!rules.DailyTargetMet || !rules.CanSettleDebt);
                return GameBindings.Label(GameAction.Sleep) + " · " +
                    (missesTarget ? "Kết ca khi chưa đạt mốc · Màn này sẽ chưa qua" : "Ngủ qua đêm · Chốt ngày và lưu game");
            }
        }
        public override void Interact() => day.hud.Notify(Prompt);
        void Update()
        {
            if (ControlsMenu.BlocksGameplay) return;
            var key = Keyboard.current;
            if (interaction.Target == this && key != null && GameBindings.Pressed(GameAction.Sleep) && !IsNapping) StartCoroutine(Nap());
        }
        public System.Collections.IEnumerator Nap()
        {
            string blocked = day.SleepBlockReason();
            if (blocked != null) { day.hud.Notify(blocked); yield break; }
            IsNapping=true;day.sleeping=true;var p=interaction.GetComponent<FPSController>();var cc=p.GetComponent<CharacterController>();p.CanControl=false;cc.enabled=false;
            var cameraRotation=p.cameraTransform.localRotation;var cameraPosition=p.cameraTransform.localPosition;p.transform.position=liePoint.position;p.cameraTransform.localPosition=new Vector3(0,.35f,0);p.cameraTransform.localRotation=Quaternion.Euler(0,0,85);
            yield return new WaitForSecondsRealtime(1.6f);
            p.transform.SetPositionAndRotation(wakePoint.position,wakePoint.rotation);p.cameraTransform.localPosition=cameraPosition;p.cameraTransform.localRotation=cameraRotation;cc.enabled=true;day.sleeping=false;p.CanControl=true;day.Sleep();IsNapping=false;
        }
    }
}
