using UnityEngine;

namespace YukazeRanch
{
    public sealed class RanchHerdGate : MonoBehaviour
    {
        [SerializeField] private float arrivalRadius = 2.4f;

        public bool Contains(Vector3 worldPosition)
        {
            var delta = worldPosition - transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude <= arrivalRadius * arrivalRadius;
        }
    }
}
