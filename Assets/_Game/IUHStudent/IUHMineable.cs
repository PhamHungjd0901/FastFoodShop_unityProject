using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class IUHMineable : MonoBehaviour
    {
        public int hitsRemaining = 3;
        public void Strike()
        {
            if (--hitsRemaining <= 0) { gameObject.SetActive(false); return; }
            transform.localScale *= .9f;
        }
    }
}
