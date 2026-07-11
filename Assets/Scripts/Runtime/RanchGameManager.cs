using System.Collections;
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
        [SerializeField] private Light sun;
        [SerializeField] private float dayLengthSeconds = 180f;
        [SerializeField] private float flowWindowSeconds = 16f;

        private float timeRemaining;
        private bool fenceFixed;
        private bool troughFilled;
        private bool cowFed;
        private bool homeReached;
        private bool failed;
        private float flowTimeRemaining;
        private int score;
        private int flow;
        private int bestFlow;
        private int sunDrops;
        private int bestScore;
        private Transform homeTarget;

        public int HayCollected { get; private set; }
        public int HayRequired => 3;
        public int Score => score;
        public int Flow => flow;
        public int SunDrops => sunDrops;
        public int SunDropTotal => 6;
        public bool FenceFixed => fenceFixed;
        public bool TroughFilled => troughFilled;
        public bool CowFed => cowFed;
        public bool DoorOpen => barnDoor != null && barnDoor.IsOpen;
        public bool AllChoresComplete => fenceFixed && troughFilled && cowFed;
        public bool IsRunning => !homeReached && !failed;
        public float TimeRemaining => timeRemaining;
        public float DayProgress => 1f - Mathf.Clamp01(timeRemaining / dayLengthSeconds);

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

        private void Awake()
        {
            Instance = this;
            timeRemaining = dayLengthSeconds;
            QualitySettings.shadows = ShadowQuality.Disable;
            Shader.SetGlobalColor("_YukazeTint", Color.white);
            bestScore = PlayerPrefs.GetInt("YukazeRanchBestScore", 0);
        }

        private void Start()
        {
            timeRemaining = dayLengthSeconds;
            homeTarget = GameObject.Find("Home Interior Trigger")?.transform;
            hud?.SetGame(this);
            hud?.ShowMessage("順路を選び、FLOWをつないで日暮れまでに帰ろう", 4.5f);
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

        public void CompleteInteraction(RanchInteractable target)
        {
            if (target == null || !target.CanInteract(this))
            {
                return;
            }

            var doneColor = new Color(0.54f, 0.72f, 0.45f, 1f);
            var basePoints = 0;
            var rewardLabel = target.GetObjectiveLabel(this);
            switch (target.Kind)
            {
                case RanchInteractionKind.Hay:
                    basePoints = 120;
                    HayCollected = Mathf.Min(HayRequired, HayCollected + 1);
                    target.Complete(doneColor);
                    hud?.ShowMessage($"干し草を拾った  {HayCollected}/{HayRequired}", 2.2f);
                    break;
                case RanchInteractionKind.Fence:
                    basePoints = 340;
                    fenceFixed = true;
                    target.Complete(doneColor);
                    hud?.ShowMessage("柵を直した。これで子牛も安心。", 2.8f);
                    break;
                case RanchInteractionKind.Pump:
                    basePoints = 340;
                    troughFilled = true;
                    target.Complete(new Color(0.34f, 0.66f, 0.76f, 1f));
                    hud?.ShowMessage("水桶がいっぱいになった。", 2.8f);
                    break;
                case RanchInteractionKind.Cow:
                    basePoints = 460;
                    cowFed = true;
                    target.Complete(doneColor);
                    hud?.ShowMessage("ムギは落ち着いた。そろそろ家へ帰ろう。", 3.2f);
                    break;
                case RanchInteractionKind.Door:
                    basePoints = 180;
                    target.Complete(doneColor);
                    barnDoor?.Open();
                    hud?.ShowMessage("扉が開いた。小屋の中へ入ろう。", 3f);
                    break;
            }

            AwardFlow(basePoints, rewardLabel);

            if (AllChoresComplete && !DoorOpen)
            {
                hud?.ShowMessage("仕事は全部おしまい。灯りのついた小屋へ。", 4f);
            }
            UpdateHud();
        }

        public void ReachHome()
        {
            if (!IsRunning || !AllChoresComplete || !DoorOpen)
            {
                return;
            }

            homeReached = true;
            player?.SetControlEnabled(false);
            var timeBonus = Mathf.RoundToInt(timeRemaining * 12f);
            score += 800 + timeBonus;
            var grade = GetGrade(score);
            var newBest = score > bestScore;
            if (newBest)
            {
                bestScore = score;
                PlayerPrefs.SetInt("YukazeRanchBestScore", bestScore);
                PlayerPrefs.Save();
            }
            hud?.ShowWin(score, timeRemaining, grade, bestScore, bestFlow, sunDrops, SunDropTotal, newBest);
            RanchFeedback.PlayWin();
            StartCoroutine(SettleCamera());
        }

        public void CollectSunDrop(RanchBonusPickup pickup)
        {
            if (!IsRunning || pickup == null || !pickup.TryCollect())
            {
                return;
            }

            sunDrops = Mathf.Min(SunDropTotal, sunDrops + 1);
            if (flow <= 0)
            {
                flow = 1;
            }
            flowTimeRemaining = Mathf.Max(flowTimeRemaining, 8f);
            bestFlow = Mathf.Max(bestFlow, flow);
            var points = 100 + Mathf.Max(0, flow - 1) * 20;
            score += points;
            timeRemaining = Mathf.Min(dayLengthSeconds + 12f, timeRemaining + 2f);
            hud?.ShowReward(points, flow, "夕光 +2秒");
            hud?.ShowMessage($"夕光を集めた  {sunDrops}/{SunDropTotal}", 1.6f);
            RanchFeedback.PlayPickup();
            UpdateHud();
        }

        public void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void FailDay()
        {
            failed = true;
            player?.SetControlEnabled(false);
            hud?.ShowFail();
        }

        private void UpdateHud()
        {
            hud?.SetTimer(timeRemaining);
            hud?.SetChecklist(HayCollected, HayRequired, fenceFixed, troughFilled, cowFed, homeReached, sunDrops, SunDropTotal);
            hud?.SetRunStats(score, flow, flowTimeRemaining / Mathf.Max(0.01f, flowWindowSeconds));

            if (player == null)
            {
                return;
            }
            var objective = RanchInteractable.FindRecommended(this, player.transform.position);
            if (objective != null)
            {
                hud?.SetObjective(objective.transform, objective.GetObjectiveLabel(this), player.transform.position, Camera.main);
            }
            else if (AllChoresComplete && DoorOpen && !homeReached)
            {
                hud?.SetObjective(homeTarget, "小屋へ入る", player.transform.position, Camera.main);
            }
            else
            {
                hud?.HideObjective();
            }
        }

        private void AwardFlow(int basePoints, string label)
        {
            flow = flowTimeRemaining > 0f ? Mathf.Min(8, flow + 1) : 1;
            flowTimeRemaining = flowWindowSeconds;
            bestFlow = Mathf.Max(bestFlow, flow);
            var multiplier = 1f + (flow - 1) * 0.22f;
            var points = Mathf.RoundToInt(basePoints * multiplier);
            score += points;
            hud?.ShowReward(points, flow, label);
            RanchFeedback.PlayTask(flow);
        }

        private static string GetGrade(int finalScore)
        {
            if (finalScore >= 6000) return "S";
            if (finalScore >= 5000) return "A";
            if (finalScore >= 4000) return "B";
            return "C";
        }

        private void UpdateDaylight()
        {
            var progress = DayProgress;
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(
                    Mathf.Lerp(34f, 12f, progress),
                    Mathf.Lerp(-38f, -12f, progress),
                    0f);
                sun.color = Color.Lerp(
                    new Color(1f, 0.89f, 0.70f),
                    new Color(1f, 0.47f, 0.28f),
                    progress);
                sun.intensity = Mathf.Lerp(1.25f, 0.52f, progress);
            }

            RenderSettings.fogColor = Color.Lerp(
                new Color(0.70f, 0.63f, 0.57f),
                new Color(0.20f, 0.16f, 0.24f),
                progress);
            Shader.SetGlobalColor(
                "_YukazeTint",
                Color.Lerp(Color.white, new Color(1f, 0.72f, 0.58f, 1f), progress * 0.45f));
        }

        private IEnumerator SettleCamera()
        {
            yield return new WaitForSeconds(0.8f);
            if (Camera.main != null)
            {
                Camera.main.fieldOfView = 48f;
            }
        }
    }
}
