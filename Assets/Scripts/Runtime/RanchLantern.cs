using System.Collections;
using UnityEngine;

namespace YukazeRanch
{
    public sealed class RanchLantern : MonoBehaviour
    {
        [SerializeField] private Renderer glowRenderer;
        [SerializeField] private Light glowLight;
        [SerializeField] private float triggerRadius = 1.55f;
        [SerializeField] private int routeIndex;

        private MaterialPropertyBlock properties;
        private Vector3 baseScale;

        public bool IsLit { get; private set; }
        public int RouteIndex => routeIndex;

        public void Configure(Renderer renderer, Light pointLight, int index, float radius = 1.55f)
        {
            glowRenderer = renderer;
            glowLight = pointLight;
            routeIndex = index;
            triggerRadius = radius;
        }

        private void Awake()
        {
            properties = new MaterialPropertyBlock();
            baseScale = transform.localScale;
            SetVisual(false, 0f);
        }

        public bool TryIgnite(Vector3 worldPosition)
        {
            var flatDelta = worldPosition - transform.position;
            flatDelta.y = 0f;
            if (IsLit || flatDelta.sqrMagnitude > triggerRadius * triggerRadius)
            {
                return false;
            }

            IsLit = true;
            StartCoroutine(IgniteRoutine());
            RanchGameManager.Instance?.RegisterLantern(this);
            return true;
        }

        private IEnumerator IgniteRoutine()
        {
            RanchFeedback.PlayPickup();
            var elapsed = 0f;
            while (elapsed < 0.38f)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / 0.38f);
                var pulse = Mathf.Sin(t * Mathf.PI);
                transform.localScale = baseScale * (1f + pulse * 0.16f);
                SetVisual(true, Mathf.Lerp(0f, 1f, t));
                yield return null;
            }
            transform.localScale = baseScale;
            SetVisual(true, 1f);
        }

        private void SetVisual(bool lit, float amount)
        {
            if (glowRenderer != null)
            {
                glowRenderer.GetPropertyBlock(properties);
                properties.SetColor("_BaseColor", Color.Lerp(
                    new Color(0.22f, 0.18f, 0.12f, 1f),
                    new Color(1f, 0.52f, 0.14f, 1f),
                    amount));
                properties.SetFloat("_Brightness", Mathf.Lerp(0.32f, 2.4f, amount));
                glowRenderer.SetPropertyBlock(properties);
            }
            if (glowLight != null)
            {
                glowLight.enabled = lit;
                glowLight.intensity = Mathf.Lerp(0f, 2.2f, amount);
            }
        }
    }
}
