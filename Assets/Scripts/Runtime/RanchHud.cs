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

        private RanchGameManager game;
        private Coroutine messageRoutine;
        private bool touchMode;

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
            GameObject touchRoot)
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
        }

        public void SetGame(RanchGameManager manager)
        {
            game = manager;
        }

        private void Start()
        {
            HidePrompt();
            if (resultPanel != null)
            {
                resultPanel.SetActive(false);
            }
            if (touchControls != null)
            {
                touchMode = Application.isMobilePlatform || (Input.touchSupported && Screen.width < 900);
                touchControls.SetActive(touchMode);
                ApplyResponsiveLayout(touchMode && Screen.height > Screen.width);
            }
        }

        private void ApplyResponsiveLayout(bool compactPortrait)
        {
            var keyboardHelp = transform.Find("Controls");
            if (keyboardHelp != null)
            {
                keyboardHelp.gameObject.SetActive(!compactPortrait);
            }
            if (!compactPortrait)
            {
                return;
            }

            var scaler = GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.referenceResolution = new Vector2(720f, 1280f);
                scaler.matchWidthOrHeight = 0.5f;
            }

            SetRect(checklistText != null ? checklistText.transform.parent as RectTransform : null, new Vector2(18f, -18f), new Vector2(410f, 250f));
            SetRect(timerText != null ? timerText.transform.parent as RectTransform : null, new Vector2(-18f, -92f), new Vector2(180f, 76f));
            SetRect(promptPanel != null ? promptPanel.GetComponent<RectTransform>() : null, new Vector2(0f, 245f), new Vector2(600f, 88f));
            SetRect(messageText != null ? messageText.transform.parent as RectTransform : null, new Vector2(0f, -285f), new Vector2(620f, 70f));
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
            bool home)
        {
            if (checklistText == null)
            {
                return;
            }

            checklistText.text =
                $"{Mark(cow)} ムギに餌をあげる  干し草 {hay}/{hayRequired}\n" +
                $"{Mark(fence)} 牧場の柵を直す\n" +
                $"{Mark(water)} 水桶を満たす\n" +
                $"{Mark(home)} 小屋へ帰る";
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

        public void ShowWin(int score, float secondsRemaining)
        {
            ShowResult(
                "おかえりなさい",
                $"牧場の仕事を終えて、小屋へ帰った。\nSCORE  {score:N0}   /   残り {Mathf.CeilToInt(secondsRemaining)}秒\n\nR または下のボタンでもう一度");
        }

        public void ShowFail()
        {
            ShowResult(
                "日が暮れた",
                "まだ仕事が残っている。道順を変えて、もう一度。\n\nR または下のボタンで再挑戦");
        }

        public void RestartGame()
        {
            game?.Restart();
        }

        private void ShowResult(string title, string body)
        {
            HidePrompt();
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

        private static string Mark(bool completed)
        {
            return completed ? "■" : "□";
        }
    }
}
