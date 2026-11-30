using UnityEngine;
using UnityEngine.InputSystem;

namespace FastFoodPrototype
{
    public sealed class CameraModeManager : MonoBehaviour
    {
        public Camera fpsCamera;
        public Camera buildCamera;
        public FPSController playerController;
        public Renderer[] hideInOverview;
        public PurchasingComputer computer;
        public GridPlacement placement;
        public bool IsBuildMode { get; private set; }

        private void Start() => ApplyMode();
        private void Update()
        {
            if (ControlsMenu.BlocksGameplay) return;
            if(StaffTaskUI.IsModal||BuildMenuUI.IsOpenNow||BuildMenuUI.JustClosed)return;
            if (computer && computer.IsVisible || placement && placement.IsPlacing) return;
            // Shift + Tab mở túi vật liệu xây dựng, không đổi camera.
            if (Keyboard.current != null && GameBindings.Pressed(GameAction.BuildView))
                SetBuildMode(!IsBuildMode);
        }

        public void SetBuildMode(bool value)
        {
            IsBuildMode = value;
            ApplyMode();
        }

        private void ApplyMode()
        {
            fpsCamera.gameObject.SetActive(!IsBuildMode);
            buildCamera.gameObject.SetActive(IsBuildMode);
            playerController.CanControl = !IsBuildMode;
            if (hideInOverview != null)
                foreach (var renderer in hideInOverview) if (renderer) renderer.enabled = !IsBuildMode;
            if (IsBuildMode) playerController.UnlockCursor();
            else playerController.LockCursor();
        }
    }
}
