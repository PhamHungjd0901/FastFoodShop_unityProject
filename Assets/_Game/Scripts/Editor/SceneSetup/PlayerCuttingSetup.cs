using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    public static class PlayerCuttingSetup
    {
        [MenuItem("Fast Food Prototype/Cooking/Enable Player Chopping Boards")]
        public static void Install()
        {
            if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop Play first");
            var pi=Object.FindFirstObjectByType<PlayerInteraction>();var carry=pi.GetComponent<KitchenCarry>();
            var player=pi.GetComponent<CookingPlayerAction>();if(!player)player=Undo.AddComponent<CookingPlayerAction>(pi.gameObject);
            Undo.RecordObject(player,"Set player cooking library");player.library=AssetDatabase.LoadAssetAtPath<CookingMotionLibrary>(CookingIntegrationSetup.LibraryPath);EditorUtility.SetDirty(player);
            var boards=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(t=>t.name.StartsWith("Prop_CuttingPlate")&&t.GetComponent<Renderer>()).OrderBy(t=>t.position.x).ToArray();
            for(int i=0;i<boards.Length;i++)
            {
                var t=boards[i];var b=t.GetComponent<Renderer>().bounds;
                var contact=t.Find("Player food contact");if(!contact){contact=new GameObject("Player food contact").transform;Undo.RegisterCreatedObjectUndo(contact.gameObject,"Create player food contact");contact.SetParent(t,false);}
                Undo.RecordObject(contact,"Fit player food contact");contact.position=new Vector3(b.center.x,b.max.y+.008f,b.center.z);
                var site=t.GetComponentInChildren<KitchenWorkPoint>();
                if(!site)
                {
                    var go=new GameObject("Player cutting stance");Undo.RegisterCreatedObjectUndo(go,"Create chopping stance");go.transform.SetParent(t,false);go.transform.position=contact.position;site=go.AddComponent<KitchenWorkPoint>();
                    var forward=t.parent.forward;forward.y=0;go.transform.rotation=Quaternion.LookRotation(forward);
                    site.SetStandPosition(contact.position-forward*.55f);
                }
                var station=t.GetComponent<KitchenAppliance>();if(!station)station=Undo.AddComponent<KitchenAppliance>(t.gameObject);
                Undo.RecordObject(station,"Enable player chopping interaction");station.process=KitchenProcess.Cut;station.carry=carry;station.workPoint=contact;station.duration=3;station.stationName="Thớt sơ chế "+(i+1);
                var id=t.GetComponent<PersistIdentity>();if(!id)id=Undo.AddComponent<PersistIdentity>(t.gameObject);Undo.RecordObject(id,"Persist chopping board");if(string.IsNullOrEmpty(id.id))id.id="kitchen/chopping-board/"+i;
                EditorUtility.SetDirty(station);EditorUtility.SetDirty(id);
            }
            EditorSceneManager.MarkSceneDirty(pi.gameObject.scene);EditorSceneManager.SaveScene(pi.gameObject.scene);AssetDatabase.SaveAssets();
            Debug.Log("Player can place, chop, pause/resume and collect raw vegetables at "+boards.Length+" physical boards.");
        }
    }
}
