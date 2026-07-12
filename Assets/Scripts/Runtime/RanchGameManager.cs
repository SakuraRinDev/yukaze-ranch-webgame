using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YukazeRanch
{
    public sealed class RanchGameManager : MonoBehaviour
    {
        public static RanchGameManager Instance { get; private set; }

        [SerializeField] private RanchHud hud;
        [SerializeField] private RanchPlayerController player;
        [SerializeField] private RanchDoorController barnDoor;
        [SerializeField] private RanchWindSystem windSystem;
        [SerializeField] private RanchHerdGate herdGate;
        [SerializeField] private Light sun;
        [SerializeField] private float dayLengthSeconds = 150f;
        [SerializeField] private float flowWindowSeconds = 9f;

        private RanchLantern[] lanterns = System.Array.Empty<RanchLantern>();
        private RanchHerdAgent[] herd = System.Array.Empty<RanchHerdAgent>();
        private float timeRemaining;
        private float flowTimeRemaining;
        private bool finished;
        private bool failed;
        private int score;
        private int flow;
        private int bestFlow;
        private int lanternsLit;
        private int sheepHome;
        private int windStrokes;
        private int bestScore;

        public int Score => score;
        public int Flow => flow;
        public int LanternsLit => lanternsLit;
        public int LanternTotal => lanterns.Length;
        public int SheepHome => sheepHome;
        public int SheepTotal => herd.Length;
        public bool AllLanternsLit => LanternTotal > 0 && lanternsLit >= LanternTotal;
        public bool IsRunning => !finished && !failed;
        public float TimeRemaining => timeRemaining;
        public float DayProgress => 1f - Mathf.Clamp01(timeRemaining / Mathf.Max(1f, dayLengthSeconds));

        // Compatibility for the retired chore interactables kept in the project.
        public int HayCollected => 0;
        public int HayRequired => 3;
        public bool FenceFixed => false;
        public bool TroughFilled => false;
        public bool CowFed => false;
        public bool DoorOpen => barnDoor != null && barnDoor.IsOpen;
        public bool AllChoresComplete => false;
        public int SunDrops => 0;
        public int SunDropTotal => 0;

        public void Configure(
            RanchHud ranchHud,
            RanchPlayerController ranchPlayer,
            RanchDoorController door,
            Light directionalLight,
            float duration)
        {
            hud = ranchHud;
            player = ranchPlayer;
            barnDoor = door;
            sun = directionalLight;
            dayLengthSeconds = duration;
        }

        public void ConfigureWindlit(
            RanchWindSystem system,
            RanchHerdGate gate,
            RanchLantern[] routeLanterns,
            RanchHerdAgent[] sheep)
        {
            windSystem = system;
            herdGate = gate;
            lanterns = routeLanterns ?? System.Array.Empty<RanchLantern>();
            herd = sheep ?? System.Array.Empty<RanchHerdAgent>();
        }

        private void Awake()
        {
            Instance = this;
            timeRemaining = dayLengthSeconds;
            QualitySettings.shadows = ShadowQuality.Disable;
            Shader.SetGlobalColor("_YukazeTint", Color.white);
            bestScore = PlayerPrefs.GetInt("YukazeWindlitBestScore", 0);
        }

        private void Start()
        {
            if (lanterns.Length == 0)
            {
                lanterns = FindObjectsByType<RanchLantern>(FindObjectsSortMode.None)
                    .OrderBy(lantern => lantern.RouteIndex)
                    .ToArray();
            }
            if (herd.Length == 0)
            {
                herd = FindObjectsByType<RanchHerdAgent>(FindObjectsSortMode.None);
            }

            timeRemaining = dayLengthSeconds;
            hud?.SetGame(this);
            hud?.ShowMessage("画面をなぞって風の道を描こう。風ボタンなら次の灯りまでひと吹き。", 5.5f);
            UpdateHud();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                Restart();
                return;
            }
            if (!IsRunning)
            {
                return;
            }

            timeRemaining = Mathf.Max(0f, timeRemaining - Time.deltaTime);
            if (flow > 0)
            {
                flowTimeRemaining = Mathf.Max(0f, flowTimeRemaining - Time.deltaTime);
                if (flowTimeRemaining <= 0f)
                {
                    flow = 0;
                }
            }
            UpdateDaylight();
            UpdateHud();
            if (timeRemaining <= 0f)
            {
                FailDay();
            }
        }

        public void RegisterWindStroke(float pathLength, int affectedSheep)
        {
            if (!IsRunning)
            {
                return;
            }
            windStrokes++;
            var precision = Mathf.Clamp01(1f - Mathf.Abs(pathLength - 8f) / 18f);
            score += Mathf.RoundToInt(20f + affectedSheep * 7f + precision * 35f);
        }

        public void RegisterLantern(RanchLantern lantern)
        {
            if (!IsRunning || lantern == null)
            {
                return;
            }
            lanternsLit = Mathf.Min(LanternTotal, lanternsLit + 1);
            AwardFlow(220, $"灯り {lanternsLit}/{LanternTotal}");
            timeRemaining = Mathf.Min(dayLengthSeconds + 12f, timeRemaining + 2.5f);
            hud?.ShowMessage(
                AllLanternsLit ? "灯りの道がつながった。風で羊を門まで導こう。" : "風が灯りを運んだ。次の灯りへ。",
                2.4f);
        }

        public void RegisterSheep(RanchHerdAgent agent)
        {
            if (!IsRunning || agent == null)
            {
                return;
            }
            sheepHome = Mathf.Min(SheepTotal, sheepHome + 1);
            AwardFlow(360, $"ひつじ {sheepHome}/{SheepTotal}");
            hud?.ShowMessage(sheepHome >= SheepTotal ? "みんな帰ってきた。" : "一匹、門をくぐった。", 2.2f);
            if (AllLanternsLit && SheepTotal > 0 && sheepHome >= SheepTotal)
            {
                CompleteEvening();
            }
        }

        public Vector3? GetWindTarget()
        {
            var next = lanterns
                .Where(lantern => lantern != null && !lantern.IsLit)
                .OrderBy(lantern => lantern.RouteIndex)
                .FirstOrDefault();
            if (next != null)
            {
                return next.transform.position;
            }
            if (herdGate != null && sheepHome < SheepTotal)
            {
                return herdGate.transform.position;
            }
            return null;
        }

        public void CompleteInteraction(RanchInteractable target)
        {
            // The legacy chores are no longer part of the generated Windlit scene.
        }

        public void CollectSunDrop(RanchBonusPickup pickup)
        {
            if (pickup != null && pickup.TryCollect())
            {
                score += 80;
            }
        }

        public void ReachHome()
        {
            if (AllLanternsLit && sheepHome >= SheepTotal)
            {
                CompleteEvening();
            }
        }

        public void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void AwardFlow(int basePoints, string label)
        {
            flow = flowTimeRemaining > 0f ? Mathf.Min(8, flow + 1) : 1;
            flowTimeRemaining = flowWindowSeconds;
            bestFlow = Mathf.Max(bestFlow, flow);
            var points = Mathf.RoundToInt(basePoints * (1f + (flow - 1) * 0.18f));
            score += points;
            hud?.ShowReward(points, flow, label);
            RanchFeedback.PlayTask(flow);
        }

        private void CompleteEvening()
        {
            if (!IsRunning)
            {
                return;
            }
            finished = true;
            player?.SetControlEnabled(false);
            var timeBonus = Mathf.RoundToInt(timeRemaining * 9f);
            var efficiencyBonus = Mathf.Max(0, 1200 - windStrokes * 55);
            score += timeBonus + efficiencyBonus;
            var grade = GetGrade(score);
            var newBest = score > bestScore;
            if (newBest)
            {
                bestScore = score;
                PlayerPrefs.SetInt("YukazeWindlitBestScore", bestScore);
                PlayerPrefs.Save();
            }
            hud?.ShowWindlitWin(score, timeRemaining, grade, bestScore, bestFlow, windStrokes, newBest);
            RanchFeedback.PlayWin();
            StartCoroutine(SettleCamera());
        }

        private void FailDay()
        {
            failed = true;
            player?.SetControlEnabled(false);
            hud?.ShowWindlitFail(lanternsLit, LanternTotal, sheepHome, SheepTotal);
        }

        private void UpdateHud()
        {
            hud?.SetTimer(timeRemaining);
            hud?.SetWindlitStatus(sheepHome, SheepTotal, lanternsLit, LanternTotal, score, flow, flowTimeRemaining / Mathf.Max(0.01f, flowWindowSeconds));
            if (windSystem != null)
            {
                hud?.SetWindCharge(windSystem.Charge);
            }
        }

        private void UpdateDaylight()
        {
            var progress = DayProgress;
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(
                    Mathf.Lerp(28f, 8f, progress),
                    Mathf.Lerp(-42f, -8f, progress),
                    0f);
                sun.color = Color.Lerp(
                    new Color(1f, 0.86f, 0.66f),
                    new Color(0.82f, 0.38f, 0.34f),
                    progress);
                sun.intensity = Mathf.Lerp(1.18f, 0.42f, progress);
            }

            RenderSettings.fogColor = Color.Lerp(
                new Color(0.57f, 0.63f, 0.59f),
                new Color(0.10f, 0.16f, 0.24f),
                progress);
            RenderSettings.fogDensity = Mathf.Lerp(0.0035f, 0.0085f, progress);
            if (RenderSettings.skybox != null)
            {
                RenderSettings.skybox.SetColor("_ZenithColor", Color.Lerp(
                    new Color(0.18f, 0.42f, 0.56f),
                    new Color(0.05f, 0.10f, 0.20f), progress));
                RenderSettings.skybox.SetColor("_UpperColor", Color.Lerp(
                    new Color(0.42f, 0.66f, 0.68f),
                    new Color(0.20f, 0.22f, 0.40f), progress));
                RenderSettings.skybox.SetColor("_HorizonColor", Color.Lerp(
                    new Color(1f, 0.64f, 0.40f),
                    new Color(0.87f, 0.35f, 0.31f), progress));
                RenderSettings.skybox.SetFloat("_Exposure", Mathf.Lerp(1.0f, 0.72f, progress));
            }
            Shader.SetGlobalColor(
                "_YukazeTint",
                Color.Lerp(Color.white, new Color(0.90f, 0.72f, 0.78f, 1f), progress * 0.34f));
        }

        private static string GetGrade(int finalScore)
        {
            if (finalScore >= 6200) return "S";
            if (finalScore >= 5000) return "A";
            if (finalScore >= 3900) return "B";
            return "C";
        }

        private IEnumerator SettleCamera()
        {
            yield return new WaitForSeconds(0.6f);
            if (Camera.main != null)
            {
                Camera.main.fieldOfView = 50f;
            }
        }
    }
}
