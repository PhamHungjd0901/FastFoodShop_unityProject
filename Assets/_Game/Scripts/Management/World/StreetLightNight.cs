using UnityEngine;
namespace FastFoodPrototype
{
    // Turns the street lights on from dusk to dawn of the shop's clock: point lights plus glowing lamp heads.
    public sealed class StreetLightNight : MonoBehaviour
    {
        public Light[] lights;
        public Renderer[] lamps;          // the lamp-head part of each street light
        public Material[] dayLamps;       // each lamp's own daytime material, same order as lamps
        public Material nightLamp;
        public int onHour = 18, offHour = 6;

        ShopDay day; bool? lit; float next;

        void Start() => day = FindFirstObjectByType<ShopDay>();

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + .5f;
            int hour = day ? day.Hour : 12;
            bool night = hour >= onHour || hour < offHour;
            if (lit == night) return;
            lit = night;
            foreach (var l in lights) if (l) l.enabled = night;
            for (int i = 0; i < lamps.Length; i++) if (lamps[i]) lamps[i].sharedMaterial = night ? nightLamp : dayLamps[i];
        }
    }
}
