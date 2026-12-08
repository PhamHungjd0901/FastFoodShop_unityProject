using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class VandalismDebris:MonoBehaviour
    {
        public CleaningSpot spot;
        Material material;
        public static void Create(CleaningSpot spot)
        {
            var root=new GameObject("Punk / Đồ bị phá");root.transform.SetParent(spot.transform,false);
            var p=spot.transform.position;p.y=spot.kind==CleaningKind.Table?1.08f:.15f;root.transform.position=p;
            var debris=root.AddComponent<VandalismDebris>();debris.spot=spot;
            debris.material=new Material(Shader.Find("Universal Render Pipeline/Lit"));debris.material.color=new Color(.55f,.35f,.18f);
            for(int i=0;i<5;i++)
            {
                var part=GameObject.CreatePrimitive(PrimitiveType.Cube);Destroy(part.GetComponent<Collider>());part.transform.SetParent(root.transform,false);
                part.transform.localPosition=new Vector3(Random.Range(-.25f,.25f),.015f,Random.Range(-.2f,.2f));part.transform.localScale=new Vector3(.10f,.025f,.045f);part.transform.localRotation=Quaternion.Euler(0,Random.Range(0,180),Random.Range(-15,15));part.GetComponent<Renderer>().sharedMaterial=debris.material;
            }
        }
        void Update(){if(!spot||!spot.IsDirty)Destroy(gameObject);}
        void OnDestroy(){if(material)Destroy(material);}
    }
}
