using UnityEngine;
namespace FastFoodPrototype
{
    [DefaultExecutionOrder(245)]
    public sealed class CleaningMotion:MonoBehaviour
    {
        public bool IsCleaning {get;private set;}
        CookingPropContact contact;Transform tool;Vector3 point;CleaningKind kind;float elapsed;
        public void Begin(CleaningKind value,Vector3 target)
        {
            kind=value;point=target;elapsed=0;
            var cooking=GetComponent<CookingNpcAnimation>();if(!cooking){var action=GetComponent<CookingPlayerAction>();if(action)action.InitializeAnimation();cooking=GetComponent<CookingNpcAnimation>();}
            contact=cooking?cooking.props:null;if(!contact)return;
            if(tool)Destroy(tool.gameObject);
            tool=new GameObject("Cleaning hand tool").transform;tool.SetParent(transform,false);
            bool floor=kind==CleaningKind.Sweep||kind==CleaningKind.Mop;
            if(floor)Piece(PrimitiveType.Cylinder,new Vector3(.025f,.43f,.025f),new Vector3(0,.43f,0),new Color(.55f,.35f,.17f));
            Piece(PrimitiveType.Cube,floor?new Vector3(.36f,.07f,.16f):new Vector3(.13f,.025f,.11f),Vector3.zero,new Color(.2f,.65f,.7f));
            IsCleaning=true;
        }
        void Piece(PrimitiveType type,Vector3 scale,Vector3 offset,Color color)
        {
            var go=GameObject.CreatePrimitive(type);go.transform.SetParent(tool,false);go.transform.localScale=scale;go.transform.localPosition=offset;Destroy(go.GetComponent<Collider>());go.GetComponent<Renderer>().material.color=color;go.layer=2;
        }
        void LateUpdate()
        {
            if(!IsCleaning||!contact||!tool)return;
            if(!ControlsMenu.BlocksGameplay)elapsed+=Time.deltaTime;
            bool floor=kind==CleaningKind.Sweep||kind==CleaningKind.Mop;
            var right=transform.right;var forward=transform.forward;
            var target=point+right*Mathf.Sin(elapsed*3.5f)*.13f+forward*Mathf.Sin(elapsed*7)*.04f;
            if(floor)
            {
                target.y=transform.position.y+.05f;tool.SetPositionAndRotation(target,Quaternion.LookRotation(forward,Vector3.up)*Quaternion.Euler(-18,0,0));
                contact.HoldGripAtContact(false,tool.TransformPoint(new Vector3(0,.85f,0)));
                contact.HoldGripAtContact(true,tool.TransformPoint(new Vector3(0,.55f,0)));
            }
            else contact.HoldToolAtContact(tool,Quaternion.LookRotation(forward,Vector3.up),Vector3.zero,target);
        }
        public void Stop(){IsCleaning=false;if(tool)tool.gameObject.SetActive(false);}
        void OnDisable()=>Stop();
    }
}
