using UnityEngine;

namespace FastFoodPrototype
{
    public sealed class CookingStation : KitchenStation
    {
        public enum CookingState { Idle, Cooking, Ready }
        public float cookingTime = 5f;
        public string itemName = "Burger";
        public GameObject rawFood;
        public GameObject cookedFood;
        public Renderer statusLight;
        public CookingState State { get; private set; }
        public float Progress => State == CookingState.Ready ? 1f : Mathf.Clamp01(elapsed / cookingTime);
        public int CompletedBatches { get; private set; }
        private float elapsed;

        public override string Prompt => State == CookingState.Cooking
            ? $"Đang chế biến {itemName.ToLower()}... {Mathf.CeilToInt(Mathf.Max(0f, cookingTime - elapsed))} giây"
            : State == CookingState.Ready ? $"[E] Lấy {itemName.ToLower()} đã hoàn thành" : $"[E] Chế biến {itemName.ToLower()} · {cookingTime:0} giây";

        private void Start() => RefreshVisuals();

        public override void Interact()
        {
            if (State == CookingState.Cooking) return;
            if (State == CookingState.Ready)
            {
                State = CookingState.Idle;
                elapsed = 0f;
                CompletedBatches++;
                Debug.Log($"{itemName} đã được lấy. Có thể bắt đầu mẻ mới.", this);
            }
            else
            {
                elapsed = 0f;
                State = CookingState.Cooking;
                Debug.Log($"Bắt đầu chế biến {itemName}...", this);
            }
            RefreshVisuals();
        }

        private void Update()
        {
            if (State != CookingState.Cooking) return;
            elapsed += Time.deltaTime;
            if (elapsed < cookingTime) return;
            State = CookingState.Ready;
            RefreshVisuals();
            Debug.Log($"{itemName} đã hoàn thành!", this);
        }

        private void RefreshVisuals()
        {
            if (rawFood) rawFood.SetActive(State == CookingState.Cooking);
            if (cookedFood) cookedFood.SetActive(State == CookingState.Ready);
            if (statusLight)
                statusLight.material.color = State == CookingState.Cooking ? new Color(1f, 0.42f, 0.08f)
                    : State == CookingState.Ready ? new Color(0.2f, 0.9f, 0.45f) : new Color(0.25f, 0.33f, 0.34f);
        }
    }
}
