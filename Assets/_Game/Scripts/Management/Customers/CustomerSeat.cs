using UnityEngine;
using UnityEngine.AI;

namespace FastFoodPrototype
{
    // Parent the anchor to movable furniture so placement/save systems keep working.
    public sealed class CustomerSeat : MonoBehaviour
    {
        public Transform table;
        public Vector3 approachOffset = new Vector3(.8f, 0, 0);
        public float floorHeight = .1f;
        // Local surface point, rather than the chair's floor-level origin.
        public Vector3 surfaceLocalPosition = new Vector3(0, .73f, 0);
        public float contactPadding = .012f;
        public CustomerActor Occupant { get; private set; }
        public Vector3 Floor => new Vector3(transform.position.x, floorHeight, transform.position.z);
        public Vector3 Surface => transform.TransformPoint(surfaceLocalPosition);
        public Vector3 SittingPosition(CustomerAnimationDriver driver)
        {
            var position = Floor;
            position.y = Surface.y + contactPadding - driver.MeasureSeatedContactOffset();
            return position;
        }
        public Quaternion Facing
        {
            get
            {
                Vector3 d = table ? table.position - transform.position : transform.forward;
                d.y = 0;
                return d.sqrMagnitude > .001f ? Quaternion.LookRotation(d) : transform.rotation;
            }
        }

        public bool TryReserve(CustomerActor actor, out Vector3 approach)
        {
            approach = default;
            if (PunkDamage.Unusable(this)||PunkDamage.Unusable(table)||Occupant || !isActiveAndEnabled || !actor.agent || !actor.agent.isOnNavMesh) return false;
            var desired = Floor + Facing * approachOffset;
            if (!NavMesh.SamplePosition(desired, out var hit, .8f, actor.agent.areaMask)) return false;
            var path = new NavMeshPath();
            if (!actor.agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            approach = hit.position;
            Occupant = actor;
            return true;
        }

        public void Release(CustomerActor actor) { if (Occupant == actor) Occupant = null; }
    }
}
