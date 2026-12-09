#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using FastFoodPrototype;
public static class CarryPlateSetup
{
    [MenuItem("Fast Food Prototype/Player/Create Carry Plate")]
    public static void Create()
    {
        const string folder="Assets/_Game/Resources";
        if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/_Game","Resources");
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Styloo/3D Food Asset Pack/Prefabs/plate.prefab");
        if(!source)throw new System.InvalidOperationException("Plate source missing");
        var root=new GameObject("CarryPlate");
        var model=(GameObject)PrefabUtility.InstantiatePrefab(source);model.transform.SetParent(root.transform,false);
        foreach(var collider in model.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(collider);
        var renderers=model.GetComponentsInChildren<Renderer>();
        if(renderers.Length==0)throw new System.InvalidOperationException("Plate has no renderer");
        var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
        model.transform.localScale*=.36f/Mathf.Max(bounds.size.x,bounds.size.z);
        bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
        model.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
        var anchor=new GameObject("FoodAnchor").transform;anchor.SetParent(root.transform,false);anchor.localPosition=new Vector3(0,bounds.max.y,0);
        root.AddComponent<FoodPlate>().anchor=anchor;
        PrefabUtility.SaveAsPrefabAsset(root,folder+"/CarryPlate.prefab");Object.DestroyImmediate(root);AssetDatabase.SaveAssets();
    }
}
#endif
