using System.Collections.Generic;
using UnityEngine;

namespace YukazeRanch
{
    public sealed class RanchHerdAgent : MonoBehaviour
    {
        [SerializeField] private RanchHerdGate gate;
        [SerializeField] private float moveSpeed = 2.65f;
        [SerializeField] private float turnSpeed = 8f;
        [SerializeField] private int herdIndex;

        private readonly List<Vector3> route = new();
        private int routeCursor;
        private float routeEnergy;
        private Vector3 homePosition;
        private float bobOffset;

        public bool Delivered { get; private set; }
        public bool HasRoute => routeCursor < route.Count;

        public void Configure(RanchHerdGate herdGate, int index, float speed)
        {
            gate = herdGate;
            herdIndex = index;
            moveSpeed = speed;
        }

        private void Start()
        {
            homePosition = transform.position;
            bobOffset = herdIndex * 0.83f;
        }

        public void Follow(IReadOnlyList<Vector3> points, float energy)
        {
            if (Delivered || points == null || points.Count < 2)
            {
                return;
            }

            route.Clear();
            var side = (herdIndex % 3 - 1) * 0.32f;
            for (var index = 0; index < points.Count; index++)
            {
                var previous = points[Mathf.Max(0, index - 1)];
                var next = points[Mathf.Min(points.Count - 1, index + 1)];
                var forward = next - previous;
                forward.y = 0f;
                var right = forward.sqrMagnitude > 0.01f
                    ? Vector3.Cross(Vector3.up, forward.normalized)
                    : Vector3.right;
                route.Add(points[index] + right * side);
            }
            routeCursor = 0;
            routeEnergy = Mathf.Clamp01(energy);
        }

        private void Update()
        {
            if (Delivered)
            {
                return;
            }

            if (routeCursor >= route.Count)
            {
                IdleMotion();
                return;
            }

            var target = route[routeCursor];
            target.y = transform.position.y;
            var delta = target - transform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude < 0.32f * 0.32f)
            {
                routeCursor++;
                CheckGate();
                return;
            }

            var separation = Vector3.zero;
            foreach (var other in FindObjectsByType<RanchHerdAgent>(FindObjectsSortMode.None))
            {
                if (other == this || other.Delivered)
                {
                    continue;
                }
                var away = transform.position - other.transform.position;
                away.y = 0f;
                if (away.sqrMagnitude > 0.001f && away.sqrMagnitude < 1.1f)
                {
                    separation += away.normalized * (1.1f - away.magnitude);
                }
            }

            var direction = (delta.normalized + separation * 0.7f).normalized;
            var speed = moveSpeed * Mathf.Lerp(0.72f, 1.08f, routeEnergy);
            transform.position += direction * (speed * Time.deltaTime);
            if (direction.sqrMagnitude > 0.01f)
            {
                var targetRotation = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
            }
            var position = transform.position;
            position.y = homePosition.y + Mathf.Sin(Time.time * 9f + bobOffset) * 0.035f;
            transform.position = position;
            CheckGate();
        }

        private void IdleMotion()
        {
            var rotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 0.7f + bobOffset) * 8f, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, transform.rotation * rotation, Time.deltaTime * 0.08f);
        }

        private void CheckGate()
        {
            if (gate == null || !gate.Contains(transform.position) || !RanchGameManager.Instance.AllLanternsLit)
            {
                return;
            }

            Delivered = true;
            route.Clear();
            RanchGameManager.Instance.RegisterSheep(this);
        }
    }
}
