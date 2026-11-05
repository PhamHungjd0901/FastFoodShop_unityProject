using UnityEngine;

namespace FastFoodPrototype
{
    public sealed class InteractiveDoor : KitchenStation
    {
        public Transform leaf;
        public float openAngle = 100;
        public bool IsOpen { get; private set; }
        private Quaternion closed;
        private float sign = 1f; // chiều mở hiện tại (+1 = openAngle như cũ, -1 = ngược lại)
        private Quaternion OpenRotation => closed * Quaternion.Euler(0, openAngle * sign, 0);
        public bool IsFullyOpen => IsOpen && Quaternion.Angle(leaf.localRotation, OpenRotation) < 1;
        private void Awake()
        {
            // The kit's legacy Animator otherwise writes the closed pose after our rotation each frame.
            var animator = leaf.GetComponent<Animator>(); if (animator) animator.enabled = false;
            closed = leaf.localRotation;
        }
        public override string Prompt => IsOpen ? "[E] Đóng cửa" : "[E] Mở cửa";
        public override void Interact() => SetOpen(!IsOpen);
        public void SetOpen(bool value) { if (value && !IsOpen && Quaternion.Angle(leaf.localRotation, closed) < 1) sign = 1f; IsOpen = value; }
        public void SnapOpen(bool value) { sign = 1f; IsOpen = value; leaf.localRotation = value ? OpenRotation : closed; }

        /// <summary>Người chơi đẩy cửa: cánh cửa mở về phía xa người đẩy (không quật vào người).</summary>
        public void OpenAwayFrom(Vector3 pusher)
        {
            if (IsOpen) { SetOpen(false); return; }
            var col = leaf.GetComponentInChildren<Collider>();
            Vector3 pivot = leaf.position;
            Vector3 center = col ? col.bounds.center : pivot + leaf.right * 0.45f;
            Vector3 local = Quaternion.Inverse(leaf.rotation) * (center - pivot);
            Quaternion parent = leaf.parent ? leaf.parent.rotation : Quaternion.identity;
            float best = float.MinValue;
            foreach (float s in new[] { 1f, -1f })
            {
                Vector3 c = pivot + parent * closed * Quaternion.Euler(0, openAngle * s, 0) * local - pusher;
                c.y = 0f;
                if (c.sqrMagnitude > best) { best = c.sqrMagnitude; sign = s; }
            }
            IsOpen = true;
        }

        private void Update() { leaf.localRotation = Quaternion.RotateTowards(leaf.localRotation, IsOpen ? OpenRotation : closed, 180 * Time.deltaTime); }
    }
}
