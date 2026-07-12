using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YukazeRanch
{
    public sealed class RanchWindSystem : MonoBehaviour
    {
        public static RanchWindSystem Instance { get; private set; }

        [SerializeField] private Camera worldCamera;
        [SerializeField] private RanchPlayerController player;
        [SerializeField] private RanchHud hud;
        [SerializeField] private LineRenderer windLine;
        [SerializeField] private Transform spirit;
        [SerializeField] private float maxWorldRadius = 15f;
        [SerializeField] private float chargeRegeneration = 0.17f;

        private readonly List<Vector3> stroke = new();
        private RanchHerdAgent[] herd = System.Array.Empty<RanchHerdAgent>();
        private RanchLantern[] lanterns = System.Array.Empty<RanchLantern>();
        private bool drawing;
        private float charge = 1f;
        private float lineLife;
        private float spiritDistance;
        private float spiritPathLength;
        private bool spiritActive;

        public float Charge => charge;
        public bool IsDrawing => drawing;

        public void Configure(
            Camera camera,
            RanchPlayerController ranchPlayer,
            RanchHud ranchHud,
            LineRenderer line,
            Transform lightSpirit)
        {
            worldCamera = camera;
            player = ranchPlayer;
            hud = ranchHud;
            windLine = line;
            spirit = lightSpirit;
        }

        private void Awake()
        {
            Instance = this;
            if (windLine != null)
            {
                windLine.positionCount = 0;
            }
            if (spirit != null)
            {
                spirit.gameObject.SetActive(false);
            }
        }

        private void Start()
        {
            herd = FindObjectsByType<RanchHerdAgent>(FindObjectsSortMode.None)
                .OrderBy(agent => agent.name)
                .ToArray();
            lanterns = FindObjectsByType<RanchLantern>(FindObjectsSortMode.None)
                .OrderBy(lantern => lantern.RouteIndex)
                .ToArray();
        }

        private void Update()
        {
            if (RanchGameManager.Instance == null || !RanchGameManager.Instance.IsRunning)
            {
                return;
            }

            charge = Mathf.MoveTowards(charge, 1f, chargeRegeneration * Time.deltaTime);
            hud?.SetWindCharge(charge);
            UpdateLine();
            UpdateSpirit();

            if (Input.GetKeyDown(KeyCode.Space))
            {
                PulseTowardObjective();
            }
        }

        public void BeginStroke(Vector2 screenPosition)
        {
            RanchTouchInput.MarkTouch();
            if (charge < 0.12f || !TryProject(screenPosition, out var worldPoint))
            {
                return;
            }

            drawing = true;
            stroke.Clear();
            stroke.Add(worldPoint);
            RefreshLine();
        }

        public void ContinueStroke(Vector2 screenPosition)
        {
            if (!drawing || !TryProject(screenPosition, out var worldPoint))
            {
                return;
            }
            if (stroke.Count > 0 && Vector3.Distance(stroke[^1], worldPoint) < 0.38f)
            {
                return;
            }
            if (stroke.Count >= 52)
            {
                EndStroke();
                return;
            }
            stroke.Add(worldPoint);
            RefreshLine();
        }

        public void EndStroke()
        {
            if (!drawing)
            {
                return;
            }
            drawing = false;
            if (stroke.Count < 2)
            {
                stroke.Clear();
                RefreshLine();
                return;
            }
            CommitStroke();
        }

        public void PulseTowardObjective()
        {
            if (charge < 0.2f || RanchGameManager.Instance == null || !RanchGameManager.Instance.IsRunning)
            {
                return;
            }

            var target = RanchGameManager.Instance.GetWindTarget();
            if (!target.HasValue)
            {
                return;
            }

            var available = herd.Where(agent => !agent.Delivered).ToArray();
            var start = available.Length > 0
                ? available.Aggregate(Vector3.zero, (sum, agent) => sum + agent.transform.position) / available.Length
                : player != null ? player.transform.position : transform.position;
            var end = target.Value;
            start.y = end.y = 0.2f;
            var delta = end - start;
            var side = Vector3.Cross(Vector3.up, delta.normalized) * Mathf.Min(3.2f, delta.magnitude * 0.22f);
            var control = Vector3.Lerp(start, end, 0.5f) + side;
            stroke.Clear();
            const int segments = 18;
            for (var index = 0; index <= segments; index++)
            {
                var t = index / (float)segments;
                var oneMinus = 1f - t;
                stroke.Add(oneMinus * oneMinus * start + 2f * oneMinus * t * control + t * t * end);
            }
            drawing = false;
            CommitStroke();
        }

        private void CommitStroke()
        {
            var length = CalculateLength(stroke);
            var cost = Mathf.Clamp(0.18f + length * 0.012f, 0.18f, 0.48f);
            var energy = Mathf.Clamp01(charge / Mathf.Max(cost, 0.01f));
            charge = Mathf.Max(0f, charge - cost);

            var first = stroke[0];
            var affected = herd
                .Where(agent => !agent.Delivered)
                .OrderBy(agent => Vector3.SqrMagnitude(agent.transform.position - first))
                .Take(6)
                .ToArray();
            foreach (var agent in affected)
            {
                agent.Follow(stroke, energy);
            }

            spiritDistance = 0f;
            spiritPathLength = Mathf.Max(0.01f, length);
            spiritActive = true;
            lineLife = 2.8f;
            if (spirit != null)
            {
                spirit.gameObject.SetActive(true);
                spirit.position = stroke[0] + Vector3.up * 0.55f;
            }
            RanchWindReactive.Gust(first, 24f, Mathf.Lerp(0.55f, 1f, energy));
            RanchGameManager.Instance.RegisterWindStroke(length, affected.Length);
            RefreshLine();
        }

        private void UpdateSpirit()
        {
            if (!spiritActive || stroke.Count < 2)
            {
                return;
            }

            spiritDistance += Time.deltaTime * Mathf.Lerp(6.4f, 9.2f, charge);
            var t = Mathf.Clamp01(spiritDistance / spiritPathLength);
            var position = SamplePath(t) + Vector3.up * (0.48f + Mathf.Sin(Time.time * 12f) * 0.08f);
            if (spirit != null)
            {
                spirit.position = position;
                spirit.Rotate(Vector3.up, 140f * Time.deltaTime, Space.World);
            }
            foreach (var lantern in lanterns)
            {
                lantern.TryIgnite(position);
            }
            if (t >= 1f)
            {
                spiritActive = false;
                if (spirit != null)
                {
                    spirit.gameObject.SetActive(false);
                }
            }
        }

        private Vector3 SamplePath(float normalized)
        {
            var scaled = normalized * (stroke.Count - 1);
            var index = Mathf.Clamp(Mathf.FloorToInt(scaled), 0, stroke.Count - 2);
            return Vector3.Lerp(stroke[index], stroke[index + 1], scaled - index);
        }

        private void UpdateLine()
        {
            if (drawing || windLine == null || windLine.positionCount == 0)
            {
                return;
            }
            lineLife = Mathf.Max(0f, lineLife - Time.deltaTime);
            var alpha = Mathf.Clamp01(lineLife / 0.65f);
            var start = new Color(1f, 0.92f, 0.48f, alpha * 0.92f);
            var end = new Color(0.48f, 1f, 0.78f, alpha * 0.16f);
            windLine.startColor = start;
            windLine.endColor = end;
            if (lineLife <= 0f)
            {
                windLine.positionCount = 0;
            }
        }

        private void RefreshLine()
        {
            if (windLine == null)
            {
                return;
            }
            windLine.positionCount = stroke.Count;
            for (var index = 0; index < stroke.Count; index++)
            {
                windLine.SetPosition(index, stroke[index] + Vector3.up * 0.34f);
            }
            windLine.startColor = new Color(1f, 0.92f, 0.48f, 0.95f);
            windLine.endColor = new Color(0.48f, 1f, 0.78f, 0.42f);
        }

        private bool TryProject(Vector2 screenPosition, out Vector3 point)
        {
            point = default;
            if (worldCamera == null)
            {
                return false;
            }
            var ray = worldCamera.ScreenPointToRay(screenPosition);
            var plane = new Plane(Vector3.up, new Vector3(0f, 0.18f, 0f));
            if (!plane.Raycast(ray, out var distance))
            {
                return false;
            }
            point = ray.GetPoint(distance);
            var flat = new Vector2(point.x, point.z);
            if (flat.magnitude > maxWorldRadius)
            {
                flat = flat.normalized * maxWorldRadius;
                point.x = flat.x;
                point.z = flat.y;
            }
            point.y = 0.2f;
            return true;
        }

        private static float CalculateLength(IReadOnlyList<Vector3> points)
        {
            var length = 0f;
            for (var index = 1; index < points.Count; index++)
            {
                length += Vector3.Distance(points[index - 1], points[index]);
            }
            return length;
        }
    }
}
