using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
namespace FastFoodPrototype
{
    public static class PlacementRouteGuard
    {
        static bool Inside(Bounds box,Vector3 p)=>p.x>box.min.x&&p.x<box.max.x&&p.z>box.min.z&&p.z<box.max.z;
        static bool Segment(Bounds box,Vector3 a,Vector3 b)
        {
            float lo=0,hi=1;var delta=b-a;
            for(int axis=0;axis<2;axis++){float from=axis==0?a.x:a.z,d=axis==0?delta.x:delta.z,min=axis==0?box.min.x:box.min.z,max=axis==0?box.max.x:box.max.z;if(Mathf.Abs(d)<.0001f){if(from<=min||from>=max)return false;continue;}float x=(min-from)/d,y=(max-from)/d;if(x>y){float tmp=x;x=y;y=tmp;}lo=Mathf.Max(lo,x);hi=Mathf.Min(hi,y);if(lo>hi)return false;}return true;
        }
        public static bool Allows(MovableEquipment item,Vector3 position,Quaternion rotation)
        {
            var day=ShopDay.Current;if(!day||!day.customers.EnsureNavigation())return false;
            var box=item.Footprint(position,rotation);box.Expand(new Vector3(.55f,0,.55f));
            var goals=new List<Vector3>(day.customers.queues);
            if(day.tasks){goals.AddRange(day.tasks.lanes.Where(l=>l&&l.gameObject.activeInHierarchy&&!l.transform.IsChildOf(item.transform)).Select(l=>l.Approach(BurgerAction.Grill)));goals.Add(new Vector3(3.4f,.15f,25.9f));goals.Add(new Vector3(-6.6f,.15f,29.2f));}
            goals.AddRange(Object.FindObjectsByType<SideDishStation>(FindObjectsSortMode.None).Where(s=>!s.transform.IsChildOf(item.transform)).Select(s=>s.Approach));
            var side=item.GetComponent<SideDishStation>();if(side)goals.Add(position+rotation*side.approachOffset);
            if(item.GetComponent<ExpandableKitchen>())goals.Add(position+rotation*new Vector3(0,0,-1.2f));
            var start=day.customers.entrance;
            foreach(var goal in goals)
            {
                if(!NavMesh.SamplePosition(goal,out var target,1,NavMesh.AllAreas))return false;
                var path=new NavMeshPath();if(!NavMesh.CalculatePath(start,target.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)return false;
                bool hits=false;for(int i=1;i<path.corners.Length;i++)if(Segment(box,path.corners[i-1],path.corners[i])){hits=true;break;}
                if(hits&&!Alternative(start,target.position,box))return false;
            }
            return true;
        }
        static bool Alternative(Vector3 start,Vector3 end,Bounds block)
        {
            const float grid=.5f;var queue=new Queue<Vector2Int>();var visited=new HashSet<Vector2Int>();var positions=new Dictionary<Vector2Int,Vector3>();
            var first=new Vector2Int(Mathf.RoundToInt(start.x/grid),Mathf.RoundToInt(start.z/grid));queue.Enqueue(first);visited.Add(first);positions[first]=start;int count=0;
            while(queue.Count>0&&count++<7500)
            {
                var key=queue.Dequeue();var point=positions[key];
                if(Vector3.Distance(point,end)<.85f&&!Segment(block,point,end)&&!NavMesh.Raycast(point,end,out _,NavMesh.AllAreas))return true;
                foreach(var d in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})
                {
                    var next=key+d;if(visited.Contains(next)||next.x < -42||next.x>26||next.y < -21||next.y>69)continue;visited.Add(next);
                    var wanted=new Vector3(next.x*grid,.15f,next.y*grid);if(!NavMesh.SamplePosition(wanted,out var hit,.36f,NavMesh.AllAreas)||Inside(block,hit.position)||Segment(block,point,hit.position)||NavMesh.Raycast(point,hit.position,out _,NavMesh.AllAreas))continue;
                    positions[next]=hit.position;queue.Enqueue(next);
                }
            }
            return false;
        }
    }
}
