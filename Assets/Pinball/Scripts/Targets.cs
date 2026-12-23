using UnityEngine;

namespace Pinball
{
    /// <summary>A pop bumper: throws the ball away from its centre.</summary>
    public class Bumper : MonoBehaviour
    {
        const float KickSpeed = 15f;

        public Transform cap;
        public Material lamp;
        public Color color;
        float flash;

        void OnCollisionEnter(Collision collision)
        {
            var ball = collision.rigidbody ? collision.rigidbody.GetComponent<Ball>() : null;
            if (ball == null) return;

            Vector3 away = ball.Body.position - transform.position;
            away.y = 0f;
            ball.Body.linearVelocity = Quaternion.Euler(0f, Random.Range(-10f, 10f), 0f) * away.normalized * KickSpeed;
            flash = 1f;
            GameManager.Instance.HitBumper();
        }

        void Update()
        {
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 5f);
            Art.SetGlow(lamp, color, 0.35f + flash * 2.5f);
            cap.localScale = new Vector3(1f + flash * 0.15f, 1f - flash * 0.3f, 1f + flash * 0.15f);
        }
    }

    /// <summary>The kicking face of a slingshot.</summary>
    public class Slingshot : MonoBehaviour
    {
        const float KickSpeed = 10f;
        const float Rest = 0.4f;      // seconds before it can fire again, so it cannot rattle the ball
        const float Trigger = 4f;     // a slow, rolling touch does not fire it

        public Vector3 kickDirection;
        float readyAt;
        public Material lamp;
        public Color color;
        float flash;

        void OnCollisionEnter(Collision collision)
        {
            var ball = collision.rigidbody ? collision.rigidbody.GetComponent<Ball>() : null;
            if (ball == null || Time.time < readyAt || collision.relativeVelocity.magnitude < Trigger) return;
            readyAt = Time.time + Rest;

            // a little scatter, so the same path never repeats
            ball.Body.linearVelocity = Quaternion.Euler(0f, Random.Range(-14f, 14f), 0f) * kickDirection.normalized * KickSpeed;
            flash = 1f;
            GameManager.Instance.HitSlingshot(ball);
        }

        void Update()
        {
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 5f);
            Art.SetGlow(lamp, color, 0.25f + flash * 2.5f);
        }
    }

    /// <summary>A target that sinks into the table when struck. Clearing the bank pays a bonus.</summary>
    public class DropTarget : MonoBehaviour
    {
        public bool Down { get; private set; }

        void OnCollisionEnter(Collision collision)
        {
            if (Down || collision.rigidbody == null) return;
            Down = true;
            GetComponent<Collider>().enabled = false;
            GameManager.Instance.HitDropTarget();
        }

        public void Raise()
        {
            Down = false;
            GetComponent<Collider>().enabled = true;
        }

        void Update()
        {
            Vector3 p = transform.localPosition;
            p.y = Mathf.MoveTowards(p.y, Down ? -0.3f : 0.3f, Time.deltaTime * 4f);
            transform.localPosition = p;
        }
    }

    /// <summary>A lamp in a top lane that lights when the ball rolls over it.</summary>
    public class Rollover : MonoBehaviour
    {
        public bool Lit { get; private set; }
        public Material lamp;
        bool covered;

        void Update()
        {
            bool over = false;
            foreach (var ball in GameManager.Instance.Table.balls)
            {
                if (!ball.gameObject.activeSelf || ball.Riding) continue;
                Vector3 d = ball.transform.position - transform.position;
                over |= Mathf.Abs(d.x) < 0.45f && Mathf.Abs(d.z) < 0.3f;
            }
            if (over && !covered) GameManager.Instance.HitRollover(this);
            covered = over;
        }

        public void SetLit(bool lit)
        {
            Lit = lit;
            Art.SetGlow(lamp, new Color(1f, 0.8f, 0.2f), lit ? 2f : 0.08f);
        }
    }
}
