using UnityEngine;

namespace YukazeRanch
{
    public sealed class RanchCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float distance = 9.2f;
        [SerializeField] private float height = 2.35f;
        [SerializeField] private float yaw = 145f;
        [SerializeField] private float pitch = 24f;
        [SerializeField] private float portraitDistanceMultiplier = 1.72f;
        [SerializeField] private float portraitHeightOffset = 1.08f;
        [SerializeField] private float landscapeFieldOfView = 56f;
        [SerializeField] private float portraitFieldOfView = 72f;

        private Vector3 velocity;
        private Camera rigCamera;

        private void Awake()
        {
            rigCamera = GetComponent<Camera>();
            Application.targetFrameRate = 60;
        }

        public void SetTarget(Transform followTarget)
        {
            target = followTarget;
        }

        public void Configure(Transform followTarget, float followDistance, float followHeight, float initialYaw, float initialPitch)
        {
            target = followTarget;
            distance = followDistance;
            height = followHeight;
            yaw = initialYaw;
            pitch = initialPitch;
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            var pointerDelta = Vector2.zero;
            if (Input.GetMouseButton(1))
            {
                pointerDelta = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 2.2f;
            }
            pointerDelta += RanchTouchInput.ConsumeLookDelta() * 0.08f;

            yaw += pointerDelta.x;
            pitch = Mathf.Clamp(pitch - pointerDelta.y, 10f, 42f);
            distance = Mathf.Clamp(distance - Input.mouseScrollDelta.y * 0.55f, 4.8f, 12f);

            var portrait = Screen.height > Screen.width;
            var framingDistance = distance * (portrait ? portraitDistanceMultiplier : 1f);
            var framingHeight = height + (portrait ? portraitHeightOffset : 0f);
            if (rigCamera != null)
            {
                var targetFieldOfView = portrait ? portraitFieldOfView : landscapeFieldOfView;
                var blend = 1f - Mathf.Exp(-6f * Time.deltaTime);
                rigCamera.fieldOfView = Mathf.Lerp(rigCamera.fieldOfView, targetFieldOfView, blend);
            }

            var pivot = target.position + Vector3.up * framingHeight;
            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            var desired = pivot - rotation * Vector3.forward * framingDistance;

            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, 0.09f);
            transform.rotation = Quaternion.LookRotation(pivot - transform.position, Vector3.up);
        }
    }
}
