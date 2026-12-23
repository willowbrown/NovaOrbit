using UnityEngine;

namespace Pinball
{
    /// <summary>The steel ball.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Ball : MonoBehaviour
    {
        public const float Radius = 0.27f;
        const float MaxSpeed = 40f;

        public Rigidbody Body { get; private set; }
        float stillTime, anchoredTime, wedgedTime;
        Vector3 anchor, wedge;

        const float RideSpeed = 13f;

        System.Collections.Generic.List<Vector3> route;
        int leg;

        public bool Riding => route != null;

        /// <summary>Carries the ball along a ramp, out of reach of everything on the table.</summary>
        public void Ride(System.Collections.Generic.List<Vector3> path)
        {
            route = path;
            leg = 0;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            Body.isKinematic = true;
            Body.interpolation = RigidbodyInterpolation.None;
            GetComponent<Collider>().enabled = false;
        }

        void StopRide()
        {
            route = null;
            Body.isKinematic = false;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            GetComponent<Collider>().enabled = true;
        }

        void Update()
        {
            if (route == null) return;
            float travel = RideSpeed * Time.deltaTime;
            Vector3 at = transform.position;
            // every pass either finishes a leg or ends the loop, so it cannot spin on rounding errors
            while (leg < route.Count)
            {
                float gap = Vector3.Distance(at, route[leg]);
                if (gap > travel)
                {
                    at = Vector3.MoveTowards(at, route[leg], travel);
                    break;
                }
                travel -= gap;
                at = route[leg++];
            }
            transform.position = at;
            Body.position = at;
            if (leg < route.Count) return;

            StopRide();
            Body.linearVelocity = new Vector3(0f, 0f, -4f);   // off the end, into the inlane
        }

        void Awake() { Body = GetComponent<Rigidbody>(); }

        public void Place(Vector3 position)
        {
            if (Riding) StopRide();
            Body.position = position;
            transform.position = position;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            stillTime = 0f;
        }

        void OnCollisionEnter(Collision collision)
        {
            // bumpers, slingshots and drop targets have voices of their own
            var hit = collision.collider;
            if (hit.GetComponent<Bumper>() || hit.GetComponent<Slingshot>() || hit.GetComponent<DropTarget>()) return;
            if (collision.contactCount == 0 || Mathf.Abs(collision.GetContact(0).normal.y) > 0.5f) return;
            GameManager.Instance.Sounds.PlayKnock(collision.relativeVelocity.magnitude);
        }

        void FixedUpdate()
        {
            if (Riding) return;
            Vector3 v = Body.linearVelocity;
            if (v.magnitude > MaxSpeed) Body.linearVelocity = v.normalized * MaxSpeed;

            // Break any loop: a ball that keeps moving but stays in one area gets a shove.
            Vector3 here = Body.position;
            bool held = GameManager.Instance.FlipperHeld;   // a player may be cradling it
            if (held || here.z < -6.5f || here.x > Table.LaneX || (here - anchor).magnitude > 1.8f)
            {
                anchor = here;
                anchoredTime = 0f;
            }
            else if ((anchoredTime += Time.fixedDeltaTime) > 3f)
            {
                anchoredTime = 0f;
                Body.linearVelocity = new Vector3(Random.Range(-7f, 7f), 0f, Random.Range(5f, 12f));
            }

            // Last resort above the bottom flippers: a ball wedged in one spot, where a shove
            // alone may not shift it, is lifted out towards the middle of the table.
            if (here.z < -5f || here.x > Table.LaneX || (here - wedge).magnitude > 0.5f)
            {
                wedge = here;
                wedgedTime = 0f;
            }
            else if ((wedgedTime += Time.fixedDeltaTime) > 2.5f)
            {
                wedgedTime = 0f;
                float inward = Mathf.Sign(Table.CentreX - here.x);
                Place(new Vector3(here.x + inward * 1.2f, Radius, here.z + 0.3f));
                Body.linearVelocity = new Vector3(inward * 3f, 0f, 9f);
                return;
            }

            // Free a ball that has come to rest somewhere it cannot roll out of.
            Vector3 p = Body.position;
            bool resting = v.magnitude < 0.15f && p.x < Table.LaneX && p.z > -5f;
            stillTime = resting ? stillTime + Time.fixedDeltaTime : 0f;
            if (stillTime > 2f)
            {
                stillTime = 0f;
                Body.linearVelocity = new Vector3(Random.Range(-4f, 4f), 0f, Random.Range(2f, 6f));
            }
        }
    }
}
