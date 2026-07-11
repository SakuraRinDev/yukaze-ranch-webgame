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

        private float timeRemaining;
        private bool fenceFixed;
        private bool troughFilled;
        private bool cowFed;
        private bool homeReached;
        private bool failed;

        public int HayCollected { get; private set; }
        public int HayRequired => 3;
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
        }

        private void Start()
        {
            timeRemaining = dayLengthSeconds;
            hud?.SetGame(this);
            hud?.ShowMessage("日暮れまでに3つの仕事を終えて、小屋へ帰ろう", 5f);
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
            switch (target.Kind)
            {
                case RanchInteractionKind.Hay:
                    HayCollected = Mathf.Min(HayRequired, HayCollected + 1);
                    target.Complete(doneColor);
                    hud?.ShowMessage($"干し草を拾った  {HayCollected}/{HayRequired}", 2.2f);
                    break;
                case RanchInteractionKind.Fence:
                    fenceFixed = true;
                    target.Complete(doneColor);
                    hud?.ShowMessage("柵を直した。これで子牛も安心。", 2.8f);
                    break;
                case RanchInteractionKind.Pump:
                    troughFilled = true;
                    target.Complete(new Color(0.34f, 0.66f, 0.76f, 1f));
                    hud?.ShowMessage("水桶がいっぱいになった。", 2.8f);
                    break;
                case RanchInteractionKind.Cow:
                    cowFed = true;
                    target.Complete(doneColor);
                    hud?.ShowMessage("ムギは落ち着いた。そろそろ家へ帰ろう。", 3.2f);
                    break;
                case RanchInteractionKind.Door:
                    target.Complete(doneColor);
                    barnDoor?.Open();
                    hud?.ShowMessage("扉が開いた。小屋の中へ入ろう。", 3f);
                    break;
            }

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
            var score = 1000 + Mathf.RoundToInt(timeRemaining * 10f);
            hud?.ShowWin(score, timeRemaining);
            StartCoroutine(SettleCamera());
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
            hud?.SetChecklist(HayCollected, HayRequired, fenceFixed, troughFilled, cowFed, homeReached);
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
                new Color(0.52f, 0.68f, 0.76f),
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
