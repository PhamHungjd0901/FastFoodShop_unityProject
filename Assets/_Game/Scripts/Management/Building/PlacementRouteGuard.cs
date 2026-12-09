using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
namespace FastFoodPrototype
{
    public static class PlacementRouteGuard
    {
        static string cacheKey;static bool cacheResult;
        static bool Inside(Bounds box,Vector3 p)=>p.x>box.min.x&&p.x<box.max.x&&p.z>box.min.z&&p.z<box.max.z;
        static bool Segment(Bounds box,Vector3 a,Vector3 b)
        {
            float lo=0,hi=1;var delta=b-a;
            for(int axis=0;axis<2;axis++){float from=axis==0?a.x:a.z,d=axis==0?delta.x:delta.z,min=axis==0?box.min.x:box.min.z,max=axis==0?box.max.x:box.max.z;if(Mathf.Abs(d)<.0001f){if(from<=min||from>=max)return false;continue;}float x=(min-from)/d,y=(max-from)/d;if(x>y){float tmp=x;x=y;y=tmp;}lo=Mathf.Max(lo,x);hi=Mathf.Min(hi,y);if(lo>hi)return false;}return true;
        }
        public static bool Allows(MovableEquipment item,Vector3 position,Quaternion rotation)
        {
            var extra=new List<Vector3>();
            var side=item.GetComponent<SideDishStation>();if(side)
                extra.Add(position+rotation*item.transform.InverseTransformPoint(side.Approach));
            if(item.GetComponent<ExpandableKitchen>())extra.Add(position+rotation*new Vector3(0,0,-1.2f));
            return Allows(item.Footprint(position,rotation),extra,item.transform);
        }
        // Dùng chung cho dời thiết bị và lắp cấu kiện xây nhà: vùng chiếm chỗ không được cắt đường tới quầy, bếp, trạm món phụ, tủ / kệ và kho.
        public static bool Allows(Bounds footprint,List<Vector3> extra=null,Transform ignore=null)
        {
            var day=ShopDay.Current;if(!day||!day.customers.EnsureNavigation())return false;
            var box=footprint;box.Expand(new Vector3(.55f,0,.55f));
            string key=$"{box.center:F2}{box.size:F2}{(ignore?ignore.GetInstanceID():0)}|{day.customers.NavigationVersion}|"+(extra==null?"":string.Join(",",extra.Select(e=>e.ToString("F2"))));
            if(key==cacheKey)return cacheResult;
            cacheResult=Check(day,box,extra,ignore);cacheKey=key;return cacheResult;
        }
        static bool Check(ShopDay day,Bounds box,List<Vector3> extra,Transform ignore)
        {
            var goals=new List<Vector3>(day.customers.queues);
            if(day.tasks){goals.AddRange(day.tasks.lanes.Where(l=>l&&l.gameObject.activeInHierarchy&&!(ignore&&l.transform.IsChildOf(ignore))).Select(l=>l.Approach(BurgerAction.Grill)));goals.Add(new Vector3(3.4f,.15f,25.9f));goals.Add(new Vector3(-6.6f,.15f,29.2f));}
            goals.AddRange(Object.FindObjectsByType<SideDishStation>(FindObjectsSortMode.None).Where(s=>!(ignore&&s.transform.IsChildOf(ignore))).Select(s=>s.Approach));
            if(extra!=null)goals.AddRange(extra);
            var start=day.customers.entrance;List<Vector3> detour=null;
            foreach(var goal in goals)if(!Reach(start,goal,box,true,ref detour))return false;
            // Tủ, kệ bếp, kho sau và bàn nhận hàng: điểm nào đang tới được thì sau khi bố trí vẫn phải tới được, để nhân viên mở tủ và mang hàng qua cửa.
            if(day.tasks)
            {
                var seen=new HashSet<Vector2Int>();
                foreach(var slot in Object.FindObjectsByType<StockSlot>(FindObjectsSortMode.None))
                {
                    if(ignore&&slot.transform.IsChildOf(ignore))continue;var goal=day.tasks.StockApproach(slot);
                    if(!seen.Add(new Vector2Int(Mathf.RoundToInt(goal.x*2),Mathf.RoundToInt(goal.z*2))))continue;
                    if(!Reach(start,goal,box,false,ref detour))return false;
                }
            }
            return true;
        }
        static bool Reach(Vector3 start,Vector3 goal,Bounds box,bool required,ref List<Vector3> detour)
        {
            if(!NavMesh.SamplePosition(goal,out var target,1,NavMesh.AllAreas))return !required;
            var path=new NavMeshPath();if(!NavMesh.CalculatePath(start,target.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)return !required;
            bool hits=false;for(int i=1;i<path.corners.Length;i++)if(Segment(box,path.corners[i-1],path.corners[i])){hits=true;break;}
            if(!hits)return true;
            if(detour==null)detour=Detour(start,box);
            var end=target.position;return detour.Any(p=>Vector3.Distance(p,end)<.85f&&!Segment(box,p,end)&&!NavMesh.Raycast(p,end,out _,NavMesh.AllAreas));
        }
        // Các điểm đi tới được từ cửa khi tránh vùng chiếm chỗ; tính một lần cho mỗi lần kiểm tra.
        static List<Vector3> Detour(Vector3 start,Bounds block)
        {
            const float grid=.5f;var queue=new Queue<Vector2Int>();var visited=new HashSet<Vector2Int>();var positions=new Dictionary<Vector2Int,Vector3>();
            var first=new Vector2Int(Mathf.RoundToInt(start.x/grid),Mathf.RoundToInt(start.z/grid));queue.Enqueue(first);visited.Add(first);positions[first]=start;int count=0;var reached=new List<Vector3>();
            while(queue.Count>0&&count++<7500)
            {
                var key=queue.Dequeue();var point=positions[key];reached.Add(point);
                foreach(var d in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})
                {
                    var next=key+d;if(visited.Contains(next)||next.x < -42||next.x>26||next.y < -21||next.y>69)continue;visited.Add(next);
                    var wanted=new Vector3(next.x*grid,.15f,next.y*grid);if(!NavMesh.SamplePosition(wanted,out var hit,.36f,NavMesh.AllAreas)||Inside(block,hit.position)||Segment(block,point,hit.position)||NavMesh.Raycast(point,hit.position,out _,NavMesh.AllAreas))continue;
                    positions[next]=hit.position;queue.Enqueue(next);
                }
            }
            return reached;
        }
    }
}
