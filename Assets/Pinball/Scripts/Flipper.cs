using UnityEngine;

namespace Pinball
{
    /// <summary>A kinematic flipper. Moving it through the physics engine lets it throw the ball.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Flipper : MonoBehaviour
    {
        const float UpSpeed = 1300f;   // degrees per second
        const float DownSpeed = 650f;

        public float restYaw;
        public float activeYaw;
        public float holdLimit = float.PositiveInfinity;   // drops by itself after this long
        float heldFor;
        public bool Pressed { get; set; }

        Rigidbody body;
        float yaw;

        void Start()
        {
            body = GetComponent<Rigidbody>();
            yaw = restYaw;
        }

        void FixedUpdate()
        {
            heldFor = Pressed ? heldFor + Time.fixedDeltaTime : 0f;
            bool raised = Pressed && heldFor < holdLimit;
            float target = raised ? activeYaw : restYaw;
            yaw = Mathf.MoveTowards(yaw, target, (raised ? UpSpeed : DownSpeed) * Time.fixedDeltaTime);
            body.MoveRotation(Quaternion.Euler(0f, yaw, 0f));
        }
    }
}
