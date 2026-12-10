using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace FastFoodPrototype
{
    // Ambient cars circling the outer ring road in the right-hand lane, keeping a gap to the car ahead.
    public sealed class TownTraffic : MonoBehaviour
    {
        // Scene vehicle models (facing +z) that are cloned without drivers, lights, sound or colliders.
        public Transform[] templates;
        public int cars = 4;
        public float lane = 1.6f, cornerRadius = 8, minSpeed = 6, maxSpeed = 9, followGap = 9;

        sealed class Car
        {
            public Transform body;
            public float at, speed, cruise;
            public VehicleSafety safety;
        }
        readonly List<Car> traffic = new List<Car>();
        RoadPath ring;

        void Start()
        {
            float x0 = TownGrid.RoadX[0], x1 = TownGrid.RoadX[TownGrid.RoadX.Length - 1], z0 = TownGrid.RoadZ[0], z1 = TownGrid.RoadZ[TownGrid.RoadZ.Length - 1], y = .12f;
            // Anticlockwise seen from above: the right-hand lane is the outer one. The loop starts and ends mid-edge so it closes smoothly.
            var start = new Vector3((x0 + x1) / 2, y, z0);
            ring = RoadPath.Build(new[] { start, new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1), new Vector3(x0, y, z0), start }, lane, cornerRadius);
            var models = templates.Where(t => t).ToArray(); if (models.Length == 0) return;
            for (int i = 0; i < cars; i++)
            {
                var car = new Car { body = Clone(models[i % models.Length]), at = ring.Length * i / cars, cruise = Random.Range(minSpeed, maxSpeed) };
                car.speed = car.cruise;car.safety=new VehicleSafety(car.body); traffic.Add(car); Place(car);
            }
        }

        static Transform Clone(Transform template)
        {
            var root = new GameObject("Xe lưu thông / " + template.name).transform; root.SetParent(null);
            var model = Instantiate(template.gameObject, root); model.SetActive(true); model.transform.localRotation = Quaternion.identity;
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var l in model.GetComponentsInChildren<Light>(true)) Destroy(l);
            foreach (var a in model.GetComponentsInChildren<AudioSource>(true)) Destroy(a);
            // Centre the model on the root so it sits on the road by its footprint, not by the template's own pivot.
            var renderers = model.GetComponentsInChildren<Renderer>(); var b = renderers[0].bounds; foreach (var r in renderers) b.Encapsulate(r.bounds);
            model.transform.position += root.position - new Vector3(b.center.x, b.min.y, b.center.z);
            return root;
        }

        void Place(Car car)
        {
            ring.Sample(car.at % ring.Length, out var position, out var heading);
            car.body.SetPositionAndRotation(position, Quaternion.LookRotation(heading));
        }

        void Update()
        {
            foreach (var car in traffic)
            {
                float gap = float.MaxValue, ahead = 0;
                foreach (var other in traffic)
                {
                    if (other == car) continue;
                    float d = Mathf.Repeat(other.at - car.at, ring.Length);
                    if (d < gap) { gap = d; ahead = other.speed; }
                }
                // Stop with a car-length of clearance (bumper to bumper) and ease up as the gap opens.
                float target = Mathf.Min(car.cruise, Mathf.Max(0, (gap - followGap) * .8f));
                if (gap > followGap * 3) target = car.cruise; else target = Mathf.Min(target, Mathf.Max(ahead, 0) + 1f);
                car.safety.Step(ring,ref car.at,ref car.speed,target,true,Mathf.Max(0,gap-followGap*.8f));
                Place(car);
            }
        }
    }
}
