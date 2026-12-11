using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace FastFoodPrototype
{
    // A polyline along road centre lines with rounded corners; vehicles read position and heading by distance.
    public sealed class RoadPath
    {
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<float> distance = new List<float>();
        public float Length => distance.Count > 0 ? distance[distance.Count - 1] : 0;

        // lane shifts the path to the driver's right (traffic keeps right); radius is the corner size.
        public static RoadPath Build(IList<Vector3> corners, float lane = 0, float radius = 4)
        {
            var path = new RoadPath(); var line = new List<Vector3>();
            foreach (var c in corners) if (line.Count == 0 || (c - line[line.Count - 1]).sqrMagnitude > .0001f) line.Add(c);
            if (line.Count < 2) { if (line.Count == 1) { path.points.Add(line[0]); path.distance.Add(0); } return path; }
            if (Mathf.Abs(lane) > .001f) line = Shift(line, lane);
            path.points.Add(line[0]);
            for (int i = 1; i < line.Count - 1; i++)
            {
                Vector3 a = line[i - 1], b = line[i], c = line[i + 1];
                float r = Mathf.Min(radius, (a - b).magnitude / 2, (c - b).magnitude / 2);
                Vector3 from = b + (a - b).normalized * r, to = b + (c - b).normalized * r;
                for (int s = 0; s <= 8; s++) { float t = s / 8f; path.points.Add(Vector3.Lerp(Vector3.Lerp(from, b, t), Vector3.Lerp(b, to, t), t)); }
            }
            path.points.Add(line[line.Count - 1]);
            float sum = 0; path.distance.Add(0);
            for (int i = 1; i < path.points.Count; i++) { sum += Vector3.Distance(path.points[i - 1], path.points[i]); path.distance.Add(sum); }
            return path;
        }

        static List<Vector3> Shift(List<Vector3> line, float lane)
        {
            var shifted = new List<Vector3>(); Vector3 Right(Vector3 from, Vector3 to) => Vector3.Cross(Vector3.up, (to - from).normalized);
            for (int i = 0; i < line.Count; i++)
            {
                Vector3 before = i > 0 ? Right(line[i - 1], line[i]) : Right(line[0], line[1]), after = i < line.Count - 1 ? Right(line[i], line[i + 1]) : before;
                shifted.Add(line[i] + (before + after) / (1 + Vector3.Dot(before, after)) * lane);
            }
            return shifted;
        }

        public void Sample(float at, out Vector3 position, out Vector3 heading)
        {
            at = Mathf.Clamp(at, 0, Length); int low = 0, high = points.Count - 1;
            while (high - low > 1) { int mid = (low + high) / 2; if (distance[mid] <= at) low = mid; else high = mid; }
            if (high == low) { position = points[low]; heading = Vector3.forward; return; }
            float span = Mathf.Max(distance[high] - distance[low], .0001f);
            position = Vector3.Lerp(points[low], points[high], (at - distance[low]) / span);
            heading = points[high] - points[low]; heading.y = 0; heading = heading.sqrMagnitude < .0001f ? Vector3.forward : heading.normalized;
        }

        // Drives the whole path at speed, easing off over the last few metres.
        public static IEnumerator Drive(Transform car, RoadPath path, float speed, float turnRate = 150)
        {
            float at = 0,actualSpeed=0;var safety=new VehicleSafety(car);
            while (at < path.Length)
            {
                float ease = Mathf.Clamp((path.Length - at) / 4f, .25f, 1);
                safety.Step(path,ref at,ref actualSpeed,speed*ease);
                path.Sample(at, out var position, out var heading);
                car.position = position; car.rotation = Quaternion.RotateTowards(car.rotation, Quaternion.LookRotation(heading), turnRate * Time.deltaTime);
                yield return null;
            }
        }
    }
    // Phanh theo khoảng cách dọc tuyến đường và giữ xe đứng yên tới khi làn trống.
    public sealed class VehicleSafety
    {
        readonly Transform car;readonly Bounds footprint;bool honked;float hornUntil;
        readonly List<Bounds> people = new List<Bounds>();
        readonly bool yieldsToPedestrians;
        public VehicleSafety(Transform vehicle)
        {
            car = vehicle;
            var townBody = car.GetComponent<TownVehicleBody>();
            if (townBody)
            {
                var collider = townBody.Collider;
                var scale = car.lossyScale;
                footprint = new Bounds(Vector3.Scale(collider.center, scale),
                    Vector3.Scale(collider.size, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z))));
                yieldsToPedestrians = true;
                return;
            }
            bool found=false;var bounds=new Bounds();
            foreach(var renderer in car.GetComponentsInChildren<Renderer>(true))
            {
                if(!(renderer is MeshRenderer)&&!(renderer is SkinnedMeshRenderer)||renderer.GetComponent<TMPro.TMP_Text>())continue;
                var local=renderer.localBounds;
                for(int i=0;i<8;i++)
                {
                    var corner=local.center+Vector3.Scale(local.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                    var point=car.InverseTransformPoint(renderer.transform.TransformPoint(corner));if(!found){bounds=new Bounds(point,Vector3.zero);found=true;}else bounds.Encapsulate(point);
                }
            }
            footprint=found?bounds:new Bounds(Vector3.up*.8f,new Vector3(2,1.6f,4));
            if(!car.GetComponent<BoxCollider>()){var collider=car.gameObject.AddComponent<BoxCollider>();collider.center=footprint.center;collider.size=footprint.size;}
        }
        public float Clearance(RoadPath path,float at,float horizon,bool loop=false)
        {
            people.Clear();
            var day = ShopDay.Current;
            var player = day && day.burger ? day.burger.carry : null;
            if (player)
            {
                var controller = player.GetComponent<CharacterController>();
                people.Add(controller && controller.enabled ? controller.bounds :
                    new Bounds(player.transform.position + Vector3.up * .9f, new Vector3(.6f, 1.8f, .6f)));
            }
            if (yieldsToPedestrians)
            {
                float range = horizon + footprint.center.magnitude + footprint.extents.magnitude + 2;
                foreach (var npc in NpcTalkable.All)
                {
                    if (!npc || (npc.transform.position - car.position).sqrMagnitude > range * range ||
                        !npc.GetComponentInParent<TownPedestrians>()) continue;
                    people.Add(new Bounds(npc.transform.position + Vector3.up * .9f, new Vector3(.56f, 1.75f, .56f)));
                }
            }
            if (people.Count == 0) return float.PositiveInfinity;
            float limit=loop?horizon:Mathf.Min(horizon,path.Length-at);
            for(float travel=0;travel<=limit+.001f;travel+=.25f)
            {
                path.Sample(loop?Mathf.Repeat(at+travel,path.Length):at+travel,out var point,out var forward);
                var right = Vector3.Cross(Vector3.up, forward);
                foreach (var body in people)
                {
                    if (body.max.y < point.y + footprint.min.y || body.min.y > point.y + footprint.max.y + .1f) continue;
                    var delta = body.center - point;
                    float radius = Mathf.Max(body.extents.x, body.extents.z);
                    float x = Vector3.Dot(delta, right), z = Vector3.Dot(delta, forward);
                    if (Mathf.Abs(x - footprint.center.x) < footprint.extents.x + radius + .25f &&
                        z >= footprint.min.z - radius && z <= footprint.max.z + radius + 1)
                        return Mathf.Max(0, travel - .25f);
                }
            }
            return float.PositiveInfinity;
        }
        public void Step(RoadPath path,ref float at,ref float speed,float target,bool loop=false,float trafficClearance=float.PositiveInfinity)
        {
            float clearance=Clearance(path,at,Mathf.Max(16,speed*speed/20+6),loop);
            bool blocked=!float.IsPositiveInfinity(clearance);
            clearance=Mathf.Min(clearance,trafficClearance);
            target=Mathf.Min(target,Mathf.Sqrt(20*clearance));if(Time.time<hornUntil)target=0;
            float before=speed;speed=Mathf.MoveTowards(speed,target,(target<speed?10:3)*Time.deltaTime);
            float requested=speed*Time.deltaTime;float movement=Mathf.Min(requested,clearance);if(clearance<requested||clearance<.001f)speed=0;
            at=loop?Mathf.Repeat(at+movement,path.Length):Mathf.Min(path.Length,at+movement);
            if(blocked&&before>.5f&&speed<=.5f&&!honked)
            {honked=true;float duration=RestaurantAudio.Current?RestaurantAudio.Current.PlayCarHornBurst(car.position):0;hornUntil=Time.time+Mathf.Max(1.2f,duration);}
            if(!blocked&&Time.time>hornUntil+.5f)honked=false;
        }
    }
}
