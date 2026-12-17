using UnityEngine;
using UnityEngine.UI;
using Canal420.Core;

namespace Canal420.Effects
{
    public enum SubliminalType
    {
        HollowEyes = 0,
        Date1009 = 1,
        OpenDoorway = 2,
        StaticTear = 3,
        MargaretImpact = 4
    }

    public class HorrorScreenOverlay : MonoBehaviour
    {
        public static HorrorScreenOverlay Instance { get; private set; }

        private Canvas overlayCanvas;
        private RawImage subliminalImage;
        private RawImage panicEdgeImage;

        private Texture2D texHollowEyes;
        private Texture2D texDate1009;
        private Texture2D texOpenDoorway;
        private Texture2D texStaticTear;
        private Texture2D texMargaretImpact;
        private Texture2D texPanicEdge;

        private const int MinFlashVisibleFrames = 4;

        private float flashTimer = 0f;
        private float flashDuration = 0.095f;
        private float flashMaxAlpha = 0.42f;
        private int flashRemainingMinFrames = 0;
        private Color flashTint = Color.white;
        private float targetPanicWeight = 0f;
        private float currentPanicWeight = 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        internal RawImage SubliminalImageRef => subliminalImage;
        internal Texture2D TexStaticTearRef => texStaticTear;
        internal float FlashMaxAlphaRef => flashMaxAlpha;
        internal float FlashTimerForTests { get => flashTimer; set => flashTimer = value; }
        internal void UpdateForTests() => Update();

        public static HorrorScreenOverlay EnsureExists()
        {
            if (Instance != null) return Instance;

            HorrorScreenOverlay existing = FindAnyObjectByType<HorrorScreenOverlay>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("HorrorScreenOverlay");
            return go.AddComponent<HorrorScreenOverlay>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            BuildOverlayUI();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;

            DestroyTex(ref texHollowEyes);
            DestroyTex(ref texDate1009);
            DestroyTex(ref texOpenDoorway);
            DestroyTex(ref texStaticTear);
            DestroyTex(ref texMargaretImpact);
            DestroyTex(ref texPanicEdge);
        }

        private static void DestroyTex(ref Texture2D tex)
        {
            if (tex != null)
            {
                if (Application.isPlaying) Destroy(tex);
                else DestroyImmediate(tex);
                tex = null;
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0.001f)
                return;

            if (subliminalImage != null)
            {
                if (flashTimer > 0f || flashRemainingMinFrames > 0)
                {
                    float timeU = flashTimer > 0f
                        ? Mathf.Clamp01(flashTimer / Mathf.Max(0.01f, flashDuration))
                        : 0f;
                    float frameFloorU = flashRemainingMinFrames > 0
                        ? (flashRemainingMinFrames / (float)MinFlashVisibleFrames) * 0.45f
                        : 0f;
                    float u = Mathf.Max(timeU, frameFloorU);
                    // Sharp instant hit, tight crisp tail so it reads as an involuntary neural flash
                    float alpha = flashMaxAlpha * Mathf.Pow(u, 0.42f);
                    Color c = flashTint;
                    c.a = alpha;
                    subliminalImage.color = c;
                    subliminalImage.enabled = true;

                    float microJitterX = SettingsStore.GetReducedFlashing() ? 0f : Random.Range(-4f, 4f);
                    float microJitterY = SettingsStore.GetReducedFlashing() ? 0f : Random.Range(-3f, 3f);
                    subliminalImage.rectTransform.anchoredPosition = new Vector2(microJitterX, microJitterY);

                    flashTimer = Mathf.Max(0f, flashTimer - Time.unscaledDeltaTime);
                    if (flashRemainingMinFrames > 0)
                    {
                        flashRemainingMinFrames--;
                    }
                }
                else if (subliminalImage.enabled)
                {
                    subliminalImage.enabled = false;
                    subliminalImage.color = Color.clear;
                    subliminalImage.rectTransform.anchoredPosition = Vector2.zero;
                }
            }

            if (panicEdgeImage != null)
            {
                currentPanicWeight = Mathf.MoveTowards(currentPanicWeight, targetPanicWeight, Time.unscaledDeltaTime * 2.4f);
                // Threshold prevents murky darkening during calm exploration
                float activePanic = Mathf.InverseLerp(0.22f, 1.0f, currentPanicWeight);
                if (activePanic > 0.005f)
                {
                    EnsurePanicEdgeTexture();
                    if (panicEdgeImage.texture == null)
                    {
                        panicEdgeImage.texture = texPanicEdge;
                    }
                    float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 7.5f);
                    float alpha = Mathf.Clamp(activePanic * 0.16f * pulse, 0f, 0.18f);
                    panicEdgeImage.color = new Color(0.05f, 0.05f, 0.055f, alpha);
                    panicEdgeImage.enabled = true;
                }
                else if (panicEdgeImage.enabled)
                {
                    panicEdgeImage.enabled = false;
                }
            }
        }

        public void SetPanicWeight(float weight01)
        {
            targetPanicWeight = Mathf.Clamp01(weight01);
        }

        public void ClearImmediate()
        {
            flashTimer = 0f;
            flashRemainingMinFrames = 0;
            flashDuration = 0.095f;
            flashMaxAlpha = 0f;
            targetPanicWeight = 0f;
            currentPanicWeight = 0f;

            if (subliminalImage != null)
            {
                subliminalImage.enabled = false;
                subliminalImage.color = Color.clear;
                subliminalImage.rectTransform.anchoredPosition = Vector2.zero;
            }

            if (panicEdgeImage != null)
            {
                panicEdgeImage.enabled = false;
                panicEdgeImage.color = Color.clear;
            }
        }

        public void TriggerSubliminalFlash(SubliminalType type, float duration = 0.095f, float maxAlpha = 0.40f)
        {
            if (subliminalImage == null) BuildOverlayUI();

            Texture2D tex = EnsureTextureForType(type);
            if (tex == null) return;

            subliminalImage.texture = tex;
            bool reducedFlashing = SettingsStore.GetReducedFlashing();
            float clampedDuration = Mathf.Clamp(duration, 0.075f, 0.25f);
            float clampedAlpha = Mathf.Clamp(maxAlpha, 0.10f, 0.85f);
            flashDuration = reducedFlashing ? Mathf.Max(clampedDuration, 0.18f) : clampedDuration;
            flashTimer = flashDuration;
            flashRemainingMinFrames = MinFlashVisibleFrames;
            flashMaxAlpha = reducedFlashing ? Mathf.Min(clampedAlpha, 0.14f) : clampedAlpha;
            switch (type)
            {
                case SubliminalType.Date1009:
                    flashTint = new Color(0.96f, 0.78f, 0.72f, 1f);
                    break;
                case SubliminalType.OpenDoorway:
                    flashTint = new Color(0.86f, 0.91f, 0.97f, 1f);
                    break;
                case SubliminalType.HollowEyes:
                    flashTint = new Color(0.92f, 0.93f, 0.94f, 1f);
                    break;
                case SubliminalType.MargaretImpact:
                    flashTint = new Color(0.98f, 0.95f, 0.95f, 1f);
                    break;
                default:
                    flashTint = new Color(0.94f, 0.94f, 0.95f, 1f);
                    break;
            }
        }

        public void TriggerHighContrastStrobeFrame(float duration = 0.14f)
        {
            if (subliminalImage == null) BuildOverlayUI();
            Texture2D staticTex = EnsureTextureForType(SubliminalType.StaticTear);
            if (staticTex == null) return;

            subliminalImage.texture = staticTex;
            bool reducedFlashing = SettingsStore.GetReducedFlashing();
            float clampedDuration = Mathf.Clamp(duration, 0.08f, 0.28f);
            flashDuration = reducedFlashing ? Mathf.Max(clampedDuration, 0.18f) : clampedDuration;
            flashTimer = flashDuration;
            flashRemainingMinFrames = MinFlashVisibleFrames;
            flashMaxAlpha = reducedFlashing ? 0.12f : 0.24f;
            flashTint = new Color(0.90f, 0.90f, 0.92f, 1f);
        }

        private Texture2D EnsureTextureForType(SubliminalType type)
        {
            switch (type)
            {
                case SubliminalType.HollowEyes:
                    if (texHollowEyes == null) texHollowEyes = BuildHollowEyesTexture(256, 256);
                    return texHollowEyes;
                case SubliminalType.Date1009:
                    if (texDate1009 == null) texDate1009 = BuildDate1009Texture(256, 256);
                    return texDate1009;
                case SubliminalType.OpenDoorway:
                    if (texOpenDoorway == null) texOpenDoorway = BuildOpenDoorwayTexture(256, 256);
                    return texOpenDoorway;
                case SubliminalType.MargaretImpact:
                    if (texMargaretImpact == null) texMargaretImpact = BuildMargaretImpactTexture(256, 256);
                    return texMargaretImpact;
                case SubliminalType.StaticTear:
                default:
                    if (texStaticTear == null) texStaticTear = BuildStaticTearTexture(256, 256);
                    return texStaticTear;
            }
        }

        private void EnsurePanicEdgeTexture()
        {
            if (texPanicEdge == null)
            {
                texPanicEdge = BuildPanicEdgeTexture(128, 128);
            }
        }

        private void BuildOverlayUI()
        {
            if (overlayCanvas != null) return;

            GameObject canvasGo = new GameObject("Canvas_HorrorScreenOverlay");
            canvasGo.transform.SetParent(transform, false);
            overlayCanvas = canvasGo.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 55;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            panicEdgeImage = CreateFullscreenRawImage(canvasGo.transform, "PanicEdge", texPanicEdge);
            panicEdgeImage.enabled = false;

            subliminalImage = CreateFullscreenRawImage(canvasGo.transform, "SubliminalFlash", texStaticTear);
            subliminalImage.enabled = false;
        }

        private static RawImage CreateFullscreenRawImage(Transform parent, string name, Texture2D tex)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-12f, -12f);
            rt.offsetMax = new Vector2(12f, 12f);

            RawImage img = go.AddComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;
            img.color = Color.clear;
            return img;
        }

        private static Texture2D CreateConfiguredTex(int w, int h, string name)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = name;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = Vector2.Dot(ab, ab);
            if (lenSq <= 1e-6f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }

        // 7-segment bitmask: bit0=top, bit1=topRight, bit2=botRight, bit3=bot, bit4=botLeft, bit5=topLeft, bit6=mid
        private static float DistanceToSevenSegDigit(Vector2 p, Vector2 center, float halfW, float halfH, int mask)
        {
            float d = 10f;
            Vector2 tl = new Vector2(center.x - halfW, center.y + halfH);
            Vector2 tr = new Vector2(center.x + halfW, center.y + halfH);
            Vector2 ml = new Vector2(center.x - halfW, center.y);
            Vector2 mr = new Vector2(center.x + halfW, center.y);
            Vector2 bl = new Vector2(center.x - halfW, center.y - halfH);
            Vector2 br = new Vector2(center.x + halfW, center.y - halfH);

            if ((mask & 1) != 0) d = Mathf.Min(d, DistanceToSegment(p, tl, tr));
            if ((mask & 2) != 0) d = Mathf.Min(d, DistanceToSegment(p, tr, mr));
            if ((mask & 4) != 0) d = Mathf.Min(d, DistanceToSegment(p, mr, br));
            if ((mask & 8) != 0) d = Mathf.Min(d, DistanceToSegment(p, bl, br));
            if ((mask & 16) != 0) d = Mathf.Min(d, DistanceToSegment(p, ml, bl));
            if ((mask & 32) != 0) d = Mathf.Min(d, DistanceToSegment(p, tl, ml));
            if ((mask & 64) != 0) d = Mathf.Min(d, DistanceToSegment(p, ml, mr));
            return d;
        }

        private static int GetSevenSegMask(char ch)
        {
            switch (ch)
            {
                case '0': return 1 | 2 | 4 | 8 | 16 | 32;
                case '1': return 2 | 4;
                case '4': return 2 | 4 | 32 | 64;
                case '9': return 1 | 2 | 4 | 8 | 32 | 64;
                default: return 0;
            }
        }

        private static Texture2D BuildDate1009Texture(int w, int h)
        {
            Texture2D tex = CreateConfiguredTex(w, h, "Subliminal_Date1009");
            Color32[] px = new Color32[w * h];
            var rng = new System.Random(1009);

            float[] rowShear = new float[h];
            bool[] tearBand = new bool[h];
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                bool band = (ny > 0.31f && ny < 0.35f) || (ny > 0.64f && ny < 0.68f) || rng.NextDouble() < 0.05;
                tearBand[y] = band;
                rowShear[y] = Mathf.Sin(ny * 42f) * 0.008f + (band ? ((float)rng.NextDouble() - 0.5f) * 0.055f : 0f);
            }

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                float scanMask = (y % 3 == 0) ? 0.62f : 1.0f;
                float shear = rowShear[y];
                bool isTear = tearBand[y];

                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float sx = nx + shear;
                    Vector2 p = new Vector2(sx, ny);

                    // Primary burned phosphor "10/09"
                    float dMain = 10f;
                    dMain = Mathf.Min(dMain, DistanceToSevenSegDigit(p, new Vector2(0.24f, 0.52f), 0.042f, 0.115f, GetSevenSegMask('1')));
                    dMain = Mathf.Min(dMain, DistanceToSevenSegDigit(p, new Vector2(0.38f, 0.52f), 0.046f, 0.115f, GetSevenSegMask('0')));
                    dMain = Mathf.Min(dMain, DistanceToSegment(p, new Vector2(0.47f, 0.39f), new Vector2(0.54f, 0.65f)));
                    dMain = Mathf.Min(dMain, DistanceToSevenSegDigit(p, new Vector2(0.63f, 0.52f), 0.046f, 0.115f, GetSevenSegMask('0')));
                    dMain = Mathf.Min(dMain, DistanceToSevenSegDigit(p, new Vector2(0.77f, 0.52f), 0.046f, 0.115f, GetSevenSegMask('9')));

                    // Faint sub-echo "1994" below
                    float dEcho = 10f;
                    dEcho = Mathf.Min(dEcho, DistanceToSevenSegDigit(p, new Vector2(0.39f, 0.25f), 0.022f, 0.048f, GetSevenSegMask('1')));
                    dEcho = Mathf.Min(dEcho, DistanceToSevenSegDigit(p, new Vector2(0.46f, 0.25f), 0.022f, 0.048f, GetSevenSegMask('9')));
                    dEcho = Mathf.Min(dEcho, DistanceToSevenSegDigit(p, new Vector2(0.53f, 0.25f), 0.022f, 0.048f, GetSevenSegMask('9')));
                    dEcho = Mathf.Min(dEcho, DistanceToSevenSegDigit(p, new Vector2(0.60f, 0.25f), 0.022f, 0.048f, GetSevenSegMask('4')));

                    float coreMain = 1f - Mathf.SmoothStep(0.011f, 0.026f, dMain);
                    float bloomMain = Mathf.Exp(-dMain * dMain * 620f) * 0.65f;
                    float glowEcho = (1f - Mathf.SmoothStep(0.006f, 0.017f, dEcho)) * 0.24f
                                   + Mathf.Exp(-dEcho * dEcho * 1500f) * 0.14f;

                    float grain = ((float)rng.NextDouble() - 0.5f) * 0.16f;
                    float tearNoise = isTear ? ((float)rng.NextDouble() * 0.32f) : 0f;
                    float signal = Mathf.Clamp01((coreMain + bloomMain + glowEcho) * scanMask + tearNoise + grain * 0.35f);

                    float edgeDist = Mathf.Sqrt((nx - 0.5f) * (nx - 0.5f) + (ny - 0.5f) * (ny - 0.5f));
                    float vig = Mathf.SmoothStep(0.25f, 0.78f, edgeDist) * 0.28f;

                    float r = Mathf.Clamp01(signal * 0.96f + 0.04f);
                    float g = Mathf.Clamp01(signal * 0.56f + 0.02f);
                    float b = Mathf.Clamp01(signal * 0.44f + 0.02f);
                    float a = Mathf.Clamp01(0.14f + coreMain * 0.80f + bloomMain * 0.55f + glowEcho * 0.40f + tearNoise * 0.5f + vig);

                    px[y * w + x] = new Color32(
                        (byte)Mathf.RoundToInt(r * 255f),
                        (byte)Mathf.RoundToInt(g * 255f),
                        (byte)Mathf.RoundToInt(b * 255f),
                        (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildOpenDoorwayTexture(int w, int h)
        {
            Texture2D tex = CreateConfiguredTex(w, h, "Subliminal_OpenDoorway");
            Color32[] px = new Color32[w * h];
            var rng = new System.Random(7703);

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                float scanMask = (y % 3 == 0) ? 0.74f : 1.0f;
                float jitterX = ((y % 23 < 2) || rng.NextDouble() < 0.05)
                    ? ((float)rng.NextDouble() - 0.5f) * 0.024f
                    : Mathf.Sin(ny * 19f) * 0.003f;

                // Asymmetric keystone perspective tilt for doorway opening
                float leftJamb = 0.34f + (ny - 0.5f) * 0.018f;
                float rightJamb = 0.64f - (ny - 0.5f) * 0.014f;
                float bottomThresh = 0.09f;
                float topLintel = 0.89f - (Mathf.Abs(ny - 0.89f) < 0.02f ? 0f : 0f);

                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float sx = nx + jitterX;

                    bool insideVoid = sx > leftJamb && sx < rightJamb && ny > bottomThresh && ny < topLintel;

                    // Rim halo leaking cold corridor sodium light around jambs and threshold
                    float dLeft = Mathf.Abs(sx - leftJamb);
                    float dRight = Mathf.Abs(sx - rightJamb);
                    float dTop = Mathf.Abs(ny - topLintel);
                    float dBot = Mathf.Abs(ny - bottomThresh);

                    float inVert = (ny >= bottomThresh - 0.02f && ny <= topLintel + 0.02f) ? 1f : 0f;
                    float inHoriz = (sx >= leftJamb - 0.02f && sx <= rightJamb + 0.02f) ? 1f : 0f;

                    float jambRim = Mathf.Max(
                        Mathf.Exp(-dLeft * dLeft * 1400f) * inVert,
                        Mathf.Exp(-dRight * dRight * 900f) * inVert * 0.55f);
                    jambRim = Mathf.Max(jambRim, Mathf.Exp(-dTop * dTop * 1300f) * inHoriz * 0.85f);

                    // Bright thin floor-crack sliver at threshold
                    float floorSliver = Mathf.Exp(-dBot * dBot * 3800f) * inHoriz * 1.15f;

                    // Ajar door leaf shadow slanted inside the right side
                    float ajarEdge = Mathf.Lerp(0.55f, 0.59f, ny);
                    float ajarLeaf = (insideVoid && sx > ajarEdge)
                        ? Mathf.SmoothStep(ajarEdge, ajarEdge + 0.04f, sx) * 0.22f
                        : 0f;

                    // Vertical tape dropouts
                    float vDrop = (Mathf.Abs(nx - 0.41f) < 0.005f || Mathf.Abs(nx - 0.72f) < 0.004f) && rng.NextDouble() < 0.45
                        ? 0.24f
                        : 0f;

                    float grain = ((float)rng.NextDouble() - 0.5f) * 0.10f;
                    float voidDark = insideVoid ? 0.03f + ajarLeaf : 0.16f;
                    float lum = Mathf.Clamp01((voidDark + jambRim * 0.78f + floorSliver * 0.88f + vDrop + grain * 0.4f) * scanMask);

                    float edgeDist = Mathf.Sqrt((nx - 0.5f) * (nx - 0.5f) + (ny - 0.5f) * (ny - 0.5f));
                    float alpha = Mathf.Clamp01((insideVoid ? 0.82f : 0.34f) + jambRim * 0.65f + floorSliver * 0.75f + Mathf.SmoothStep(0.32f, 0.80f, edgeDist) * 0.32f);

                    px[y * w + x] = new Color32(
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(lum * 0.82f) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(lum * 0.89f) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(lum * 0.98f) * 255f),
                        (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildHollowEyesTexture(int w, int h)
        {
            Texture2D tex = CreateConfiguredTex(w, h, "Subliminal_HollowEyes");
            Color32[] px = new Color32[w * h];
            var rng = new System.Random(4201);

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                float scanMask = (y % 3 == 0) ? 0.68f : 1.0f;
                bool tear = (ny > 0.47f && ny < 0.50f) || (rng.NextDouble() < 0.045);
                float shear = tear ? ((float)rng.NextDouble() - 0.5f) * 0.035f : Mathf.Sin(ny * 28f) * 0.004f;

                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float sx = nx + shear;

                    // Gaunt pale camcorder negative facial plane
                    float faceDist = Mathf.Sqrt(((sx - 0.50f) / 0.22f) * ((sx - 0.50f) / 0.22f)
                                              + ((ny - 0.49f) / 0.31f) * ((ny - 0.49f) / 0.31f));
                    float cheekMask = 1f - Mathf.SmoothStep(0.45f, 1.08f, faceDist);

                    // Sunken charcoal orbital hollows aligned to Margaret's rig (~0.42, 0.55) / (0.58, 0.55)
                    float dEyeL = Mathf.Sqrt(((sx - 0.42f) / 0.056f) * ((sx - 0.42f) / 0.056f)
                                           + ((ny - 0.55f) / 0.042f) * ((ny - 0.55f) / 0.042f));
                    float dEyeR = Mathf.Sqrt(((sx - 0.58f) / 0.056f) * ((sx - 0.58f) / 0.056f)
                                           + ((ny - 0.55f) / 0.042f) * ((ny - 0.55f) / 0.042f));
                    float socketL = 1f - Mathf.SmoothStep(0.32f, 1.15f, dEyeL);
                    float socketR = 1f - Mathf.SmoothStep(0.32f, 1.15f, dEyeR);
                    float sockets = Mathf.Max(socketL, socketR);

                    // Tiny faint pinprick catchlight inside socket edge
                    float pinL = Mathf.Exp(-((sx - 0.426f) * (sx - 0.426f) + (ny - 0.555f) * (ny - 0.555f)) * 18000f) * 0.42f;
                    float pinR = Mathf.Exp(-((sx - 0.574f) * (sx - 0.574f) + (ny - 0.555f) * (ny - 0.555f)) * 18000f) * 0.42f;

                    // Shadowed nasal ridge + vertical parted mouth void
                    float nose = Mathf.Exp(-(((sx - 0.50f) / 0.022f) * ((sx - 0.50f) / 0.022f)
                                           + ((ny - 0.45f) / 0.065f) * ((ny - 0.45f) / 0.065f))) * 0.42f;
                    float mouth = 1f - Mathf.SmoothStep(0.30f, 1.0f,
                        Mathf.Sqrt(((sx - 0.50f) / 0.048f) * ((sx - 0.50f) / 0.048f)
                                 + ((ny - 0.31f) / 0.068f) * ((ny - 0.31f) / 0.068f)));

                    float grain = ((float)rng.NextDouble() - 0.5f) * 0.22f;
                    float lum = cheekMask * 0.72f - sockets * 0.68f - nose - mouth * 0.65f + pinL + pinR + grain * 0.55f;
                    if (tear) lum += ((float)rng.NextDouble() - 0.5f) * 0.25f;
                    lum = Mathf.Clamp01(lum) * scanMask;

                    float alpha = Mathf.Clamp01(cheekMask * 0.56f + sockets * 0.78f + mouth * 0.72f + (tear ? 0.22f : 0.08f));
                    byte lv = (byte)Mathf.RoundToInt(lum * 255f);
                    px[y * w + x] = new Color32(lv, lv, lv, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildMargaretImpactTexture(int w, int h)
        {
            Texture2D tex = CreateConfiguredTex(w, h, "Subliminal_MargaretImpact");
            Color32[] px = new Color32[w * h];
            var rng = new System.Random(9104);

            float[] rowShift = new float[h];
            bool[] syncTear = new bool[h];
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                bool band = (ny > 0.20f && ny < 0.26f) || (ny > 0.51f && ny < 0.58f) || (ny > 0.76f && ny < 0.82f) || rng.NextDouble() < 0.10;
                syncTear[y] = band;
                rowShift[y] = band ? ((float)rng.NextDouble() - 0.5f) * 0.09f : Mathf.Sin(ny * 54f) * 0.008f;
            }

            float EvalSilhouette(float sx, float ny)
            {
                float head = 1f - Mathf.SmoothStep(0.45f, 1.05f,
                    Mathf.Sqrt(((sx - 0.50f) / 0.27f) * ((sx - 0.50f) / 0.27f)
                             + ((ny - 0.52f) / 0.37f) * ((ny - 0.52f) / 0.37f)));
                float eyeL = 1f - Mathf.SmoothStep(0.28f, 0.95f,
                    Mathf.Sqrt(((sx - 0.41f) / 0.068f) * ((sx - 0.41f) / 0.068f)
                             + ((ny - 0.58f) / 0.056f) * ((ny - 0.58f) / 0.056f)));
                float eyeR = 1f - Mathf.SmoothStep(0.28f, 0.95f,
                    Mathf.Sqrt(((sx - 0.59f) / 0.068f) * ((sx - 0.59f) / 0.068f)
                             + ((ny - 0.58f) / 0.056f) * ((ny - 0.58f) / 0.056f)));
                float jawVoid = 1f - Mathf.SmoothStep(0.25f, 0.95f,
                    Mathf.Sqrt(((sx - 0.50f) / 0.088f) * ((sx - 0.50f) / 0.088f)
                             + ((ny - 0.32f) / 0.135f) * ((ny - 0.32f) / 0.135f)));
                return Mathf.Clamp01(head * 0.92f - Mathf.Max(eyeL, eyeR) * 0.88f - jawVoid * 0.90f);
            }

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                float shift = rowShift[y];
                bool isTear = syncTear[y];
                float scanMask = (y % 2 == 0) ? 0.78f : 1.0f;

                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float sx = nx + shift;

                    // Radial lunge streak pulling toward (0.50, 0.52)
                    Vector2 dir = new Vector2(nx - 0.50f, ny - 0.52f);
                    float dist = dir.magnitude;
                    float radialAng = Mathf.Atan2(dir.y, dir.x);
                    float streak = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(radialAng * 22f + dist * 12f), 2f)
                                 * Mathf.SmoothStep(0.18f, 0.72f, dist) * 0.32f;

                    // Chromatic red/cyan horizontal fringe separation (±5 px ~ ±0.02)
                    float silR = EvalSilhouette(sx - 0.020f, ny);
                    float silG = EvalSilhouette(sx, ny);
                    float silB = EvalSilhouette(sx + 0.020f, ny);

                    float grain = ((float)rng.NextDouble() - 0.5f) * 0.24f;
                    float tearFlash = isTear ? ((float)rng.NextDouble() * 0.38f) : 0f;

                    float r = Mathf.Clamp01((silR + streak + tearFlash + grain * 0.45f) * scanMask);
                    float g = Mathf.Clamp01((silG + streak * 0.85f + tearFlash * 0.85f + grain * 0.40f) * scanMask);
                    float b = Mathf.Clamp01((silB + streak * 0.90f + tearFlash * 0.90f + grain * 0.40f) * scanMask);

                    float alpha = Mathf.Clamp01(0.30f + Mathf.Max(silG, 1f - silG) * 0.38f + streak * 0.8f + tearFlash * 0.6f);
                    px[y * w + x] = new Color32(
                        (byte)Mathf.RoundToInt(r * 255f),
                        (byte)Mathf.RoundToInt(g * 255f),
                        (byte)Mathf.RoundToInt(b * 255f),
                        (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildStaticTearTexture(int w, int h)
        {
            Texture2D tex = CreateConfiguredTex(w, h, "Subliminal_StaticTear");
            Color32[] px = new Color32[w * h];
            var rng = new System.Random(4209);

            for (int y = 0; y < h; y++)
            {
                bool strongBand = (y % 13 < 3) || (rng.NextDouble() < 0.14);
                float bandAlpha = strongBand ? 0.65f : 0.16f;
                for (int x = 0; x < w; x++)
                {
                    float lum = (float)rng.NextDouble();
                    byte lv = (byte)Mathf.RoundToInt((lum > 0.55f ? 0.86f : 0.06f) * 255f);
                    byte av = (byte)Mathf.RoundToInt(bandAlpha * 255f);
                    px[y * w + x] = new Color32(lv, lv, lv, av);
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildPanicEdgeTexture(int w, int h)
        {
            Texture2D tex = CreateConfiguredTex(w, h, "Subliminal_PanicEdge");
            Color32[] px = new Color32[w * h];
            var rng = new System.Random(313);

            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float edge = Mathf.SmoothStep(0.58f, 1.32f, dist);
                    float grain = 0.78f + (float)rng.NextDouble() * 0.22f;
                    byte av = (byte)Mathf.RoundToInt(Mathf.Clamp01(edge * grain) * 255f);
                    px[y * w + x] = new Color32(10, 10, 12, av);
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }
    }
}
