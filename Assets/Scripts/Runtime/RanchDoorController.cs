using System.Collections;
using UnityEngine;

namespace YukazeRanch
{
    public sealed class RanchDoorController : MonoBehaviour
    {
        [SerializeField] private float openDistance = 1.52f;
        [SerializeField] private float openSeconds = 1.15f;
        [SerializeField] private Collider doorCollider;

        public bool IsOpen { get; private set; }

        public void Configure(Collider blockingCollider)
        {
            doorCollider = blockingCollider;
        }

        public void Open()
        {
            if (!IsOpen)
            {
                StartCoroutine(OpenRoutine());
            }
        }

        private IEnumerator OpenRoutine()
        {
            IsOpen = true;
            var start = transform.localPosition;
            var end = start + Vector3.left * openDistance;
            var elapsed = 0f;
            while (elapsed < openSeconds)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / openSeconds));
                transform.localPosition = Vector3.Lerp(start, end, t);
                yield return null;
            }
            transform.localPosition = end;
            if (doorCollider != null)
            {
                doorCollider.enabled = false;
            }
        }
    }
}
