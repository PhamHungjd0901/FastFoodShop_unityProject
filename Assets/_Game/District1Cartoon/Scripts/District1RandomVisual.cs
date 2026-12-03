using UnityEngine;

namespace FastFoodPrototype.District1Cartoon
{
    // District1-only wrapper used as CustomerDirector/TownPedestrians.visualPrefab.
    // Awake runs inside Instantiate, so the chosen character (with its Animator)
    // already exists when the spawner calls GetComponentInChildren<Animator>().
    public sealed class District1RandomVisual : MonoBehaviour
    {
        public GameObject[] variants;
        // Optional: assigned to the chosen character's Animator (hired staff need it; spawners set their own).
        public RuntimeAnimatorController controller;
        public GameObject Chosen { get; private set; }

        void Awake()
        {
            if (Chosen || variants == null || variants.Length == 0) return;
            var prefab = variants[Random.Range(0, variants.Length)];
            if (!prefab) return;
            Chosen = Instantiate(prefab, transform, false);
            Chosen.name = prefab.name;
            Chosen.transform.localPosition = Vector3.zero;
            Chosen.transform.localRotation = Quaternion.identity;
            var animator = Chosen.GetComponent<Animator>();
            if (animator && controller) animator.runtimeAnimatorController = controller;
        }
    }
}
