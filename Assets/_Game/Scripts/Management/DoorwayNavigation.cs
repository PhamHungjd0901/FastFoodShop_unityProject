using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace FastFoodPrototype
{
    // Bounds are sufficient for solid furniture. A mesh wall can have a physical opening
    // inside its bounds; preserve that opening instead of sealing it with a solid box.
    public static class DoorwayNavigation
    {
        public static bool AddWallWithOpenings(Collider collider,InteractiveDoor[] doors,List<NavMeshBuildSource> sources)
        {
            if(!(collider is MeshCollider mesh)||mesh.convex)return false;
            var wall=collider.bounds;
            bool alongX=wall.size.x>=wall.size.z;
            if(wall.size.y<2.2f||(alongX?wall.size.z:wall.size.x)>.6f)return false;
            float Axis(Vector3 p)=>alongX?p.x:p.z;
            float Normal(Vector3 p)=>alongX?p.z:p.x;
            var normal=alongX?Vector3.forward:Vector3.right;
            float thickness=alongX?wall.size.z:wall.size.x;
            var openings=new List<Bounds>();
            foreach(var door in doors)
            {
                if(!door||!door.isActiveAndEnabled||!door.TryGetPassage(out var opening))continue;
                if(Axis(opening.center)<=Axis(wall.min)+.15f||Axis(opening.center)>=Axis(wall.max)-.15f||Mathf.Abs(Normal(opening.center)-Normal(wall.center))>thickness*.5f+.2f)continue;
                float width=alongX?opening.size.x:opening.size.z;
                if(width<.65f||width>4||opening.max.y<1.9f)continue;
                bool blocked=false;
                // Query this wall alone, in both directions, so closed door leaves and
                // single-sided triangles cannot be mistaken for a solid wall/opening.
                foreach(float height in new[]{.5f,1.2f,1.85f})
                {
                    var point=opening.center;point.y=opening.min.y+height;
                    if(point.y>=opening.max.y-.05f){blocked=true;break;}
                    float reach=thickness+.5f;
                    if(mesh.Raycast(new Ray(point-normal*reach,normal),out _,reach*2)||mesh.Raycast(new Ray(point+normal*reach,-normal),out _,reach*2)){blocked=true;break;}
                }
                if(!blocked)openings.Add(opening);
            }
            if(openings.Count==0)return false;
            float edge=Axis(wall.min),end=Axis(wall.max);
            foreach(var opening in openings.OrderBy(b=>Axis(b.min)))
            {
                float start=Mathf.Clamp(Axis(opening.min)-.01f,edge,end),stop=Mathf.Clamp(Axis(opening.max)+.01f,start,end);
                Slice(sources,wall,alongX,edge,start,wall.min.y,wall.max.y);
                Slice(sources,wall,alongX,start,stop,Mathf.Min(wall.max.y,opening.max.y+.01f),wall.max.y);
                edge=stop;
            }
            Slice(sources,wall,alongX,edge,end,wall.min.y,wall.max.y);
            return true;
        }
        static void Slice(List<NavMeshBuildSource> sources,Bounds wall,bool alongX,float start,float end,float bottom,float top)
        {
            if(end-start<.001f||top-bottom<.001f)return;
            var center=wall.center;var size=wall.size;
            if(alongX){center.x=(start+end)*.5f;size.x=end-start;}else{center.z=(start+end)*.5f;size.z=end-start;}
            center.y=(bottom+top)*.5f;size.y=top-bottom;
            sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,transform=Matrix4x4.TRS(center,Quaternion.identity,Vector3.one),size=size,area=1});
        }
    }
}
