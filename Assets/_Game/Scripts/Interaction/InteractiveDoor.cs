using UnityEngine;

namespace FastFoodPrototype
{
    public sealed class InteractiveDoor : KitchenStation
    {
        public Transform leaf;
        public float openAngle = 100;
        public bool IsOpen { get; private set; }
        private Quaternion closed;
        public bool IsFullyOpen => IsOpen && Quaternion.Angle(leaf.localRotation, closed * Quaternion.Euler(0, openAngle, 0)) < 1;
        private void Awake()
        {
            // The kit's legacy Animator otherwise writes the closed pose after our rotation each frame.
            var animator = leaf.GetComponent<Animator>(); if (animator) animator.enabled = false;
            closed = leaf.localRotation;
        }
        public override string Prompt => IsOpen ? "[E] Đóng cửa" : "[E] Mở cửa";
        public override void Interact() => SetOpen(!IsOpen);
        public void SetOpen(bool value) { IsOpen = value; }
        public void SnapOpen(bool value) { IsOpen = value; leaf.localRotation = closed * Quaternion.Euler(0,value?openAngle:0,0); }
        private void Update() { leaf.localRotation = Quaternion.RotateTowards(leaf.localRotation, closed * Quaternion.Euler(0, IsOpen ? openAngle : 0, 0), 180 * Time.deltaTime); }
    }
}
