using UnityEngine;

namespace YukazeRanch
{
    public sealed class RanchBonusPickup : MonoBehaviour
    {
        [SerializeField] private int pickupIndex;
        [SerializeField] private Transform visual;

        private Vector3 basePosition;
        private bool collected;

        public void Configure(int index, Transform visualTransform)
        {
            pickupIndex = index;
            visual = visualTransform;
        }

        private void Start()
        {
            if (visual != null)
            {
                basePosition = visual.localPosition;
            }
        }

        private void Update()
        {
            if (collected || visual == null)
            {
                return;
            }

            var time = Time.time + pickupIndex * 0.73f;
            visual.localPosition = basePosition + Vector3.up * (Mathf.Sin(time * 2.8f) * 0.16f);
            visual.Rotate(30f * Time.deltaTime, 82f * Time.deltaTime, 18f * Time.deltaTime, Space.World);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<RanchPlayerController>() != null)
            {
                RanchGameManager.Instance?.CollectSunDrop(this);
            }
        }

        public bool TryCollect()
        {
            if (collected)
            {
                return false;
            }

            collected = true;
            var trigger = GetComponent<Collider>();
            if (trigger != null)
            {
                trigger.enabled = false;
            }
            if (visual != null)
            {
                visual.gameObject.SetActive(false);
            }
            return true;
        }
    }
}
