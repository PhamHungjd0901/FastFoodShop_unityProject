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
            public TownVehicleBody collision;
            public float at, speed, cruise;
            public float lastPlayerDistance = float.PositiveInfinity;
            public bool approachedPlayer, honkedAtStop;
            public float resumeAfterHorn;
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
                car.collision = car.body.GetComponent<TownVehicleBody>();
                car.speed = car.cruise; car.collision.speed = car.speed; traffic.Add(car); Place(car);
            }
        }

        static Transform Clone(Transform template)
        {
            var root = new GameObject("Xe lưu thông / " + template.name).transform;
            var model = Instantiate(template.gameObject, root); model.SetActive(true); model.transform.localRotation = Quaternion.identity;
            foreach (var l in model.GetComponentsInChildren<Light>(true)) Destroy(l);
            foreach (var a in model.GetComponentsInChildren<AudioSource>(true)) Destroy(a);
            // Centre the model on the root so it sits on the road by its footprint, not by the template's own pivot.
            var renderers = model.GetComponentsInChildren<Renderer>(); var b = renderers[0].bounds; foreach (var r in renderers) b.Encapsulate(r.bounds);
            model.transform.position += root.position - new Vector3(b.center.x, b.min.y, b.center.z);
            TownVehicleBody.Attach(root, 1.5f, 3f);
            return root;
        }

        void Place(Car car)
        {
            ring.Sample(car.at % ring.Length, out var position, out var heading);
            car.body.SetPositionAndRotation(position, Quaternion.LookRotation(heading));
        }

        void Update()
        {
            var player = ShopDay.Current && ShopDay.Current.burger ? ShopDay.Current.burger.carry : null;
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
                float pedestrianGap = car.collision.PedestrianClearance(Mathf.Max(8, car.speed * 1.5f + 3));
                if (!float.IsPositiveInfinity(pedestrianGap)) target = Mathf.Min(target, Mathf.Clamp((pedestrianGap - 1f) * 1.5f, 0, car.cruise));
                float distanceBeforeMove = player ? Vector3.Distance(car.body.position, player.transform.position) : float.PositiveInfinity;
                if (car.honkedAtStop && Time.time < car.resumeAfterHorn) target = 0;
                else if (!car.honkedAtStop && car.approachedPlayer && distanceBeforeMove <= 11f) target = 0;
                float previousSpeed = car.speed;
                car.speed = Mathf.MoveTowards(car.speed, target, (target < car.speed ? 10 : 3) * Time.deltaTime);
                car.collision.speed = car.speed;
                car.at = Mathf.Repeat(car.at + Mathf.Min(car.speed * Time.deltaTime, pedestrianGap), ring.Length);
                Place(car);

                if (!player) continue;
                float distance = Vector3.Distance(car.body.position, player.transform.position);
                if (distance > 16f && car.speed > .5f)
                {
                    car.approachedPlayer = false;
                    car.honkedAtStop = false;
                }
                if (car.speed > .5f && distance < 12f && distance < car.lastPlayerDistance - .01f)
                    car.approachedPlayer = true;
                if (previousSpeed > .5f && car.speed <= .5f && distance <= 12f && car.approachedPlayer && !car.honkedAtStop)
                {
                    float hornDuration = RestaurantAudio.Current ? RestaurantAudio.Current.PlayCarHornBurst(car.body.position) : 0f;
                    car.honkedAtStop = true;
                    car.resumeAfterHorn = Time.time + Mathf.Max(1.2f, hornDuration);
                }
                car.lastPlayerDistance = distance;
            }
        }
    }
}
