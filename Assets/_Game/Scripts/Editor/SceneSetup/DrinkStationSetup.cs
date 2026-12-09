using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    public static class DrinkStationSetup
    {
        [MenuItem("Fast Food Prototype/Cooking/Bind Drink Interaction To Machine")]
        public static void Install()
        {
            if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop Play first");
            var source=Object.FindObjectsByType<SideDishStation>(FindObjectsSortMode.None).Single(s=>s.kind==MealKind.Drink);
            var machine=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Single(t=>t.name.StartsWith("FFK_DrinkMachine")&&t.GetComponent<Renderer>());
            var station=machine.GetComponent<SideDishStation>();
            if(!station)
            {
                station=Undo.AddComponent<SideDishStation>(machine.gameObject);
                EditorUtility.CopySerialized(source,station);
                station.saveId=source.SaveId;
                Undo.DestroyObjectImmediate(source);
            }
            var identity=machine.GetComponent<PersistIdentity>();
            if(!identity){identity=Undo.AddComponent<PersistIdentity>(machine.gameObject);identity.id="kitchen/drink-machine";}
            var formerTable=Object.FindObjectsByType<PersistIdentity>(FindObjectsSortMode.None).FirstOrDefault(p=>p.id==station.SaveId&&p.transform!=machine);
            if(formerTable)
            {
                var movable=formerTable.GetComponent<MovableEquipment>();
                if(movable){Undo.RecordObject(movable,"Correct prep table label");movable.displayName="Bàn sơ chế / để đồ";EditorUtility.SetDirty(movable);}
                var part=formerTable.GetComponent<DemolitionPart>();
                if(part){Undo.RecordObject(part,"Correct prep table label");part.title="Bàn sơ chế / để đồ";EditorUtility.SetDirty(part);}
            }
            var drain=machine.Find("Drain").GetComponent<Renderer>().bounds;
            var front=machine.forward;front.y=0;front.Normalize();
            var contact=drain.center+front*.14f;contact.y=drain.max.y+.015f;
            var stand=contact+front*.58f;stand.y=.15f;
            var site=station.workSite;
            if(!site)
            {
                var go=new GameObject("Side dish work contact");Undo.RegisterCreatedObjectUndo(go,"Create drink contact");
                site=Undo.AddComponent<KitchenWorkPoint>(go);station.workSite=site;
            }
            Undo.SetTransformParent(site.transform,machine,"Attach drink interaction to actual machine");
            Undo.RecordObject(site.transform,"Align drink contact under spout");
            site.transform.SetPositionAndRotation(contact,Quaternion.LookRotation(-front));
            Undo.RecordObject(site,"Set machine approach");site.SetStandPosition(stand);
            foreach(var visual in new[]{station.cookingVisual,station.readyVisual}.Where(g=>g))
            {
                Undo.SetTransformParent(visual.transform,site.transform,"Attach drink visuals to machine");
                Undo.RecordObject(visual.transform,"Put drink on machine tray");visual.transform.SetPositionAndRotation(contact,Quaternion.LookRotation(-front));
            }
            station.stationName="Máy nước uống";
            EditorUtility.SetDirty(station);EditorUtility.SetDirty(site);EditorUtility.SetDirty(identity);
            EditorSceneManager.MarkSceneDirty(machine.gameObject.scene);EditorSceneManager.SaveScene(machine.gameObject.scene);AssetDatabase.SaveAssets();
            Debug.Log("Drink interaction, cup visuals and NPC approach now follow the physical dispenser. Existing drink save state kept via "+station.SaveId);
        }
    }
}
