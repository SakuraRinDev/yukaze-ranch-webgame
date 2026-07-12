using System.Collections.Generic;
using UnityEngine;

namespace YukazeRanch
{
    public enum RanchInteractionKind
    {
        Hay,
        Fence,
        Pump,
        Cow,
        Door
    }

    public sealed class RanchInteractable : MonoBehaviour
    {
        private static readonly List<RanchInteractable> Registry = new();

        [SerializeField] private RanchInteractionKind kind;
        [SerializeField] private int sequenceIndex;
        [SerializeField] private float holdDuration = 1f;
        [SerializeField] private Transform marker;
        [SerializeField] private Transform completionTarget;
        [SerializeField] private Renderer[] completionRenderers;

        private bool completed;
        private Vector3 markerBasePosition;
        private Quaternion completionStartRotation;
        private Vector3 completionStartScale;

        public RanchInteractionKind Kind => kind;
        public int SequenceIndex => sequenceIndex;
        public float HoldDuration => holdDuration;
        public bool IsCompleted => completed;

        public static RanchInteractable FindClosest(Vector3 position, float radius)
        {
            return FindClosest(position, radius, null);
        }

        public static RanchInteractable FindClosest(Vector3 position, float radius, RanchGameManager game)
        {
            RanchInteractable closest = null;
            RanchInteractable blockedClosest = null;
            var bestDistance = radius * radius;
            var blockedDistance = bestDistance;
            foreach (var candidate in Registry)
            {
                if (candidate == null || candidate.completed || !candidate.isActiveAndEnabled)
                {
                    continue;
                }

                var distance = (candidate.transform.position - position).sqrMagnitude;
                if (game != null && !candidate.CanInteract(game))
                {
                    if (distance < blockedDistance)
                    {
                        blockedDistance = distance;
                        blockedClosest = candidate;
                    }
                    continue;
                }
                if (distance >= bestDistance)
                {
                    continue;
                }

                bestDistance = distance;
                closest = candidate;
            }
            return closest != null ? closest : blockedClosest;
        }

        public static RanchInteractable FindRecommended(RanchGameManager game, Vector3 position)
        {
            RanchInteractable closest = null;
            var bestDistance = float.MaxValue;
            foreach (var candidate in Registry)
            {
                if (candidate == null || candidate.completed || !candidate.isActiveAndEnabled || !candidate.CanInteract(game))
                {
                    continue;
                }

                var distance = (candidate.transform.position - position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    closest = candidate;
                }
            }
            return closest;
        }

        public void Configure(
            RanchInteractionKind interactionKind,
            int index,
            float duration,
            Transform markerTransform,
            Transform visualTarget,
            Renderer[] renderers)
        {
            kind = interactionKind;
            sequenceIndex = index;
            holdDuration = duration;
            marker = markerTransform;
            completionTarget = visualTarget;
            completionRenderers = renderers;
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

        private void Start()
        {
            if (marker != null)
            {
                markerBasePosition = marker.localPosition;
            }
            if (completionTarget != null)
            {
                completionStartRotation = completionTarget.localRotation;
                completionStartScale = completionTarget.localScale;
            }
        }

        private void Update()
        {
            if (marker == null || completed)
            {
                return;
            }

            var time = Time.time + sequenceIndex * 0.41f;
            marker.localPosition = markerBasePosition + Vector3.up * (Mathf.Sin(time * 2.4f) * 0.12f);
            marker.Rotate(0f, 72f * Time.deltaTime, 0f, Space.World);
        }

        public bool CanInteract(RanchGameManager game)
        {
            if (completed || game == null || !game.IsRunning)
            {
                return false;
            }

            return kind switch
            {
                RanchInteractionKind.Cow => game.HayCollected >= game.HayRequired,
                RanchInteractionKind.Door => game.AllChoresComplete,
                _ => true
            };
        }

        public string GetPrompt(RanchGameManager game)
        {
            if (game == null)
            {
                return string.Empty;
            }

            return kind switch
            {
                RanchInteractionKind.Hay => "干し草を拾う",
                RanchInteractionKind.Fence => "壊れた柵を直す",
                RanchInteractionKind.Pump => "風車ポンプで水桶を満たす",
                RanchInteractionKind.Cow when game.HayCollected < game.HayRequired
                    => $"干し草を集めよう  {game.HayCollected}/{game.HayRequired}",
                RanchInteractionKind.Cow => "ムギに干し草をあげる",
                RanchInteractionKind.Door when !game.AllChoresComplete
                    => "残りの仕事を終えてから帰ろう",
                RanchInteractionKind.Door => "小屋の扉を開ける",
                _ => string.Empty
            };
        }

        public string GetObjectiveLabel(RanchGameManager game)
        {
            return kind switch
            {
                RanchInteractionKind.Hay => "干し草を回収",
                RanchInteractionKind.Fence => "柵を修理",
                RanchInteractionKind.Pump => "水桶を満たす",
                RanchInteractionKind.Cow when game != null && game.HayCollected < game.HayRequired => "干し草を集める",
                RanchInteractionKind.Cow => "ムギに餌やり",
                RanchInteractionKind.Door => "小屋の扉へ",
                _ => "次の仕事"
            };
        }

        public void Complete(Color completionColor)
        {
            if (completed)
            {
                return;
            }

            completed = true;
            if (marker != null)
            {
                marker.gameObject.SetActive(false);
            }

            if (kind == RanchInteractionKind.Hay)
            {
                foreach (var renderer in GetComponentsInChildren<Renderer>())
                {
                    renderer.enabled = false;
                }
                return;
            }

            if (completionTarget != null)
            {
                if (kind == RanchInteractionKind.Fence)
                {
                    completionTarget.localRotation = Quaternion.identity;
                }
                else if (kind == RanchInteractionKind.Pump)
                {
                    completionTarget.localScale = new Vector3(
                        completionStartScale.x,
                        Mathf.Max(0.24f, completionStartScale.y * 8f),
                        completionStartScale.z);
                }
                else
                {
                    completionTarget.localRotation = completionStartRotation;
                }
            }

            if (completionRenderers == null)
            {
                return;
            }

            foreach (var targetRenderer in completionRenderers)
            {
                if (targetRenderer == null)
                {
                    continue;
                }
                foreach (var material in targetRenderer.materials)
                {
                    if (material.HasProperty("_BaseColor"))
                    {
                        material.SetColor("_BaseColor", completionColor);
                    }
                    else if (material.HasProperty("_Color"))
                    {
                        material.color = completionColor;
                    }
                }
            }
        }
    }
}
