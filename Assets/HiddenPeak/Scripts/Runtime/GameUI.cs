using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace HiddenPeak
{
    /// <summary>
    /// Tüm arayüz oyun başlarken kodla kurulur (dikey ekran, 1080x1920 referans, safe area).
    /// Renkler ve yazı boyutları Inspector'dan değiştirilebilir.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        [Header("Renkler")]
        public Color accent = new Color(1f, 0.72f, 0.18f);
        public Color panelColor = new Color(0.07f, 0.04f, 0.16f, 0.9f);
        public Color secondary = new Color(0.36f, 0.26f, 0.62f);
        public Color textColor = Color.white;
        public Color perfectColor = new Color(1f, 0.92f, 0.3f);
        public Color failColor = new Color(1f, 0.38f, 0.32f);

        [Header("Boyutlar")]
        [Tooltip("Basılı tutma halkasının çapı (referans piksel).")]
        public float chargeRingSize = 310f;

        HiddenPeakGame game;
        Font font;
        Sprite white, rounded, ring, disc;
        RectTransform safe;
        Rect lastSafe;
        Vector2Int lastScreen;

        GameObject hud, chargeRoot, menuPanel, tutorialPanel, pausePanel, resultPanel;
        Text timerText, bestText, percentText, hintText, calloutText, chargeLabel;
        Text menuBest, resultTime, resultBest, soundText, vibText, shakeText;
        Image progressFill, chargeFill;
        RectTransform pauseButton, calloutRect;
        float shownPercent, targetPercent, calloutT, subT;
        Text subText;
        const float CalloutDuration = 1.1f;

        public static string FormatTime(float t) => t.ToString("0.00", CultureInfo.InvariantCulture) + " sn";

        public void Build(HiddenPeakGame g)
        {
            game = g;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            white = MakeSprite(4, (x, y) => 1f, Vector4.zero);
            rounded = MakeSprite(64, (x, y) => RoundedAlpha(x, y, 64, 28), new Vector4(30, 30, 30, 30));
            ring = MakeSprite(256, (x, y) => { float d = Vector2.Distance(new Vector2(x, y), new Vector2(127.5f, 127.5f)); return Mathf.Clamp01(15f - Mathf.Abs(d - 110f)); }, Vector4.zero);
            disc = MakeSprite(128, (x, y) => Mathf.Clamp01(63f - Vector2.Distance(new Vector2(x, y), new Vector2(63.5f, 63.5f))), Vector4.zero);

            var canvasGo = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            safe = NewRect("SafeArea", canvasGo.transform);
            Stretch(safe);

            BuildHud();
            BuildMenu();
            BuildTutorial();
            BuildPause();
            BuildResult();
            ApplySafeArea();
        }

        // ------------------------------------------------------------------ HUD
        void BuildHud()
        {
            hud = NewRect("HUD", safe).gameObject; Stretch((RectTransform)hud.transform);
            var top = new Vector2(0.5f, 1f);
            timerText = NewText(hud.transform, "0.00", 84, top, new Vector2(0, -85), new Vector2(600, 110));
            bestText = NewText(hud.transform, "", 34, top, new Vector2(0, -160), new Vector2(600, 50), FontStyle.Normal);
            bestText.color = new Color(1, 1, 1, 0.7f);

            var barBg = NewImage(hud.transform, rounded, new Color(0, 0, 0, 0.45f), top, new Vector2(-40, -225), new Vector2(640, 40));
            barBg.type = Image.Type.Sliced;
            progressFill = NewImage(barBg.transform, white, accent, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 22));
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillAmount = 0f;
            percentText = NewText(hud.transform, "%0", 40, top, new Vector2(340, -225), new Vector2(160, 60));
            percentText.alignment = TextAnchor.MiddleLeft;

            var pb = NewButton(hud.transform, "II", secondary, new Vector2(1f, 1f), new Vector2(-80, -85), new Vector2(110, 110), () => game.Pause(), out _);
            pauseButton = (RectTransform)pb.transform;

            hintText = NewText(hud.transform, "", 44, new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(980, 160), FontStyle.Bold);

            chargeRoot = NewRect("GucHalkasi", hud.transform).gameObject;
            var cr = (RectTransform)chargeRoot.transform;
            Place(cr, new Vector2(0.5f, 0f), new Vector2(0, 225), new Vector2(chargeRingSize, chargeRingSize));
            var glow = NewImage(cr, disc, new Color(0, 0, 0, 0.35f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(chargeRingSize * 0.86f, chargeRingSize * 0.86f));
            glow.raycastTarget = false;
            NewImage(cr, ring, new Color(1, 1, 1, 0.18f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(chargeRingSize, chargeRingSize));
            chargeFill = NewImage(cr, ring, accent, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(chargeRingSize, chargeRingSize));
            chargeFill.type = Image.Type.Filled;
            chargeFill.fillMethod = Image.FillMethod.Radial360;
            chargeFill.fillOrigin = (int)Image.Origin360.Top;
            chargeFill.fillClockwise = true;
            chargeFill.fillAmount = 0f;
            chargeLabel = NewText(cr, "BASILI\nTUT", 40, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240, 140));
            chargeRoot.SetActive(false);

            calloutText = NewText(hud.transform, "", 120, new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(1000, 180));
            calloutRect = calloutText.rectTransform;
            calloutText.gameObject.AddComponent<Outline>().effectColor = new Color(0.1f, 0.03f, 0.2f, 0.9f);
            calloutText.gameObject.SetActive(false);

            subText = NewText(hud.transform, "", 56, new Vector2(0.5f, 0.5f), new Vector2(0, 200), new Vector2(1000, 100));
            subText.gameObject.AddComponent<Outline>().effectColor = new Color(0.1f, 0.03f, 0.2f, 0.9f);
            subText.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ PANELLER
        void BuildMenu()
        {
            menuPanel = NewPanel("AnaMenu", new Color(panelColor.r, panelColor.g, panelColor.b, 0.55f));
            var c = new Vector2(0.5f, 0.5f);
            var title = NewText(menuPanel.transform, "HIDDEN PEAK", 130, c, new Vector2(0, 560), new Vector2(1060, 180));
            title.color = accent;
            title.gameObject.AddComponent<Outline>().effectColor = new Color(0.15f, 0.05f, 0.3f, 1f);
            var slogan = NewText(menuPanel.transform, "Risk al, duvara yaklaş, ama çarpma.\nNe kadar cesursan, o kadar hızlısın.", 38, c, new Vector2(0, 410), new Vector2(980, 130), FontStyle.Italic);
            slogan.color = new Color(1, 1, 1, 0.85f);
            NewButton(menuPanel.transform, "OYNA", accent, c, new Vector2(0, 90), new Vector2(620, 180), () => game.PlayPressed(), out var playText);
            playText.fontSize = 72; playText.color = new Color(0.15f, 0.07f, 0.25f);
            menuBest = NewText(menuPanel.transform, "", 42, c, new Vector2(0, -60), new Vector2(800, 70), FontStyle.Normal);
            NewButton(menuPanel.transform, "Nasıl Oynanır?", secondary, c, new Vector2(0, -190), new Vector2(560, 120), () => ShowTutorial(true), out _);
            NewButton(menuPanel.transform, "", secondary, c, new Vector2(0, -350), new Vector2(560, 110), () => { GameSettings.Sound = !GameSettings.Sound; RefreshSettings(); }, out soundText);
            NewButton(menuPanel.transform, "", secondary, c, new Vector2(0, -480), new Vector2(560, 110), () => { GameSettings.Vibration = !GameSettings.Vibration; RefreshSettings(); if (GameSettings.Vibration) GameSettings.Haptic(); }, out vibText);
            NewButton(menuPanel.transform, "", secondary, c, new Vector2(0, -610), new Vector2(560, 110), () => { GameSettings.ScreenShake = !GameSettings.ScreenShake; RefreshSettings(); }, out shakeText);
            RefreshSettings();
        }

        void BuildTutorial()
        {
            tutorialPanel = NewPanel("Ogretici", panelColor);
            var c = new Vector2(0.5f, 0.5f);
            NewText(tutorialPanel.transform, "Nasıl Oynanır?", 80, c, new Vector2(0, 560), new Vector2(1000, 120)).color = accent;
            var body = NewText(tutorialPanel.transform,
                "1.  Sürükle: Topu yerleştir\n\n2.  Basılı tut: Güç topla\n\n3.  Bırak: Fırlat\n\n" +
                "Her atışta görünmeyen bir duvar var.\nTop ne kadar yükseğe çıkarsa düştüğü yerde\no kadar büyük bir boya lekesi açılır.\n\n" +
                "Duvara çok yaklaşıp çarpmazsan: PERFECT!\nÇarparsan boya yok, sadece zaman kaybı.\n\nTopu boş kalan yerlere bırak.\nArenayı en kısa sürede %100 boya!",
                40, c, new Vector2(0, 40), new Vector2(980, 900), FontStyle.Normal);
            body.lineSpacing = 1.05f;
            NewButton(tutorialPanel.transform, "ANLADIM", accent, c, new Vector2(0, -560), new Vector2(560, 150), () => game.TutorialDone(), out var t);
            t.color = new Color(0.15f, 0.07f, 0.25f); t.fontSize = 60;
            tutorialPanel.SetActive(false);
        }

        void BuildPause()
        {
            pausePanel = NewPanel("Duraklat", panelColor);
            var c = new Vector2(0.5f, 0.5f);
            NewText(pausePanel.transform, "DURAKLATILDI", 90, c, new Vector2(0, 330), new Vector2(1000, 140));
            NewButton(pausePanel.transform, "DEVAM", accent, c, new Vector2(0, 80), new Vector2(580, 160), () => game.Resume(), out var t);
            t.color = new Color(0.15f, 0.07f, 0.25f); t.fontSize = 64;
            NewButton(pausePanel.transform, "ANA MENÜ", secondary, c, new Vector2(0, -120), new Vector2(580, 130), () => game.GoToMenu(), out _);
            pausePanel.SetActive(false);
        }

        void BuildResult()
        {
            resultPanel = NewPanel("Sonuc", panelColor);
            var c = new Vector2(0.5f, 0.5f);
            NewText(resultPanel.transform, "TAMAMLANDI!", 100, c, new Vector2(0, 500), new Vector2(1000, 150)).color = accent;
            resultTime = NewText(resultPanel.transform, "", 96, c, new Vector2(0, 300), new Vector2(1000, 150));
            resultBest = NewText(resultPanel.transform, "", 48, c, new Vector2(0, 170), new Vector2(1000, 80), FontStyle.Normal);
            NewButton(resultPanel.transform, "TEKRAR OYNA", accent, c, new Vector2(0, -80), new Vector2(620, 170), () => game.StartRun(), out var t);
            t.color = new Color(0.15f, 0.07f, 0.25f); t.fontSize = 60;
            NewButton(resultPanel.transform, "ANA MENÜ", secondary, c, new Vector2(0, -280), new Vector2(620, 130), () => game.GoToMenu(), out _);
            resultPanel.SetActive(false);
        }

        void RefreshSettings()
        {
            soundText.text = "Ses: " + (GameSettings.Sound ? "Açık" : "Kapalı");
            vibText.text = "Titreşim: " + (GameSettings.Vibration ? "Açık" : "Kapalı");
            shakeText.text = "Ekran Sarsıntısı: " + (GameSettings.ScreenShake ? "Açık" : "Kapalı");
        }

        // ------------------------------------------------------------------ DIŞA AÇIK
        public void ShowMenu()
        {
            CloseAll();
            menuPanel.SetActive(true);
            float best = GameSettings.BestTime;
            menuBest.text = best > 0 ? "Rekorun: " + FormatTime(best) : "Henüz rekor yok";
            RefreshSettings();
        }

        public void ShowGame()
        {
            CloseAll();
            hud.SetActive(true);
            float best = GameSettings.BestTime;
            bestText.text = best > 0 ? "Rekor: " + FormatTime(best) : "";
            SetPercent(0f, true);
            SetTimer(0f);
            ShowCharge(false);
        }

        public void ShowTutorial(bool show) { tutorialPanel.SetActive(show); }
        public void ShowPause(bool show) { pausePanel.SetActive(show); }

        public void ShowResult(float time, bool newRecord)
        {
            ShowCharge(false);
            resultPanel.SetActive(true);
            resultTime.text = "SÜREN: " + FormatTime(time);
            resultBest.text = newRecord ? "YENİ REKOR!" : "Rekorun: " + FormatTime(GameSettings.BestTime);
            resultBest.color = newRecord ? perfectColor : new Color(1, 1, 1, 0.8f);
        }

        void CloseAll()
        {
            hud.SetActive(false); menuPanel.SetActive(false); tutorialPanel.SetActive(false);
            pausePanel.SetActive(false); resultPanel.SetActive(false);
        }

        public void SetTimer(float t) => timerText.text = t.ToString("0.00", CultureInfo.InvariantCulture);
        public void SetHint(string s) => hintText.text = s;

        public void SetPercent(float p, bool instant = false)
        {
            targetPercent = p;
            if (instant) shownPercent = p;
        }

        public void ShowCharge(bool show)
        {
            chargeRoot.SetActive(show);
            // Atışta alt kısım güç halkasına ait: ipucu yazısı üste çıkar.
            var hr = hintText.rectTransform;
            if (show) Place(hr, new Vector2(0.5f, 1f), new Vector2(0, -330), new Vector2(980, 160));
            else Place(hr, new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(980, 160));
            if (show) SetCharge(0f);
        }

        public void SetCharge(float p)
        {
            chargeFill.fillAmount = p;
            chargeFill.color = Color.Lerp(accent, new Color(1f, 0.3f, 0.2f), p * p);
            chargeRoot.transform.localScale = Vector3.one * (1f + 0.06f * p);
            chargeLabel.text = p > 0f ? "%" + Mathf.RoundToInt(p * 100f) : "BASILI\nTUT";
        }

        public void Callout(string text, Color color)
        {
            calloutText.text = text;
            calloutText.color = color;
            calloutText.gameObject.SetActive(true);
            calloutT = CalloutDuration;
        }

        /// <summary>Büyük yazının altında daha küçük bilgi yazısı (ör. "Duvara 1.8 m kaldı").</summary>
        public void SubCallout(string text, Color color)
        {
            subText.text = text;
            subText.color = color;
            subText.gameObject.SetActive(true);
            subT = CalloutDuration * 1.4f;
        }

        /// <summary>Bu ekran noktası bir panel veya düğme üstünde mi? (oyun girdisini engeller)</summary>
        public bool IsBlocking(Vector2 screenPos)
        {
            if (menuPanel.activeSelf || tutorialPanel.activeSelf || pausePanel.activeSelf || resultPanel.activeSelf) return true;
            return hud.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(pauseButton, screenPos, null);
        }

        void Update()
        {
            if (!safe) return;
            if (Screen.safeArea != lastSafe || Screen.width != lastScreen.x || Screen.height != lastScreen.y) ApplySafeArea();

            float dt = Time.unscaledDeltaTime;
            shownPercent = Mathf.MoveTowards(shownPercent, targetPercent, dt * 60f);
            progressFill.fillAmount = shownPercent / 100f;
            percentText.text = "%" + Mathf.FloorToInt(shownPercent + 0.0001f);

            if (calloutT > 0f)
            {
                calloutT -= dt;
                float k = 1f - calloutT / CalloutDuration;
                float s = k < 0.15f ? Mathf.Lerp(0.4f, 1.15f, k / 0.15f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((k - 0.15f) / 0.2f));
                calloutRect.localScale = Vector3.one * s;
                var col = calloutText.color; col.a = k > 0.75f ? 1f - (k - 0.75f) / 0.25f : 1f; calloutText.color = col;
                if (calloutT <= 0f) calloutText.gameObject.SetActive(false);
            }
            if (subT > 0f)
            {
                subT -= dt;
                float total = CalloutDuration * 1.4f;
                float k = 1f - subT / total;
                subText.rectTransform.localScale = Vector3.one * (k < 0.1f ? Mathf.Lerp(0.7f, 1f, k / 0.1f) : 1f);
                var col = subText.color; col.a = k > 0.8f ? 1f - (k - 0.8f) / 0.2f : 1f; subText.color = col;
                if (subT <= 0f) subText.gameObject.SetActive(false);
            }
        }

        void ApplySafeArea()
        {
            lastSafe = Screen.safeArea;
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;
            safe.anchorMin = new Vector2(lastSafe.xMin / Screen.width, lastSafe.yMin / Screen.height);
            safe.anchorMax = new Vector2(lastSafe.xMax / Screen.width, lastSafe.yMax / Screen.height);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
        }

        // ------------------------------------------------------------------ YARDIMCILAR
        static float RoundedAlpha(int x, int y, int size, float r)
        {
            float h = size * 0.5f;
            var p = new Vector2(Mathf.Abs(x + 0.5f - h), Mathf.Abs(y + 0.5f - h));
            var q = p - new Vector2(h - r, h - r);
            float d = new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - r;
            return Mathf.Clamp01(0.5f - d);
        }

        static Sprite MakeSprite(int size, Func<int, int, float> alpha, Vector4 border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(x, y)) * 255));
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = size;
        }

        Text NewText(Transform parent, string s, int size, Vector2 anchor, Vector2 pos, Vector2 box, FontStyle style = FontStyle.Bold)
        {
            var r = NewRect("Text", parent);
            Place(r, anchor, pos, box);
            var t = r.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = s;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = textColor;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = r.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.45f);
            sh.effectDistance = new Vector2(3, -3);
            return t;
        }

        Image NewImage(Transform parent, Sprite sp, Color c, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var r = NewRect("Image", parent);
            Place(r, anchor, pos, size);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = sp;
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        Button NewButton(Transform parent, string label, Color bg, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick, out Text labelText)
        {
            var img = NewImage(parent, rounded, bg, anchor, pos, size);
            img.type = Image.Type.Sliced;
            img.raycastTarget = true;
            img.gameObject.name = "Button";
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            b.colors = colors;
            b.onClick.AddListener(() => { if (game && game.sfx) game.sfx.Click(); onClick(); });
            labelText = NewText(img.transform, label, 48, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            return b;
        }

        GameObject NewPanel(string name, Color c)
        {
            var r = NewRect(name, safe.parent);
            Stretch(r);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = white;
            img.color = c;
            img.raycastTarget = true;
            return r.gameObject;
        }
    }
}
