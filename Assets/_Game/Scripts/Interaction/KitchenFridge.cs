using UnityEngine;

namespace FastFoodPrototype
{
    public sealed class KitchenFridge : KitchenStation
    {
        public Transform[] doors;
        public float[] angles;
        public bool IsOpen { get; private set; }
        private Quaternion[] closed;
        private void Awake() { closed = new Quaternion[doors.Length]; for (int i = 0; i < doors.Length; i++) closed[i] = doors[i].localRotation; }
        public override string Prompt => IsOpen ? "[E] Đóng tủ · Nhìn từng món trong ngăn để lấy" : "[E] Mở tủ · Thực phẩm được xếp trong từng ngăn";
        public override void Interact() => SetOpen(!IsOpen);
        public void SetOpen(bool value) => SetOpen(value, true);
        public void SetOpen(bool value, bool playSound)
        {
            if (IsOpen == value) return;
            IsOpen = value;
            if (playSound && RestaurantAudio.Current) RestaurantAudio.Current.PlayDoor(transform.position);
        }
        private void Update() { for (int i = 0; i < doors.Length; i++) doors[i].localRotation = Quaternion.RotateTowards(doors[i].localRotation, closed[i] * Quaternion.Euler(0, IsOpen ? angles[i] : 0, 0), 150 * Time.deltaTime); }
    }
}
