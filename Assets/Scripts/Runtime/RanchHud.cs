using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace YukazeRanch
{
    public sealed class RanchHud : MonoBehaviour
    {
        [SerializeField] private Text timerText;
        [SerializeField] private Text checklistText;
        [SerializeField] private GameObject promptPanel;
        [SerializeField] private Text promptText;
        [SerializeField] private Image promptProgress;
        [SerializeField] private Text messageText;
        [SerializeField] private CanvasGroup messageGroup;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultTitle;
        [SerializeField] private Text resultBody;
        [SerializeField] private GameObject touchControls;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text flowText;
        [SerializeField] private Image flowProgress;
        [SerializeField] private RectTransform objectiveIndicator;
        [SerializeField] private RectTransform objectiveArrow;
        [SerializeField] private Text objectiveText;
        [SerializeField] private Text rewardText;
        [SerializeField] private CanvasGroup rewardGroup;
        [SerializeField] private Image dashCooldownFill;
        [SerializeField] private Text dashLabel;

        private RanchGameManager game;
        private Coroutine messageRoutine;
        private Coroutine rewardRoutine;
        private bool touchMode;
        private float objectiveSuppressedUntil;
        private int lastScreenWidth;
        private int lastScreenHeight;

        public void Configure(
            Text timer,
            Text checklist,
            GameObject promptRoot,
            Text prompt,
            Image progress,
            Text message,
            CanvasGroup messageCanvasGroup,
            GameObject resultRoot,
            Text title,
            Text body,
            GameObject touchRoot,
            Text score,
            Text flow,
            Image flowBar,
            RectTransform objectiveRoot,
            RectTransform arrow,
            Text objectiveLabel,
            Text reward,
            CanvasGroup rewardCanvasGroup,
            Image dashFill)
        {
            timerText = timer;
            checklistText = checklist;
            promptPanel = promptRoot;
            promptText = prompt;
            promptProgress = progress;
            messageText = message;
            messageGroup = messageCanvasGroup;
            resultPanel = resultRoot;
            resultTitle = title;
            resultBody = body;
            touchControls = touchRoot;
            scoreText = score;
            flowText = flow;
            flowProgress = flowBar;
            objectiveIndicator = objectiveRoot;
            objectiveArrow = arrow;
            objectiveText = objectiveLabel;
            rewardText = reward;
            rewardGroup = rewardCanvasGroup;
            dashCooldownFill = dashFill;
        }

        public void SetGame(RanchGameManager manager)
        {
            game = manager;
        }

        private void Start()
        {
            HidePrompt();
            HideObjective();
            if (rewardGroup != null)
            {
                rewardGroup.alpha = 0f;
            }
            if (resultPanel != null)
            {
                resultPanel.SetActive(false);
            }
            if (touchControls != null)
            {
                touchMode = Application.isMobilePlatform || Input.touchSupported || Screen.width < 900;
                touchControls.SetActive(touchMode);
                var dashLabelTransform = touchControls.transform.Find("Sprint/Label");
                dashLabel = dashLabelTransform != null ? dashLabelTransform.GetComponent<Text>() : null;
                ApplyResponsiveLayout(touchMode, touchMode && Screen.height > Screen.width);
            }
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
        }

        private void Update()
        {
            if (Screen.width == lastScreenWidth && Screen.height == lastScreenHeight)
            {
                return;
            }

            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            ApplyResponsiveLayout(touchMode, touchMode && Screen.height > Screen.width);
        }

        private void ApplyResponsiveLayout(bool touchLayout, bool compactPortrait)
        {
            var keyboardHelp = transform.Find("Controls");
            if (keyboardHelp != null)
            {
                keyboardHelp.gameObject.SetActive(!touchLayout);
            }

            var scaler = GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.referenceResolution = compactPortrait
                    ? new Vector2(720f, 1280f)
                    : touchLayout ? new Vector2(1280f, 720f) : new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }

            if (!compactPortrait)
            {
                SetRect(checklistText != null ? checklistText.transform.parent as RectTransform : null, new Vector2(24f, -24f), new Vector2(420f, 238f));
                SetRect(timerText != null ? timerText.transform.parent as RectTransform : null, new Vector2(-24f, -24f), new Vector2(220f, 84f));
                SetRect(scoreText != null ? scoreText.transform.parent as RectTransform : null, new Vector2(-24f, -126f), new Vector2(220f, 94f));
                SetRect(promptPanel != null ? promptPanel.GetComponent<RectTransform>() : null, new Vector2(0f, 72f), new Vector2(620f, 86f));
                SetRect(messageText != null ? messageText.transform.parent as RectTransform : null, new Vector2(0f, -132f), new Vector2(720f, 58f));
                return;
            }

            SetRect(checklistText != null ? checklistText.transform.parent as RectTransform : null, new Vector2(18f, -18f), new Vector2(430f, 106f));
            SetRect(timerText != null ? timerText.transform.parent as RectTransform : null, new Vector2(-18f, -72f), new Vector2(176f, 76f));
            SetRect(scoreText != null ? scoreText.transform.parent as RectTransform : null, new Vector2(-18f, -162f), new Vector2(176f, 78f));
            SetRect(promptPanel != null ? promptPanel.GetComponent<RectTransform>() : null, new Vector2(0f, 228f), new Vector2(560f, 78f));
            SetRect(messageText != null ? messageText.transform.parent as RectTransform : null, new Vector2(0f, -232f), new Vector2(600f, 64f));
        }

        private static void SetRect(RectTransform rect, Vector2 position, Vector2 size)
        {
            if (rect == null)
            {
                return;
            }
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public void SetTimer(float seconds)
        {
            if (timerText == null)
            {
                return;
            }

            var clamped = Mathf.Max(0, Mathf.CeilToInt(seconds));
            timerText.text = $"{clamped / 60:00}:{clamped % 60:00}";
            timerText.color = seconds < 30f
                ? new Color(0.94f, 0.45f, 0.31f)
                : new Color(0.98f, 0.91f, 0.72f);
        }

        public void SetChecklist(
            int hay,
            int hayRequired,
            bool fence,
            bool water,
            bool cow,
            bool home,
            int sunDrops,
            int sunDropTotal)
        {
            if (checklistText == null)
            {
                return;
            }

            checklistText.text =
                $"{Mark(cow)} ムギに餌をあげる  干し草 {hay}/{hayRequired}\n" +
                $"{Mark(fence)} 牧場の柵を直す\n" +
                $"{Mark(water)} 水桶を満たす\n" +
                $"{Mark(home)} 小屋へ帰る\n" +
                $"◇ 夕光 {sunDrops}/{sunDropTotal}  ボーナス";
        }

        public void SetRunStats(int score, int flow, float flowNormalized)
        {
            if (scoreText != null)
            {
                scoreText.text = $"SCORE  {score:000000}";
            }
            if (flowText != null)
            {
                flowText.text = flow > 0 ? $"FLOW  x{flow}" : "FLOW  READY";
                flowText.color = flow > 0
                    ? new Color(1f, 0.78f, 0.36f)
                    : new Color(0.74f, 0.80f, 0.73f);
            }
            if (flowProgress != null)
            {
                flowProgress.fillAmount = Mathf.Clamp01(flowNormalized);
            }
        }

        public void SetWindlitStatus(
            int sheep,
            int sheepTotal,
            int lanterns,
            int lanternTotal,
            int score,
            int flow,
            float flowNormalized)
        {
            if (checklistText != null)
            {
                checklistText.text = $"ひつじ  {sheep}/{sheepTotal}     灯り  {lanterns}/{lanternTotal}";
            }
            if (scoreText != null)
            {
                scoreText.text = $"SCORE  {score:000000}";
            }
            if (flowText != null)
            {
                flowText.text = flow > 0 ? $"WIND  x{flow}" : "WIND  READY";
                flowText.color = flow > 0
                    ? new Color(1f, 0.80f, 0.40f)
                    : new Color(0.68f, 0.86f, 0.78f);
            }
            if (flowProgress != null)
            {
                flowProgress.color = flow > 0
                    ? new Color(1f, 0.76f, 0.34f, 0.92f)
                    : new Color(0.38f, 0.92f, 0.74f, 0.9f);
            }
        }

        public void SetWindCharge(float normalized)
        {
            if (flowProgress == null)
            {
                return;
            }
            flowProgress.fillAmount = Mathf.Clamp01(normalized);
        }

        public void SetDashCooldown(float normalizedRemaining)
        {
            if (dashCooldownFill == null)
            {
                return;
            }
            dashCooldownFill.fillAmount = Mathf.Clamp01(normalizedRemaining);
            dashCooldownFill.gameObject.SetActive(normalizedRemaining > 0.01f);
            if (dashLabel != null)
            {
                dashLabel.text = normalizedRemaining > 0.01f ? "待機" : "ダッシュ";
            }
        }

        public void SetObjective(Transform target, string label, Vector3 playerPosition, Camera worldCamera)
        {
            if (Time.unscaledTime < objectiveSuppressedUntil)
            {
                HideObjective();
                return;
            }
            if (target == null || worldCamera == null || objectiveIndicator == null || objectiveText == null)
            {
                HideObjective();
                return;
            }

            var canvasRect = transform as RectTransform;
            if (canvasRect == null)
            {
                HideObjective();
                return;
            }

            objectiveIndicator.gameObject.SetActive(true);
            var worldPoint = target.position + Vector3.up * 1.45f;
            var screenPoint = worldCamera.WorldToScreenPoint(worldPoint);
            var direction = new Vector2(screenPoint.x - Screen.width * 0.5f, screenPoint.y - Screen.height * 0.5f);
            if (screenPoint.z < 0f)
            {
                screenPoint.x = Screen.width - screenPoint.x;
                screenPoint.y = Screen.height - screenPoint.y;
                direction = -direction;
            }

            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out var localPoint);
            var halfSize = canvasRect.rect.size * 0.5f;
            localPoint.x = Mathf.Clamp(localPoint.x, -halfSize.x + 150f, halfSize.x - 150f);
            localPoint.y = Mathf.Clamp(localPoint.y, -halfSize.y + 235f, halfSize.y - 165f);
            objectiveIndicator.anchoredPosition = localPoint;

            if (objectiveArrow != null && direction.sqrMagnitude > 0.01f)
            {
                var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
                objectiveArrow.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            var distance = Vector3.Distance(playerPosition, target.position);
            objectiveText.text = $"{label}  {Mathf.CeilToInt(distance)}m";
        }

        public void HideObjective()
        {
            if (objectiveIndicator != null)
            {
                objectiveIndicator.gameObject.SetActive(false);
            }
        }

        public void ShowPrompt(string prompt, float progress, bool enabled, bool hold)
        {
            if (promptPanel == null || promptText == null)
            {
                return;
            }

            promptPanel.SetActive(true);
            var inputLabel = enabled
                ? (touchMode ? (hold ? "長押し" : "タップ") : (hold ? "E 長押し" : "E"))
                : "...";
            promptText.text = $"{inputLabel}   {prompt}";
            promptText.color = enabled
                ? Color.white
                : new Color(0.72f, 0.72f, 0.68f);
            if (promptProgress != null)
            {
                promptProgress.fillAmount = Mathf.Clamp01(progress);
            }
        }

        public void HidePrompt()
        {
            if (promptPanel != null)
            {
                promptPanel.SetActive(false);
            }
        }

        public void ShowMessage(string message, float duration)
        {
            if (messageText == null || messageGroup == null)
            {
                return;
            }

            if (messageRoutine != null)
            {
                StopCoroutine(messageRoutine);
            }
            messageRoutine = StartCoroutine(MessageRoutine(message, duration));
        }

        public void ShowReward(int points, int flow, string label)
        {
            if (rewardText == null || rewardGroup == null)
            {
                return;
            }
            if (rewardRoutine != null)
            {
                StopCoroutine(rewardRoutine);
            }
            objectiveSuppressedUntil = Time.unscaledTime + 1.05f;
            HideObjective();
            rewardRoutine = StartCoroutine(RewardRoutine(points, flow, label));
        }

        public void ShowWin(
            int score,
            float secondsRemaining,
            string grade,
            int bestScore,
            int bestFlow,
            int sunDrops,
            int sunDropTotal,
            bool newBest)
        {
            var bestLabel = newBest ? "NEW BEST" : $"BEST {bestScore:N0}";
            ShowResult(
                $"RANK {grade}  おかえりなさい",
                $"SCORE  {score:N0}   {bestLabel}\n残り {Mathf.CeilToInt(secondsRemaining)}秒   FLOW x{bestFlow}   夕光 {sunDrops}/{sunDropTotal}\n\n道順を変えると、もっと上を狙える。");
        }

        public void ShowFail()
        {
            ShowResult(
                "日が暮れた",
                $"SCORE  {(game != null ? game.Score : 0):N0}\nまだ仕事が残っている。夕光とダッシュを使い、道順を変えよう。");
        }

        public void ShowWindlitWin(
            int score,
            float secondsRemaining,
            string grade,
            int bestScore,
            int bestFlow,
            int strokes,
            bool newBest)
        {
            var bestLabel = newBest ? "NEW BEST" : $"BEST {bestScore:N0}";
            ShowResult(
                $"RANK {grade}  風灯りの夜",
                $"SCORE  {score:N0}   {bestLabel}\n残り {Mathf.CeilToInt(secondsRemaining)}秒   WIND x{bestFlow}   風 {strokes}回\n\n灯りと羊が帰り、牧場に夜が来た。");
        }

        public void ShowWindlitFail(int lanterns, int lanternTotal, int sheep, int sheepTotal)
        {
            ShowResult(
                "日が暮れた",
                $"SCORE  {(game != null ? game.Score : 0):N0}\n灯り {lanterns}/{lanternTotal}   ひつじ {sheep}/{sheepTotal}\n\n短くなぞり、風を何度もつなごう。");
        }

        public void RestartGame()
        {
            game?.Restart();
        }

        private void ShowResult(string title, string body)
        {
            HidePrompt();
            HideObjective();
            if (touchControls != null)
            {
                touchControls.SetActive(false);
            }
            SetStatusPanelsVisible(false);
            if (resultPanel != null)
            {
                resultPanel.SetActive(true);
            }
            if (resultTitle != null)
            {
                resultTitle.text = title;
            }
            if (resultBody != null)
            {
                resultBody.text = body;
            }
        }

        private void SetStatusPanelsVisible(bool visible)
        {
            if (checklistText != null && checklistText.transform.parent != null)
            {
                checklistText.transform.parent.gameObject.SetActive(visible);
            }
            if (timerText != null && timerText.transform.parent != null)
            {
                timerText.transform.parent.gameObject.SetActive(visible);
            }
            if (scoreText != null && scoreText.transform.parent != null)
            {
                scoreText.transform.parent.gameObject.SetActive(visible);
            }
            if (messageText != null && messageText.transform.parent != null)
            {
                messageText.transform.parent.gameObject.SetActive(visible);
            }
        }

        private IEnumerator MessageRoutine(string message, float duration)
        {
            messageText.text = message;
            messageGroup.alpha = 1f;
            yield return new WaitForSeconds(Mathf.Max(0.2f, duration));
            var elapsed = 0f;
            while (elapsed < 0.45f)
            {
                elapsed += Time.deltaTime;
                messageGroup.alpha = 1f - elapsed / 0.45f;
                yield return null;
            }
            messageGroup.alpha = 0f;
        }

        private IEnumerator RewardRoutine(int points, int flow, string label)
        {
            rewardText.text = $"+{points:N0}   {label}\nFLOW x{flow}";
            rewardGroup.alpha = 1f;
            var rect = rewardText.rectTransform;
            rect.localScale = Vector3.one * 0.72f;
            var elapsed = 0f;
            while (elapsed < 0.24f)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / 0.24f);
                rect.localScale = Vector3.one * Mathf.Lerp(0.72f, 1.08f, 1f - Mathf.Pow(1f - t, 3f));
                yield return null;
            }
            yield return new WaitForSeconds(0.42f);
            elapsed = 0f;
            while (elapsed < 0.34f)
            {
                elapsed += Time.deltaTime;
                rewardGroup.alpha = 1f - elapsed / 0.34f;
                yield return null;
            }
            rewardGroup.alpha = 0f;
            rect.localScale = Vector3.one;
        }

        private static string Mark(bool completed)
        {
            return completed ? "■" : "□";
        }
    }
}
