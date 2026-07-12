using System.Linq;
using UnityEngine;

namespace YukazeRanch
{
    public sealed class RanchCameraFocus : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private RanchHerdAgent[] herd;

        private Vector3 velocity;

        public void Configure(Transform playerTransform, RanchHerdAgent[] sheep)
        {
            player = playerTransform;
            herd = sheep;
            transform.position = player != null ? player.position : Vector3.zero;
        }

        private void Update()
        {
            if (player == null)
            {
                return;
            }

            var active = herd == null
                ? System.Array.Empty<RanchHerdAgent>()
                : herd.Where(agent => agent != null && !agent.Delivered).ToArray();
            var herdCenter = active.Length > 0
                ? active.Aggregate(Vector3.zero, (sum, agent) => sum + agent.transform.position) / active.Length
                : player.position;
            var desired = Vector3.Lerp(player.position, herdCenter, 0.62f);
            var objective = RanchGameManager.Instance?.GetWindTarget();
            if (objective.HasValue)
            {
                desired = Vector3.Lerp(desired, objective.Value, 0.18f);
            }
            desired.y = Mathf.Lerp(player.position.y, herdCenter.y, 0.5f);
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, 0.48f);
        }
    }
}
