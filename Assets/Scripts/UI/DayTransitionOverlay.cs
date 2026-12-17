using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Canal420.Audio;
using Canal420.Core;
using Canal420.Interaction;
using Canal420.Player;

namespace Canal420.UI
{
    public class DayTransitionOverlay : MonoBehaviour
    {
        public static DayTransitionOverlay Instance { get; private set; }

        [Header("Logo do Estúdio (Introdução)")]
        [SerializeField] private Texture2D studioLogoTexture;
        [SerializeField] private float studioLogoFadeInDuration = 1.5625f;
        [SerializeField] private float studioLogoHoldDuration = 2.25f;
        [SerializeField] private float studioLogoFadeOutDuration = 1.4375f;
        [SerializeField] private float studioLogoPostBlackPause = 0.45f;

        private GameObject transitionCanvasObject;
        private CanvasGroup blackFadeGroup;
        private CanvasGroup titleCanvasGroup;
        private CanvasGroup subCanvasGroup;
        private Text dayCardTitleText;
        private Text dayCardSubText;
        private GameObject endDemoHintObj;
        private GameObject day4GazePromptPillObj;
        private Text day4GazePromptPillText;
        private GameObject studioLogoRoot;
        private CanvasGroup studioLogoGroup;
        private static readonly WaitForSeconds WaitLogoFallback = new WaitForSeconds(0.35f);
        private static readonly WaitForSeconds WaitEmptyTitleFallback = new WaitForSeconds(0.15f);
        private static readonly WaitForSeconds WaitCardSubDelay = new WaitForSeconds(0.20f);
        private static readonly WaitForSeconds WaitCardHold = new WaitForSeconds(2.15f);
        private static readonly WaitForSeconds WaitCardPostDelay = new WaitForSeconds(0.30f);
        private static readonly WaitForSeconds WaitDay3StandPreDelay = new WaitForSeconds(0.45f);

        public Texture2D StudioLogoTexture => studioLogoTexture;
        public float BlackFadeAlpha => blackFadeGroup != null ? blackFadeGroup.alpha : 0f;
        internal CanvasGroup BlackFadeGroupRef => blackFadeGroup;
        internal GameObject StudioLogoRootRef => studioLogoRoot;

        public float ComputeIntroSilenceSpan()
        {
            return 0.25f + Mathf.Max(0.15f, studioLogoFadeInDuration) + Mathf.Max(0f, studioLogoHoldDuration) + Mathf.Max(0.15f, studioLogoFadeOutDuration);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            if (transitionCanvasObject != null)
            {
                Destroy(transitionCanvasObject);
                transitionCanvasObject = null;
            }
        }

        public void ConfigureStudioLogoTexture(Texture2D logoTexture)
        {
            studioLogoTexture = logoTexture;
        }

        public void ConfigureLogoDurations(float fadeIn, float hold, float fadeOut, float postBlack)
        {
            studioLogoFadeInDuration = fadeIn;
            studioLogoHoldDuration = hold;
            studioLogoFadeOutDuration = fadeOut;
            studioLogoPostBlackPause = postBlack;
        }

        public void SetBlackFadeAlphaImmediate(float alpha)
        {
            if (blackFadeGroup != null)
            {
                blackFadeGroup.alpha = Mathf.Clamp01(alpha);
            }
        }

        public void ResetVisualsForMenuShowcase()
        {
            HideDay4GazePrompt();
            if (blackFadeGroup != null) blackFadeGroup.alpha = 0f;
            if (titleCanvasGroup != null) titleCanvasGroup.alpha = 0f;
            if (subCanvasGroup != null) subCanvasGroup.alpha = 0f;
            if (studioLogoGroup != null) studioLogoGroup.alpha = 0f;
            if (studioLogoRoot != null) studioLogoRoot.SetActive(false);
            if (endDemoHintObj != null) endDemoHintObj.SetActive(false);
        }

        public void PrepareForTransitionStart()
        {
            if (titleCanvasGroup != null) titleCanvasGroup.alpha = 0f;
            if (subCanvasGroup != null) subCanvasGroup.alpha = 0f;
            if (studioLogoGroup != null) studioLogoGroup.alpha = 0f;
            if (studioLogoRoot != null) studioLogoRoot.SetActive(false);
        }

        public void ClearDayCardAndEndHintImmediate()
        {
            if (dayCardTitleText != null) dayCardTitleText.text = string.Empty;
            if (dayCardSubText != null) dayCardSubText.text = string.Empty;
            if (titleCanvasGroup != null) titleCanvasGroup.alpha = 0f;
            if (subCanvasGroup != null) subCanvasGroup.alpha = 0f;
            if (endDemoHintObj != null) endDemoHintObj.SetActive(false);
        }

        public void ShowDay4GazePrompt(string promptText)
        {
            if (day4GazePromptPillObj == null || day4GazePromptPillText == null)
                return;

            day4GazePromptPillText.text = $"[E] {promptText}";
            if (!day4GazePromptPillObj.activeSelf)
            {
                day4GazePromptPillObj.SetActive(true);
            }
        }

        public void HideDay4GazePrompt()
        {
            if (day4GazePromptPillObj != null && day4GazePromptPillObj.activeSelf)
            {
                day4GazePromptPillObj.SetActive(false);
            }
        }

        public void EnsureBuilt(bool startBlack)
        {
            if (transitionCanvasObject != null)
                return;

            Font builtinFont = RetroUIStyle.GetLegacyFont();

            transitionCanvasObject = new GameObject("HUD_TransicaoDias_Auto");
            RetroUIStyle.ConfigureOverlayCanvas(transitionCanvasObject, sortingOrder: 100, addRaycaster: false);

            GameObject panelObj = new GameObject("BlackScreen_Panel");
            panelObj.transform.SetParent(transitionCanvasObject.transform, false);
            Image blackImg = panelObj.AddComponent<Image>();
            blackImg.color = Color.black;
            blackImg.raycastTarget = false;

            blackFadeGroup = panelObj.AddComponent<CanvasGroup>();
            blackFadeGroup.alpha = startBlack ? 1f : 0f;
            blackFadeGroup.blocksRaycasts = false;

            RectTransform panelRect = blackImg.rectTransform;
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            GameObject titleObj = new GameObject("DayTitle_Text");
            titleObj.transform.SetParent(panelObj.transform, false);
            titleCanvasGroup = titleObj.AddComponent<CanvasGroup>();
            titleCanvasGroup.alpha = 0f;
            dayCardTitleText = titleObj.AddComponent<Text>();
            dayCardTitleText.font = builtinFont;
            dayCardTitleText.fontSize = 52;
            dayCardTitleText.fontStyle = FontStyle.Bold;
            dayCardTitleText.alignment = TextAnchor.MiddleCenter;
            dayCardTitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            dayCardTitleText.verticalOverflow = VerticalWrapMode.Overflow;
            dayCardTitleText.color = RetroUIStyle.OffWhiteText;
            dayCardTitleText.raycastTarget = false;

            RectTransform titleRect = dayCardTitleText.rectTransform;
            titleRect.anchorMin = new Vector2(0.5f, 0.5f);
            titleRect.anchorMax = new Vector2(0.5f, 0.5f);
            titleRect.anchoredPosition = new Vector2(0f, 34f);
            titleRect.sizeDelta = new Vector2(1200f, 76f);

            GameObject subObj = new GameObject("DaySubtitle_Text");
            subObj.transform.SetParent(panelObj.transform, false);
            subCanvasGroup = subObj.AddComponent<CanvasGroup>();
            subCanvasGroup.alpha = 0f;
            dayCardSubText = subObj.AddComponent<Text>();
            dayCardSubText.font = builtinFont;
            dayCardSubText.fontSize = 20;
            dayCardSubText.fontStyle = FontStyle.Normal;
            dayCardSubText.alignment = TextAnchor.MiddleCenter;
            dayCardSubText.horizontalOverflow = HorizontalWrapMode.Wrap;
            dayCardSubText.verticalOverflow = VerticalWrapMode.Overflow;
            dayCardSubText.color = RetroUIStyle.MutedSlateText;
            dayCardSubText.raycastTarget = false;

            RectTransform subRect = dayCardSubText.rectTransform;
            subRect.anchorMin = new Vector2(0.5f, 0.5f);
            subRect.anchorMax = new Vector2(0.5f, 0.5f);
            subRect.anchoredPosition = new Vector2(0f, -30f);
            subRect.sizeDelta = new Vector2(1100f, 64f);

            GameObject ruleObj = new GameObject("DayCard_Hairline");
            ruleObj.transform.SetParent(subObj.transform, false);
            Image ruleImg = ruleObj.AddComponent<Image>();
            ruleImg.color = new Color(0.820f, 0.659f, 0.416f, 0.42f);
            ruleImg.raycastTarget = false;
            RectTransform ruleRt = ruleImg.rectTransform;
            ruleRt.anchorMin = new Vector2(0.5f, 1f);
            ruleRt.anchorMax = new Vector2(0.5f, 1f);
            ruleRt.pivot = new Vector2(0.5f, 0.5f);
            ruleRt.anchoredPosition = new Vector2(0f, 8f);
            ruleRt.sizeDelta = new Vector2(48f, 1f);

            endDemoHintObj = new GameObject("RestartHint_Text");
            endDemoHintObj.transform.SetParent(panelObj.transform, false);
            Text restartText = endDemoHintObj.AddComponent<Text>();
            restartText.font = builtinFont;
            restartText.fontSize = RetroUIStyle.TypeCaption;
            restartText.alignment = TextAnchor.MiddleCenter;
            restartText.color = RetroUIStyle.MutedSlateText;
            restartText.text = "R  Reiniciar     ESC  Sair";
            restartText.raycastTarget = false;

            RectTransform hintRect = restartText.rectTransform;
            hintRect.anchorMin = new Vector2(0.5f, 0.10f);
            hintRect.anchorMax = new Vector2(0.5f, 0.10f);
            hintRect.anchoredPosition = Vector2.zero;
            hintRect.sizeDelta = new Vector2(900f, 44f);
            endDemoHintObj.SetActive(false);

            day4GazePromptPillObj = new GameObject("Day4GazePrompt_Pill");
            day4GazePromptPillObj.transform.SetParent(transitionCanvasObject.transform, false);
            Image pillBg = day4GazePromptPillObj.AddComponent<Image>();
            pillBg.color = RetroUIStyle.HudBackdrop;
            pillBg.raycastTarget = false;

            RectTransform pillRect = pillBg.rectTransform;
            pillRect.anchorMin = new Vector2(0.5f, 0.18f);
            pillRect.anchorMax = new Vector2(0.5f, 0.18f);
            pillRect.anchoredPosition = Vector2.zero;
            pillRect.sizeDelta = new Vector2(460f, 40f);

            GameObject pillTextObj = new GameObject("Day4GazePrompt_Text");
            pillTextObj.transform.SetParent(day4GazePromptPillObj.transform, false);
            day4GazePromptPillText = pillTextObj.AddComponent<Text>();
            day4GazePromptPillText.font = builtinFont;
            day4GazePromptPillText.fontSize = RetroUIStyle.TypeBody;
            day4GazePromptPillText.alignment = TextAnchor.MiddleCenter;
            day4GazePromptPillText.color = RetroUIStyle.OffWhiteText;
            day4GazePromptPillText.raycastTarget = false;

            Shadow pillShadow = pillTextObj.AddComponent<Shadow>();
            pillShadow.effectColor = new Color(0f, 0f, 0f, 0.72f);
            pillShadow.effectDistance = new Vector2(0f, -1f);

            RectTransform pillTextRect = day4GazePromptPillText.rectTransform;
            pillTextRect.anchorMin = Vector2.zero;
            pillTextRect.anchorMax = Vector2.one;
            pillTextRect.offsetMin = new Vector2(16f, 2f);
            pillTextRect.offsetMax = new Vector2(-16f, -2f);
            day4GazePromptPillObj.SetActive(false);
        }

        public void EnsureStudioLogoUIReady(bool defaultStartBlack = false)
        {
            if (studioLogoRoot != null)
                return;

            EnsureBuilt(defaultStartBlack);
            if (blackFadeGroup == null)
                return;

            Texture2D logoTex = studioLogoTexture != null
                ? studioLogoTexture
                : Resources.Load<Texture2D>(Canal420AssetPaths.KenomaResourcePath);

            if (logoTex == null)
            {
                Debug.LogWarning($"[DayTransitionOverlay] Texture2D da logo do estúdio não encontrada em Resources/{Canal420AssetPaths.KenomaResourcePath}.");
                return;
            }

            studioLogoRoot = new GameObject("StudioLogo_Container");
            studioLogoRoot.transform.SetParent(blackFadeGroup.transform, false);
            RectTransform rootRect = studioLogoRoot.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            studioLogoGroup = studioLogoRoot.AddComponent<CanvasGroup>();
            studioLogoGroup.alpha = 0f;
            studioLogoGroup.blocksRaycasts = false;
            studioLogoGroup.interactable = false;

            const float logoHeightFraction = 0.80f * 0.70f;
            float verticalMargin = (1f - logoHeightFraction) * 0.5f;

            GameObject bandObj = new GameObject("StudioLogo_VerticalBand");
            bandObj.transform.SetParent(studioLogoRoot.transform, false);
            RectTransform bandRect = bandObj.AddComponent<RectTransform>();
            bandRect.anchorMin = new Vector2(0f, verticalMargin);
            bandRect.anchorMax = new Vector2(1f, 1f - verticalMargin);
            bandRect.pivot = new Vector2(0.5f, 0.5f);
            bandRect.offsetMin = Vector2.zero;
            bandRect.offsetMax = Vector2.zero;

            GameObject logoObj = new GameObject("StudioLogo_Image");
            logoObj.transform.SetParent(bandObj.transform, false);
            RawImage logoImg = logoObj.AddComponent<RawImage>();
            logoImg.texture = logoTex;
            logoImg.color = Color.white;
            logoImg.raycastTarget = false;

            RectTransform logoRect = logoImg.rectTransform;
            logoRect.anchorMin = Vector2.zero;
            logoRect.anchorMax = Vector2.one;
            logoRect.pivot = new Vector2(0.5f, 0.5f);
            logoRect.offsetMin = Vector2.zero;
            logoRect.offsetMax = Vector2.zero;

            AspectRatioFitter fitter = logoObj.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = logoTex.height > 0 ? (float)logoTex.width / logoTex.height : 1f;

            studioLogoRoot.SetActive(false);
        }

        public IEnumerator PlayStudioLogoIntroRoutine(Canal420AudioManager audioManager)
        {
            EnsureStudioLogoUIReady();
            if (studioLogoRoot == null || studioLogoGroup == null)
            {
                yield return WaitLogoFallback;
                yield break;
            }

            studioLogoRoot.SetActive(true);
            studioLogoGroup.alpha = 0f;

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(studioLogoRoot.GetComponent<RectTransform>());

            float fadeInDur = Mathf.Max(0.15f, studioLogoFadeInDuration);
            float holdDur = Mathf.Max(0f, studioLogoHoldDuration);
            float fadeOutDur = Mathf.Max(0.15f, studioLogoFadeOutDuration);
            float postPause = Mathf.Max(0f, studioLogoPostBlackPause);

            if (audioManager != null)
            {
                audioManager.PulseSilenceDread(0.25f + fadeInDur + holdDur + fadeOutDur, 0.35f);
            }

            yield return null;

            float settle = 0f;
            while (settle < 0.20f)
            {
                settle += Mathf.Min(Time.deltaTime, 0.05f);
                yield return null;
            }

            float elapsed = 0f;
            while (elapsed < fadeInDur)
            {
                elapsed += Mathf.Min(Time.deltaTime, 0.05f);
                studioLogoGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / fadeInDur));
                yield return null;
            }
            studioLogoGroup.alpha = 1f;

            float holdElapsed = 0f;
            while (holdElapsed < holdDur)
            {
                holdElapsed += Mathf.Min(Time.deltaTime, 0.05f);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < fadeOutDur)
            {
                elapsed += Mathf.Min(Time.deltaTime, 0.05f);
                studioLogoGroup.alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / fadeOutDur));
                yield return null;
            }
            studioLogoGroup.alpha = 0f;
            studioLogoRoot.SetActive(false);

            float pauseElapsed = 0f;
            while (pauseElapsed < postPause)
            {
                pauseElapsed += Mathf.Min(Time.deltaTime, 0.05f);
                yield return null;
            }
        }

        public IEnumerator FadeToBlackRoutine(float duration, Action<float> onProgress = null)
        {
            if (blackFadeGroup == null) yield break;
            float startAlpha = blackFadeGroup.alpha;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration)));
                blackFadeGroup.alpha = Mathf.Lerp(startAlpha, 1f, t);
                onProgress?.Invoke(t);
                yield return null;
            }
            blackFadeGroup.alpha = 1f;
        }

        public IEnumerator ShowDayCardRoutine(GameDay targetDay, Canal420AudioManager audioManager)
        {
            GetDayCardTexts(targetDay, out string title, out string subtitle);
            if (string.IsNullOrEmpty(title))
            {
                yield return WaitEmptyTitleFallback;
                yield break;
            }

            dayCardTitleText.text = title;
            dayCardSubText.text = subtitle;

            if (audioManager != null && targetDay == GameDay.Day3)
            {
                audioManager.PlayFoley2D(FoleySoundId.DreadSubPulse, 0.52f, 0.86f);
            }

            float titleInElapsed = 0f;
            const float titleInDur = 0.85f;
            while (titleInElapsed < titleInDur)
            {
                titleInElapsed += Time.deltaTime;
                titleCanvasGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(titleInElapsed / titleInDur));
                yield return null;
            }
            titleCanvasGroup.alpha = 1f;

            yield return WaitCardSubDelay;

            float subInElapsed = 0f;
            const float subInDur = 0.70f;
            while (subInElapsed < subInDur)
            {
                subInElapsed += Time.deltaTime;
                subCanvasGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(subInElapsed / subInDur));
                yield return null;
            }
            subCanvasGroup.alpha = 1f;

            yield return WaitCardHold;

            float cardOutElapsed = 0f;
            const float cardOutDur = 0.80f;
            while (cardOutElapsed < cardOutDur)
            {
                cardOutElapsed += Time.deltaTime;
                float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(cardOutElapsed / cardOutDur));
                titleCanvasGroup.alpha = a;
                subCanvasGroup.alpha = a;
                yield return null;
            }
            titleCanvasGroup.alpha = 0f;
            subCanvasGroup.alpha = 0f;
            dayCardTitleText.text = string.Empty;
            dayCardSubText.text = string.Empty;

            yield return WaitCardPostDelay;
        }

        public IEnumerator FadeFromBlackRoutine(float duration, Action<float, float> onStep = null)
        {
            if (blackFadeGroup == null) yield break;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration));
                float easedClear = Mathf.SmoothStep(0f, 1f, u);
                blackFadeGroup.alpha = 1f - easedClear;
                onStep?.Invoke(u, easedClear);
                yield return null;
            }
            blackFadeGroup.alpha = 0f;
        }

        public IEnumerator ShowFallbackEndDemoCardRoutine(string title, string subtitle)
        {
            if (dayCardTitleText == null || dayCardSubText == null || titleCanvasGroup == null || subCanvasGroup == null)
                yield break;

            dayCardTitleText.fontSize = 54;
            dayCardTitleText.text = title;
            dayCardSubText.text = subtitle;

            float endInElapsed = 0f;
            const float endInDuration = 1.45f;
            while (endInElapsed < endInDuration)
            {
                endInElapsed += Time.deltaTime;
                float u = Mathf.Clamp01(endInElapsed / endInDuration);
                titleCanvasGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.82f));
                subCanvasGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.18f) / 0.82f));
                yield return null;
            }
            titleCanvasGroup.alpha = 1f;
            subCanvasGroup.alpha = 1f;

            if (endDemoHintObj != null) endDemoHintObj.SetActive(true);
        }

        private void GetDayCardTexts(GameDay day, out string title, out string sub)
        {
            if (dayCardTitleText != null)
            {
                dayCardTitleText.fontSize = 48;
            }

            switch (day)
            {
                case GameDay.Day1:
                    title = LocalizationService.Get("day1.card_title", "DIA 1");
                    sub = LocalizationService.Get("day1.card_subtitle", "Domingo, 29 de outubro de 1995");
                    break;
                case GameDay.Day2:
                    title = LocalizationService.Get("day2.card_title", "DIA 2");
                    sub = LocalizationService.Get("day2.card_subtitle", "Segunda-feira, 30 de outubro de 1995");
                    break;
                case GameDay.Day3:
                    title = LocalizationService.Get("day3.card_title", "DIA 3");
                    sub = LocalizationService.Get("day3.card_subtitle", "Terça-feira, ?? de ?? de 19??");
                    break;
                default:
                    title = string.Empty;
                    sub = string.Empty;
                    break;
            }
        }

        public void ShowWakeupMonologue(GameDay day)
        {
            if (InteractionSystem.Instance == null) return;

            switch (day)
            {
                case GameDay.Day1:
                    InteractionSystem.Instance.ShowSubtitle("Já tá escuro... preciso lavar o rosto.", 6.0f);
                    break;
                case GameDay.Day2:
                    InteractionSystem.Instance.ShowSubtitle("Que gosto ruim na boca... que horas são?", 6.2f);
                    break;
                case GameDay.Day3:
                    InteractionSystem.Instance.ShowSubtitle("Que que aconteceu?... Acabou a luz. Preciso achar a lanterna.", 7.4f);
                    break;
                case GameDay.Day4_Prelude:
                    InteractionSystem.Instance.ShowSubtitle("A coberta ainda tá dobrada no pé da cama, do jeito que ela deixou.", 6.4f);
                    break;
            }
        }

        public IEnumerator RunDay2SofaStandUpRoutine(PlayerController player, Vector3 sitPos, Vector3 standPos, Action onStandComplete)
        {
            if (player == null) yield break;
            player.ResetPostureAndFovOffsets(snap: false);
            const float standUpDuration = 0.90f;
            float standElapsed = 0f;
            while (standElapsed < standUpDuration)
            {
                standElapsed += Time.deltaTime;
                float u = Mathf.Clamp01(standElapsed / standUpDuration);
                float moveEase = Mathf.SmoothStep(0f, 1f, u);
                player.transform.position = Vector3.Lerp(sitPos, standPos, moveEase);
                player.UpdateWakeupStandEase(1.12f, u);
                yield return null;
            }
            player.transform.position = standPos;
            Physics.SyncTransforms();
            player.ClearWakeupEyeHeightOverride();
            onStandComplete?.Invoke();
        }

        public IEnumerator RunDay3FloorStandUpRoutine(PlayerController player, Canal420AudioManager audioManager)
        {
            if (player == null) yield break;
            yield return WaitDay3StandPreDelay;
            if (audioManager != null)
            {
                audioManager.PlayFoley2D(FoleySoundId.ClothInspect, 0.72f, 0.88f);
                audioManager.PlayFoley3D(FoleySoundId.DistantFloorCreak, player.transform.position, 0.56f);
            }

            const float riseDuration = 1.95f;
            float riseElapsed = 0f;
            bool stage2FoleyPlayed = false;
            while (riseElapsed < riseDuration)
            {
                riseElapsed += Time.deltaTime;
                float u = Mathf.Clamp01(riseElapsed / riseDuration);
                float eyeY;
                float curPitch;
                float curRoll;
                float curFov;

                if (u < 0.55f)
                {
                    float s = Mathf.SmoothStep(0f, 1f, u / 0.55f);
                    eyeY = Mathf.Lerp(0.28f, 0.92f, s);
                    curRoll = Mathf.Lerp(26.0f, 7.0f, s) + Mathf.Sin(s * Mathf.PI) * 2.4f;
                    curPitch = Mathf.Lerp(-8.0f, 6.5f, s);
                    curFov = Mathf.Lerp(-7.0f, -2.5f, s);
                }
                else
                {
                    if (!stage2FoleyPlayed)
                    {
                        stage2FoleyPlayed = true;
                        if (audioManager != null)
                        {
                            audioManager.PlayFoley2D(FoleySoundId.ClothInspect, 0.60f, 0.96f);
                        }
                    }
                    float s = Mathf.SmoothStep(0f, 1f, (u - 0.55f) / 0.45f);
                    eyeY = Mathf.Lerp(0.92f, 1.65f, s);
                    curRoll = Mathf.Lerp(7.0f, 0f, s) - Mathf.Sin(s * Mathf.PI) * 1.4f;
                    curPitch = Mathf.Lerp(6.5f, 0f, s);
                    curFov = Mathf.Lerp(-2.5f, 0f, s);
                }

                player.SetWakeupEyeHeightTarget(eyeY, snapCameraY: true);
                player.SetPostureAndFovOffset(curPitch, curRoll, curFov, snapFov: false);
                yield return null;
            }

            player.ClearWakeupEyeHeightOverride();
            player.ResetPostureAndFovOffsets(snap: false);
        }

        public sealed class Day4GazeTarget
        {
            public string id;
            public string prompt;
            public Vector3 worldPos;
            public bool isMusicBox;
            public bool visited;
        }

        public List<Day4GazeTarget> BuildDay4GazeTargets(
            Transform wallDrawingTr,
            Transform musicBoxTr,
            Vector3 doorWorldPos,
            Transform winTr)
        {
            return new List<Day4GazeTarget>(4)
            {
                new Day4GazeTarget
                {
                    id = "desenho_parede_2",
                    prompt = "Observar desenho na parede",
                    worldPos = wallDrawingTr != null ? wallDrawingTr.position : new Vector3(3.48f, 1.46f, 0.548f),
                    isMusicBox = false,
                    visited = false
                },
                new Day4GazeTarget
                {
                    id = "caixinha_musica",
                    prompt = "Ouvir caixinha de música",
                    worldPos = musicBoxTr != null ? musicBoxTr.position + Vector3.up * 0.04f : new Vector3(3.54f, 0.80f, 0.82f),
                    isMusicBox = true,
                    visited = false
                },
                new Day4GazeTarget
                {
                    id = "porta_quarto",
                    prompt = "Olhar a porta trancada",
                    worldPos = doorWorldPos,
                    isMusicBox = false,
                    visited = false
                },
                new Day4GazeTarget
                {
                    id = "janela_lacrada",
                    prompt = "Olhar a janela lacrada",
                    worldPos = winTr != null ? winTr.position : new Vector3(6.30f, 1.58f, 3.29f),
                    isMusicBox = false,
                    visited = false
                }
            };
        }

        public IEnumerator WaitForDay4GazeBeatRoutine(
            List<Day4GazeTarget> targets,
            float timeoutSeconds,
            PlayerController player,
            Canal420AudioManager audioManager,
            Func<bool> isActive,
            string preferredTargetId = null)
        {
            float elapsed = 0f;
            float dwellTimer = 0f;
            Day4GazeTarget currentFocus = null;
            bool musicBoxStartedInBeat = false;

            while (elapsed < timeoutSeconds && (isActive == null || isActive()))
            {
                if (ObjectiveHUD.IsBlockingModalOpen || (InteractionSystem.Instance != null && InteractionSystem.Instance.IsDocumentOpen) || Time.timeScale <= 0.01f)
                {
                    HideDay4GazePrompt();
                    yield return null;
                    continue;
                }

                elapsed += Time.deltaTime;
                Transform camTr = player != null ? player.CameraTransform : null;
                Day4GazeTarget best = null;
                float bestDot = 0.82f;

                if (camTr != null && targets != null)
                {
                    Vector3 camPos = camTr.position;
                    Vector3 camFwd = camTr.forward;
                    for (int i = 0; i < targets.Count; i++)
                    {
                        Day4GazeTarget t = targets[i];
                        if (t.visited) continue;
                        Vector3 toTarget = t.worldPos - camPos;
                        if (toTarget.sqrMagnitude < 0.001f) continue;
                        float dot = Vector3.Dot(camFwd, toTarget.normalized);
                        float scoreBoost = (!string.IsNullOrEmpty(preferredTargetId) && t.id == preferredTargetId) ? 0.03f : 0f;
                        if (dot + scoreBoost > bestDot)
                        {
                            bestDot = dot + scoreBoost;
                            best = t;
                        }
                    }
                }

                if (best != currentFocus)
                {
                    currentFocus = best;
                    dwellTimer = 0f;
                }

                if (currentFocus != null)
                {
                    ShowDay4GazePrompt(currentFocus.prompt);
                    dwellTimer += Time.deltaTime;

                    if (currentFocus.isMusicBox && !musicBoxStartedInBeat && dwellTimer >= 0.25f)
                    {
                        musicBoxStartedInBeat = true;
                        if (audioManager != null)
                        {
                            audioManager.PlayMusicBoxLullaby(currentFocus.worldPos, 0.52f);
                        }
                    }

                    bool interactPressed = InputFacade.WasPressedThisFrame(GameVerb.Interact)
                        || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                        || (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);

                    float rawDot = bestDot - ((!string.IsNullOrEmpty(preferredTargetId) && currentFocus.id == preferredTargetId) ? 0.03f : 0f);
                    if (interactPressed || (rawDot >= 0.88f && dwellTimer >= 0.95f))
                    {
                        if (currentFocus.isMusicBox && !musicBoxStartedInBeat && audioManager != null)
                        {
                            musicBoxStartedInBeat = true;
                            audioManager.PlayMusicBoxLullaby(currentFocus.worldPos, 0.52f);
                        }
                        else if (!currentFocus.isMusicBox && audioManager != null)
                        {
                            audioManager.PlayFoley2D(FoleySoundId.ClothInspect, 0.34f, 0.96f);
                        }
                        currentFocus.visited = true;
                        HideDay4GazePrompt();
                        yield break;
                    }
                }
                else
                {
                    HideDay4GazePrompt();
                }

                yield return null;
            }

            HideDay4GazePrompt();
        }
    }
}
