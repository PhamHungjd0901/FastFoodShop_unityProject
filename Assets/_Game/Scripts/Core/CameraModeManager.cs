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
            if(StaffTaskUI.IsModal)return;
            if (computer && computer.IsVisible || placement && placement.IsPlacing) return;
            if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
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
