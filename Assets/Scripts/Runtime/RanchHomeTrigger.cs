using UnityEngine;

namespace YukazeRanch
{
    public sealed class RanchHomeTrigger : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<RanchPlayerController>() != null)
            {
                RanchGameManager.Instance?.ReachHome();
            }
        }
    }
}
