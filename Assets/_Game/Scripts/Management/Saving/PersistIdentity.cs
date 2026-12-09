using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class PersistIdentity : MonoBehaviour
    {
        public string id;
        public string productId;
        public bool spawned;
        public static string Id(Component value) => value ? value.GetComponent<PersistIdentity>()?.id ?? "" : "";
        public static void Ensure(GameObject go, string key = null)
        {
            var p = go.GetComponent<PersistIdentity>(); if (!p) p = go.AddComponent<PersistIdentity>();
            if (string.IsNullOrEmpty(p.id)) p.id = key ?? System.Guid.NewGuid().ToString("N");
        }
    }
}
