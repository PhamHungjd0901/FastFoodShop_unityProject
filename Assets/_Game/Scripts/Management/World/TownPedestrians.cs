using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace FastFoodPrototype
{
    // People walking the sidewalks of the street grid. Customers arrive on foot from the street and become
    // regular CustomerActors at the shop door, so queues and orders keep using the shop's own navigation.
    public sealed class TownPedestrians : MonoBehaviour
    {
        public CustomerDirector director;
        public GameObject visualPrefab;
        public GameObject[] citizenVisualPrefabs = new GameObject[0];
        public RuntimeAnimatorController controller;
        public int strollers = 10;
        public float walkSpeed = 1.5f, sidewalkOffset = 4f, shopFrontZ = -4.75f;
        public int PendingCustomers => walkers.Count(w => w.toShop);

        sealed class Walker
        {
            public Transform body; public Animator animator; public NpcTalkable talk;
            public int from, to, previous = -1; public float along, speed, side, avoidOffset; public bool toShop; public readonly Queue<int> route = new Queue<int>();
        }
        readonly List<Vector3> nodes = new List<Vector3>();
        readonly List<List<int>> links = new List<List<int>>();
        readonly HashSet<int> crossings = new HashSet<int>();
        readonly List<Walker> walkers = new List<Walker>();
        int shopFront = -1, shopDoor = -1;
        int nextCitizen;
        static readonly int Speed = Animator.StringToHash("Speed"), MotionSpeed = Animator.StringToHash("MotionSpeed"), Grounded = Animator.StringToHash("Grounded");

        void Start()
        {
            if(citizenVisualPrefabs==null||citizenVisualPrefabs.Length==0){var config=Resources.Load<CityLifeConfig>("CityLifeConfig");citizenVisualPrefabs=config&&config.citizenPrefabs!=null?config.citizenPrefabs:new GameObject[0];}
            citizenVisualPrefabs=citizenVisualPrefabs.Where(p=>p&&!p.name.ToLowerInvariant().Contains("cyberpunk")).ToArray();
            BuildGraph();
            for (int i = 0; i < strollers; i++) Spawn(Random.Range(0, nodes.Count), false);
            foreach(var citizen in FindObjectsByType<CitizenAmbientAnimation>(FindObjectsSortMode.None).Where(c=>!c.GetComponentInParent<TownPedestrians>()&&!c.GetComponentInParent<CustomerActor>()&&!c.GetComponentInParent<StaffMember>()&&!c.GetComponent<PunkActor>()&&!c.name.ToLowerInvariant().Contains("punk")).ToArray())Adopt(citizen.gameObject);
        }
        public GameObject RandomCustomerPrefab(){var choices=citizenVisualPrefabs.Where(p=>p&&!p.name.ToLowerInvariant().Contains("punk")).ToArray();return choices.Length>0?choices[Random.Range(0,choices.Length)]:visualPrefab;}
        void Adopt(GameObject visual)
        {
            var position=visual.transform.position;int nearest=Enumerable.Range(0,nodes.Count).Where(n=>n!=shopDoor).OrderBy(n=>Vector3.Distance(nodes[n],position)).First();
            int from=Node(position);Link(from,nearest);
            var body=new GameObject("Người trước quán / "+visual.name).transform;body.SetParent(transform);body.position=position;body.rotation=visual.transform.rotation;visual.transform.SetParent(body,true);
            foreach(var collider in visual.GetComponentsInChildren<Collider>()){collider.enabled=false;Destroy(collider);}
            var animator=visual.GetComponent<Animator>();if(animator){animator.runtimeAnimatorController=controller;animator.enabled=true;animator.applyRootMotion=false;}
            walkers.Add(new Walker{body=body,animator=animator,from=from,to=nearest,side=0,speed=walkSpeed*Random.Range(.85f,1.1f),talk=NpcTalkable.Attach(body.gameObject,"Người đi đường",2.15f,true)});
        }

        int Node(Vector3 position) { nodes.Add(position); links.Add(new List<int>()); return nodes.Count - 1; }
        void Link(int a, int b, bool crossing = false)
        {
            links[a].Add(b); links[b].Add(a);
            if (crossing) { crossings.Add(a * 4096 + b); crossings.Add(b * 4096 + a); }
        }

        void BuildGraph()
        {
            int nx = TownGrid.RoadX.Length, nz = TownGrid.RoadZ.Length;
            var corner = new int[nx, nz, 2, 2]; float y = .12f;
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) for (int sx = 0; sx < 2; sx++) for (int sz = 0; sz < 2; sz++)
            {
                // Sidewalks outside the outermost roads are off the map.
                bool outside = (i == 0 && sx == 0) || (i == nx - 1 && sx == 1) || (j == 0 && sz == 0) || (j == nz - 1 && sz == 1);
                corner[i, j, sx, sz] = outside ? -1 : Node(new Vector3(TownGrid.RoadX[i] + (sx * 2 - 1) * sidewalkOffset, y, TownGrid.RoadZ[j] + (sz * 2 - 1) * sidewalkOffset));
            }
            void TryLink(int a, int b, bool crossing = false) { if (a >= 0 && b >= 0) Link(a, b, crossing); }
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) for (int s = 0; s < 2; s++)
            {
                // No sidewalk where the grid leaves a road out (e.g. a park spanning a row of blocks).
                if (j + 1 < nz && TownGrid.HasRoadX(i, j)) TryLink(corner[i, j, s, 1], corner[i, j + 1, s, 0]);
                if (i + 1 < nx && TownGrid.HasRoadZ(i, j)) TryLink(corner[i, j, 1, s], corner[i + 1, j, 0, s]);
                TryLink(corner[i, j, 0, s], corner[i, j, 1, s], true);
                TryLink(corner[i, j, s, 0], corner[i, j, s, 1], true);
            }
            // The shop's front sidewalk gets a node at the door, and the door itself is the last node of a customer's walk.
            // The front road is the one nearest the shop front; the door lies between the two roads either side of it.
            Vector3 door = director.entrance;
            int fj = Enumerable.Range(0, nz).OrderBy(j => Mathf.Abs(TownGrid.RoadZ[j] - shopFrontZ)).First();
            int wi = Enumerable.Range(0, nx - 1).Last(i => TownGrid.RoadX[i] < door.x);
            int west = corner[wi, fj, 1, 1], east = corner[wi + 1, fj, 0, 1];
            shopFront = Node(new Vector3(door.x, y, shopFrontZ));
            links[west].Remove(east); links[east].Remove(west); Link(west, shopFront); Link(shopFront, east);
            shopDoor = Node(new Vector3(door.x, door.y, door.z)); Link(shopFront, shopDoor);
        }

        Walker Spawn(int node, bool toShop)
        {
            var go = new GameObject(toShop ? "Khách đi bộ tới quán" : "Người đi đường"); go.layer = 2; go.transform.SetParent(transform);
            var choices = citizenVisualPrefabs;
            var template = choices != null && choices.Length > 0 ? choices[nextCitizen++ % choices.Length] : null;
            if (!template) template = visualPrefab;
            var visual = Instantiate(template, go.transform); visual.transform.localPosition = Vector3.zero; visual.transform.localScale *= Random.Range(.94f, 1.06f);
            foreach (var c in visual.GetComponentsInChildren<Collider>()) Destroy(c);
            var animator = visual.GetComponentInChildren<Animator>();
            // The customer prefab ships with its animator off (a static pose); pedestrians need it running.
            if (animator) { animator.runtimeAnimatorController = controller; animator.applyRootMotion = false; animator.enabled = true; }
            var w = new Walker { body = go.transform, animator = animator, from = node, side = Random.Range(-.5f, .5f), toShop = toShop, speed = walkSpeed * Random.Range(.85f, 1.15f) };
            w.talk = NpcTalkable.Attach(go, "Người đi đường", 2.15f, true); // thân va chạm + tên + nói chuyện được
            w.to = Next(w); go.transform.position = nodes[node];
            if (w.to >= 0) go.transform.rotation = Quaternion.LookRotation(Flat(nodes[w.to] - nodes[w.from]));
            walkers.Add(w); return w;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude < .0001f ? Vector3.forward : v.normalized; }

        int Next(Walker w)
        {
            if (w.route.Count > 0) return w.route.Dequeue();
            var options = links[w.from].Where(n => n != shopDoor).ToList();
            if (options.Count == 0) return -1;
            // Prefer not to turn back; a dead end is the only reason to.
            var forward = options.Where(n => n != w.previous).ToList(); if (forward.Count == 0) forward = options;
            return forward[Random.Range(0, forward.Count)];
        }

        // Called by the shop's customer timer: someone walks over from a nearby corner of the sidewalk network.
        public bool SendCustomer()
        {
            if (shopFront < 0 || !director.day.shop.IsOpen) return false;
            int free = director.actors.Count(a => !a) - PendingCustomers; if (free <= 0) return false;
            var distance = DistancesFromShop(out var previous);
            var candidates=walkers.Where(w=>!w.toShop&&w.to>=0&&w.to!=shopDoor&&distance[w.to]<60&&w.animator&&!w.animator.name.ToLowerInvariant().Contains("punk")).ToArray();
            if(candidates.Length==0)return false;
            RouteToShop(candidates[Random.Range(0,candidates.Length)], previous);
            return true;
        }

        // Người chơi mời được người đi đường này (NpcChatUI): đổi lộ trình của đúng người đó đi vào quán.
        public bool Invite(NpcTalkable talk, out string why)
        {
            why = null;
            var walker = walkers.FirstOrDefault(w => w.talk == talk);
            if (walker == null) { why = "Người này không đi bộ quanh quán."; return false; }
            if (walker.toShop) return true;
            var day = director.day;
            if (shopFront < 0 || !day.shop.IsOpen || day.Hour >= 22 || day.Hour < 6) { why = "Quán đang đóng cửa."; return false; }
            if (director.actors.Count(a => !a) - PendingCustomers <= 0) { why = "Quán đang kín mâm, chờ khách cũ xong đã."; return false; }
            if (walker.to < 0) { why = "Người này đang rời khu phố."; return false; }
            DistancesFromShop(out var previous);
            RouteToShop(walker, previous);
            return true;
        }

        float[] DistancesFromShop(out int[] previous)
        {
            var distance = new float[nodes.Count]; previous = new int[nodes.Count];
            for (int i = 0; i < nodes.Count; i++) { distance[i] = float.MaxValue; previous[i] = -1; }
            var open = new List<int> { shopFront }; distance[shopFront] = 0;
            while (open.Count > 0)
            {
                int best = open.OrderBy(n => distance[n]).First(); open.Remove(best);
                foreach (int n in links[best])
                {
                    if (n == shopDoor) continue;
                    float d = distance[best] + Vector3.Distance(nodes[best], nodes[n]);
                    if (d < distance[n]) { distance[n] = d; previous[n] = best; if (!open.Contains(n)) open.Add(n); }
                }
            }
            return distance;
        }

        void RouteToShop(Walker walker, int[] previous)
        {
            walker.toShop=true;walker.body.name="Khách đi bộ tới quán";walker.route.Clear();
            var path = new List<int>(); for (int n = previous[walker.to]; n >= 0; n = previous[n]) path.Add(n);
            foreach (int n in path) walker.route.Enqueue(n);
            if(walker.to==shopFront)walker.route.Clear();
            walker.route.Enqueue(shopDoor);
            walker.body.rotation = Quaternion.LookRotation(Flat(nodes[walker.to] - nodes[walker.from]));
        }

        void Update()
        {
            for (int i = walkers.Count - 1; i >= 0; i--)
            {
                var w = walkers[i];
                if (w.to < 0) { Remove(i); continue; }
                // Đứng lại khi đang nói chuyện với người chơi, hoặc khi người chơi chắn ngay trước mặt
                if (w.talk && w.talk.ShouldWait(Flat(nodes[w.to] - nodes[w.from])))
                {
                    if (w.animator && w.animator.runtimeAnimatorController) w.animator.SetFloat(Speed, 0);
                    continue;
                }
                Vector3 a = nodes[w.from], b = nodes[w.to]; float length = Vector3.Distance(a, b);
                Vector3 heading = Flat(b - a), right = Vector3.Cross(Vector3.up, heading);
                bool crossing = crossings.Contains(w.from * 4096 + w.to) || w.from == shopFront || w.to == shopDoor || w.from == shopDoor || w.to == shopFront;
                float nextAlong = Mathf.Min(length, w.along + w.speed * Time.deltaTime);
                Vector3 basePosition = Vector3.Lerp(a, b, length > 0 ? nextAlong / length : 1) + (crossing ? Vector3.zero : right * w.side);
                float targetOffset = DetourAroundVehicle(basePosition, heading, w.avoidOffset);
                w.avoidOffset = Mathf.MoveTowards(w.avoidOffset, targetOffset, w.speed * 2f * Time.deltaTime);
                Vector3 candidate = basePosition + right * w.avoidOffset;
                if (VehicleBlocks(candidate, .3f) || Mathf.Abs(w.avoidOffset) > .05f && DetourHitsScenery(w.body.position, candidate))
                {
                    // Move sideways first. Never advance the route through a solid vehicle body.
                    Vector3 oldBase = Vector3.Lerp(a, b, length > 0 ? w.along / length : 1) + (crossing ? Vector3.zero : right * w.side);
                    Vector3 sideways = oldBase + right * w.avoidOffset;
                    bool canSidestep = !VehicleBlocks(sideways, .3f) && !DetourHitsScenery(w.body.position, sideways);
                    if (canSidestep) w.body.position = sideways;
                    if (w.animator && w.animator.runtimeAnimatorController) w.animator.SetFloat(Speed, canSidestep ? 1.8f : 0);
                    continue;
                }
                w.along = nextAlong;
                w.body.position = candidate;
                w.body.rotation = Quaternion.RotateTowards(w.body.rotation, Quaternion.LookRotation(heading), 360 * Time.deltaTime);
                if (w.animator && w.animator.runtimeAnimatorController) { w.animator.SetFloat(Speed, 1.8f); w.animator.SetFloat(MotionSpeed, 1); w.animator.SetBool(Grounded, true); }
                if (w.along < length - .001f) continue;
                w.previous = w.from; w.from = w.to; w.along = 0;
                if (w.from == shopDoor) { Arrive(w); Remove(i); continue; }
                w.to = Next(w); if (w.to < 0) { Remove(i); continue; }
            }
        }

        static bool VehicleBlocks(Vector3 position, float padding)
        {
            foreach (var vehicle in TownVehicleBody.Active)
                if (vehicle && vehicle.Contains(position, padding)) return true;
            return false;
        }

        static float DetourAroundVehicle(Vector3 baseline, Vector3 heading, float current)
        {
            Vector3 right = Vector3.Cross(Vector3.up, heading);
            if (!VehicleBlocks(baseline, .7f) && !VehicleBlocks(baseline + heading * 1.2f, .7f)) return 0;
            float preferred = Mathf.Abs(current) > .1f ? Mathf.Sign(current) : 1f;
            for (int side = 0; side < 2; side++)
            {
                float direction = side == 0 ? preferred : -preferred;
                for (float distance = .7f; distance <= 4.2f; distance += .35f)
                {
                    Vector3 candidate = baseline + right * direction * distance;
                    Vector3 start = baseline + right * current;
                    if (!VehicleBlocks(candidate, .4f) && !VehicleBlocks(candidate + heading * .9f, .4f) &&
                        !DetourHitsScenery(start, candidate) && !DetourHitsScenery(candidate, candidate + heading * .9f))
                        return direction * distance;
                }
            }
            return current;
        }

        static bool DetourHitsScenery(Vector3 from, Vector3 to)
        {
            var delta = to - from;
            float distance = delta.magnitude;
            return distance > .001f && Physics.CapsuleCast(from + Vector3.up * .55f, from + Vector3.up * 1.25f,
                .26f, delta / distance, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        void Arrive(Walker w)
        {
            if (!w.toShop || !director.day.shop.IsOpen || director.day.Hour >= 22 || director.day.Hour < 6) return;
            // Transfer the same visual/rig, preserving this pedestrian's identity.
            var visual=w.animator?w.animator.gameObject:w.body.childCount>0?w.body.GetChild(0).gameObject:null;
            if(!visual)return;
            var actor=director.Spawn(-1,visual);
            if (actor && RestaurantAudio.Current) RestaurantAudio.Current.PlayDoorbell(w.body.position);
            // Vào quán thành khách: giữ tên, tính cách và những gì đã nói ngoài đường
            var talk=actor?actor.GetComponent<NpcTalkable>():null;
            if(talk)talk.CopyFrom(w.talk);
        }

        void Remove(int index) {bool replenish=walkers[index].toShop; Destroy(walkers[index].body.gameObject); walkers.RemoveAt(index);if(replenish)Spawn(Random.Range(0,nodes.Count),false); }

        public void Clear() { foreach (var w in walkers.Where(w => w.toShop).ToArray()) { Destroy(w.body.gameObject); walkers.Remove(w); } }
    }
}
