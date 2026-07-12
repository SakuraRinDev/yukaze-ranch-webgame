using System.Collections.Generic;
using UnityEngine;

namespace YukazeRanch
{
    public sealed class RanchWindReactive : MonoBehaviour
    {
        public enum MotionMode
        {
            Sway,
            Spin
        }

        private static readonly List<RanchWindReactive> Registry = new();

        [SerializeField] private MotionMode mode;
        [SerializeField] private float amount = 14f;
        [SerializeField] private float speed = 7f;

        private Quaternion baseRotation;
        private float impulse;
        private float phase;

        public void Configure(MotionMode motionMode, float motionAmount, float motionSpeed)
        {
            mode = motionMode;
            amount = motionAmount;
            speed = motionSpeed;
        }

        private void Awake()
        {
            baseRotation = transform.localRotation;
            phase = transform.position.x * 0.31f + transform.position.z * 0.17f;
        }

        private void OnEnable()
        {
            if (!Registry.Contains(this))
            {
                Registry.Add(this);
            }
        }

        private void OnDisable()
        {
            Registry.Remove(this);
        }

        private void Update()
        {
            impulse = Mathf.MoveTowards(impulse, 0f, Time.deltaTime * 0.55f);
            if (mode == MotionMode.Spin)
            {
                transform.Rotate(Vector3.forward, (18f + impulse * amount) * Time.deltaTime, Space.Self);
                return;
            }

            var sway = Mathf.Sin(Time.time * speed + phase) * (1.8f + impulse * amount);
            transform.localRotation = baseRotation * Quaternion.Euler(sway * 0.18f, 0f, sway);
        }

        public static void Gust(Vector3 origin, float radius, float strength)
        {
            foreach (var reactive in Registry)
            {
                var distance = Vector3.Distance(origin, reactive.transform.position);
                if (distance > radius)
                {
                    continue;
                }
                reactive.impulse = Mathf.Max(reactive.impulse, strength * (1f - distance / radius));
            }
        }
    }
}
