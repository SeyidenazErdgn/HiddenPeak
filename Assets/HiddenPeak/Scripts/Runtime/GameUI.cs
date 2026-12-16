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
        [Tooltip("Kazanılmış yıldız rengi.")]
        public Color starOn = new Color(1f, 0.82f, 0.2f);
        [Tooltip("Kazanılmamış / kaybedilmiş yıldız rengi.")]
        public Color starOff = new Color(1f, 1f, 1f, 0.18f);

        [Header("Boyutlar")]
        [Tooltip("Basılı tutma halkasının çapı (referans piksel).")]
        public float chargeRingSize = 310f;

        HiddenPeakGame game;
        Font font;
        Sprite white, rounded, ring, disc, star;
        RectTransform safe;
        Rect lastSafe;
        Vector2Int lastScreen;

        GameObject hud, chargeRoot, menuPanel, tutorialPanel, pausePanel, resultPanel, levelPanel;
        Text timerText, bestText, percentText, hintText, calloutText, chargeLabel;
        Text menuBest, resultTime, resultBest, soundText, vibText, shakeText;
        Text levelTitleHud, starGoalText, resultTitle, resultUnlock, levelTotalText;
        Image[] hudStars = new Image[3], resultStars = new Image[3];
        Button nextButton;
        int hudStarCount = 3;
        float[] starPop = new float[3];
        float resultAnimT = -1f;
        int resultStarCount;
        LevelButton[] levelButtons;

        class LevelButton { public Button button; public Image bg; public Text number, name; public Image[] stars = new Image[3]; }
        Image progressFill, chargeFill;
        RectTransform pauseButton, calloutRect;
        float shownPercent, targetPercent, calloutT, subT;
        Text subText, bonusText;
        float bonusT, timerFlashT;
        Color timerFlashColor;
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
            star = MakeSprite(128, StarAlpha, Vector4.zero);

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
            BuildLevelSelect();
            ApplySafeArea();
        }

        // ------------------------------------------------------------------ HUD
        void BuildHud()
        {
            hud = NewRect("HUD", safe).gameObject; Stretch((RectTransform)hud.transform);
            var top = new Vector2(0.5f, 1f);
            timerText = NewText(hud.transform, "0.00", 84, top, new Vector2(0, -85), new Vector2(600, 110));
            bestText = NewText(hud.transform, "", 34, top, new Vector2(0, -160), new Vector2(700, 50), FontStyle.Normal);
            bestText.color = new Color(1, 1, 1, 0.7f);
            levelTitleHud = NewText(hud.transform, "", 36, new Vector2(0f, 1f), new Vector2(150, -70), new Vector2(280, 60));
            levelTitleHud.alignment = TextAnchor.MiddleLeft;
            levelTitleHud.color = accent;
            for (int i = 0; i < 3; i++)
                hudStars[i] = NewImage(hud.transform, star, starOn, top, new Vector2(-165 + 60 * i, -290), new Vector2(56, 56));
            starGoalText = NewText(hud.transform, "", 34, top, new Vector2(175, -290), new Vector2(300, 56), FontStyle.Normal);
            starGoalText.alignment = TextAnchor.MiddleLeft;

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

            bonusText = NewText(hud.transform, "", 76, new Vector2(0.5f, 0.5f), new Vector2(0, 470), new Vector2(1000, 120));
            bonusText.gameObject.AddComponent<Outline>().effectColor = new Color(0.1f, 0.03f, 0.2f, 0.9f);
            bonusText.gameObject.SetActive(false);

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
            NewButton(menuPanel.transform, "LEVELLER", accent, c, new Vector2(0, 90), new Vector2(620, 180), () => game.PlayPressed(), out var playText);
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
                "Duvara çok yaklaşıp çarpmazsan: PERFECT!\nÇarparsan boya yok, sadece zaman kaybı.\n\nBonus: topu havadaki halkanın/kristalin altına koy,\niçinden geçir! Halka = MEGA LEKE, Kristal = -3 sn\n\nArenayı en kısa sürede %100 boya!",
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
            NewButton(pausePanel.transform, "YENİDEN BAŞLA", secondary, c, new Vector2(0, -120), new Vector2(580, 130), () => game.StartRun(), out _);
            NewButton(pausePanel.transform, "LEVELLER", secondary, c, new Vector2(0, -280), new Vector2(580, 130), () => game.GoToLevelSelect(), out _);
            pausePanel.SetActive(false);
        }

        void BuildResult()
        {
            resultPanel = NewPanel("Sonuc", panelColor);
            var c = new Vector2(0.5f, 0.5f);
            resultTitle = NewText(resultPanel.transform, "", 80, c, new Vector2(0, 640), new Vector2(1040, 220));
            resultTitle.color = accent;
            for (int i = 0; i < 3; i++)
            {
                float big = i == 1 ? 230 : 190;
                resultStars[i] = NewImage(resultPanel.transform, star, starOff, c, new Vector2(-240 + 240 * i, i == 1 ? 420 : 390), new Vector2(big, big));
            }
            resultTime = NewText(resultPanel.transform, "", 88, c, new Vector2(0, 220), new Vector2(1000, 130));
            resultBest = NewText(resultPanel.transform, "", 46, c, new Vector2(0, 110), new Vector2(1000, 70), FontStyle.Normal);
            resultUnlock = NewText(resultPanel.transform, "", 44, c, new Vector2(0, 40), new Vector2(1000, 70));
            nextButton = NewButton(resultPanel.transform, "SONRAKİ LEVEL", accent, c, new Vector2(0, -120), new Vector2(640, 170), () => game.NextLevel(), out var t);
            t.color = new Color(0.15f, 0.07f, 0.25f); t.fontSize = 60;
            NewButton(resultPanel.transform, "TEKRAR OYNA", secondary, c, new Vector2(0, -310), new Vector2(640, 140), () => game.StartRun(), out _);
            NewButton(resultPanel.transform, "LEVELLER", secondary, c, new Vector2(0, -470), new Vector2(640, 140), () => game.GoToLevelSelect(), out _);
            resultPanel.SetActive(false);
        }

        void BuildLevelSelect()
        {
            levelPanel = NewPanel("LevelSecimi", panelColor);
            var c = new Vector2(0.5f, 0.5f);
            NewText(levelPanel.transform, "LEVELLER", 96, c, new Vector2(0, 760), new Vector2(1000, 140)).color = accent;
            NewImage(levelPanel.transform, star, starOn, c, new Vector2(-75, 650), new Vector2(64, 64));
            levelTotalText = NewText(levelPanel.transform, "", 48, c, new Vector2(115, 650), new Vector2(300, 70));
            levelTotalText.alignment = TextAnchor.MiddleLeft;

            int count = game.LevelCount;
            levelButtons = new LevelButton[count];
            const int cols = 3;
            for (int i = 0; i < count; i++)
            {
                int idx = i;
                int row = i / cols, col = i % cols;
                // Son satır eksikse ortala
                int inRow = Mathf.Min(cols, count - row * cols);
                float x = (col - (inRow - 1) * 0.5f) * 320f;
                float y = 450f - row * 300f;
                var lb = new LevelButton();
                lb.button = NewButton(levelPanel.transform, "", secondary, c, new Vector2(x, y), new Vector2(290, 270), () => game.StartLevel(idx), out _);
                lb.bg = lb.button.GetComponent<Image>();
                lb.number = NewText(lb.button.transform, (i + 1).ToString(), 96, c, new Vector2(0, 40), new Vector2(280, 120));
                lb.name = NewText(lb.button.transform, game.levels[i].name, 30, c, new Vector2(0, -38), new Vector2(280, 44), FontStyle.Normal);
                for (int s = 0; s < 3; s++)
                    lb.stars[s] = NewImage(lb.button.transform, star, starOff, c, new Vector2(-62 + 62 * s, -95), new Vector2(54, 54));
                levelButtons[i] = lb;
            }
            NewButton(levelPanel.transform, "GERİ", secondary, c, new Vector2(0, -800), new Vector2(460, 120), () => game.GoToMenu(), out _);
            levelPanel.SetActive(false);
        }

        void RefreshLevelSelect()
        {
            int count = game.LevelCount;
            levelTotalText.text = GameSettings.TotalStars(count) + " / " + (count * 3);
            for (int i = 0; i < levelButtons.Length; i++)
            {
                var lb = levelButtons[i];
                bool open = GameSettings.IsUnlocked(i);
                int stars = GameSettings.GetStars(i);
                lb.button.interactable = open;
                lb.bg.color = open ? (stars > 0 ? secondary : Color.Lerp(secondary, accent, 0.35f)) : new Color(0.2f, 0.17f, 0.3f, 0.9f);
                lb.number.text = open ? (i + 1).ToString() : "?";
                lb.number.color = open ? textColor : new Color(1, 1, 1, 0.35f);
                lb.name.text = open ? game.levels[i].name : "Kilitli";
                lb.name.color = open ? new Color(1, 1, 1, 0.85f) : new Color(1, 1, 1, 0.35f);
                for (int s = 0; s < 3; s++)
                {
                    lb.stars[s].color = s < stars ? starOn : starOff;
                    lb.stars[s].gameObject.SetActive(open);
                }
            }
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
            int count = game.LevelCount;
            int total = GameSettings.TotalStars(count);
            menuBest.text = total > 0 ? "Yıldızların: " + total + " / " + (count * 3) : "Hadi ilk levele!";
            RefreshSettings();
        }

        public void ShowGame()
        {
            CloseAll();
            hud.SetActive(true);
            float best = GameSettings.GetBest(game.LevelIndex);
            bestText.text = best > 0 ? "Rekor: " + FormatTime(best) : "";
            levelTitleHud.text = "LEVEL " + (game.LevelIndex + 1);
            hudStarCount = 3;
            for (int i = 0; i < 3; i++) { hudStars[i].color = starOn; hudStars[i].rectTransform.localScale = Vector3.one; starPop[i] = 0f; }
            UpdateStarGoal(0f);
            SetPercent(0f, true);
            SetTimer(0f);
            ShowCharge(false);
        }

        public void ShowTutorial(bool show) { tutorialPanel.SetActive(show); }
        public void ShowPause(bool show) { pausePanel.SetActive(show); }

        public void ShowLevelSelect()
        {
            CloseAll();
            RefreshLevelSelect();
            levelPanel.SetActive(true);
        }

        public void ShowResult(float time, int stars, bool newRecord, bool unlockedNext, bool hasNext)
        {
            ShowCharge(false);
            resultPanel.SetActive(true);
            var L = game.Level;
            resultTitle.text = "LEVEL " + (game.LevelIndex + 1) + "\n" + L.name.ToUpper(new CultureInfo("tr-TR"));
            resultTime.text = "SÜREN: " + FormatTime(time);
            resultBest.text = newRecord ? "YENİ REKOR!" : "Rekorun: " + FormatTime(GameSettings.GetBest(game.LevelIndex));
            resultBest.color = newRecord ? perfectColor : new Color(1, 1, 1, 0.8f);
            if (stars < 3)
            {
                float goal = stars == 2 ? L.threeStarTime : L.twoStarTime;
                resultUnlock.text = (stars + 1) + ". yıldız için " + FormatTime(goal) + " altı gerek";
                resultUnlock.color = new Color(1, 1, 1, 0.75f);
            }
            else { resultUnlock.text = "Mükemmel! 3 yıldız!"; resultUnlock.color = perfectColor; }
            if (unlockedNext) { resultUnlock.text = "LEVEL " + (game.LevelIndex + 2) + " AÇILDI!"; resultUnlock.color = accent; }
            nextButton.gameObject.SetActive(hasNext);
            resultStarCount = stars;
            for (int i = 0; i < 3; i++) { resultStars[i].color = starOff; resultStars[i].rectTransform.localScale = Vector3.one; }
            resultAnimT = 0f;
        }

        /// <summary>Oyun sırasında: süre yıldız sınırlarını geçtikçe üstteki yıldızlar söner.</summary>
        public void UpdateStarGoal(float elapsed)
        {
            var L = game.Level;
            int now = L.StarsFor(elapsed);
            if (now < hudStarCount)
            {
                for (int i = now; i < hudStarCount; i++) { hudStars[i].color = starOff; starPop[i] = 1f; }
                hudStarCount = now;
                if (game.sfx) game.sfx.Click();
            }
            if (now == 3) starGoalText.text = "≤ " + FormatTime(L.threeStarTime);
            else if (now == 2) starGoalText.text = "≤ " + FormatTime(L.twoStarTime);
            else starGoalText.text = "Bitir!";
            starGoalText.color = now == 3 ? new Color(1, 1, 1, 0.85f) : now == 2 ? new Color(1f, 0.85f, 0.5f) : new Color(1f, 0.6f, 0.5f);
        }

        void CloseAll()
        {
            hud.SetActive(false); menuPanel.SetActive(false); tutorialPanel.SetActive(false);
            pausePanel.SetActive(false); resultPanel.SetActive(false); levelPanel.SetActive(false);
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
            if (show) Place(hr, new Vector2(0.5f, 1f), new Vector2(0, -410), new Vector2(980, 160));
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

        /// <summary>Bonus toplanınca çıkan yazı (PERFECT yazısının üstünde, onunla çakışmaz).</summary>
        public void BonusCallout(string text, Color color)
        {
            bonusText.text = text;
            bonusText.color = color;
            bonusText.gameObject.SetActive(true);
            bonusT = CalloutDuration * 1.3f;
        }

        /// <summary>Süre yazısını bir an renklendirir (ör. Zaman Kristali).</summary>
        public void FlashTimer(Color c)
        {
            timerFlashColor = c;
            timerFlashT = 1f;
        }

        /// <summary>Bu ekran noktası bir panel veya düğme üstünde mi? (oyun girdisini engeller)</summary>
        public bool IsBlocking(Vector2 screenPos)
        {
            if (menuPanel.activeSelf || tutorialPanel.activeSelf || pausePanel.activeSelf || resultPanel.activeSelf || levelPanel.activeSelf) return true;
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
            for (int i = 0; i < 3; i++)
                if (starPop[i] > 0f)
                {
                    starPop[i] = Mathf.Max(0f, starPop[i] - dt * 2.5f);
                    hudStars[i].rectTransform.localScale = Vector3.one * (1f + 0.6f * Mathf.Sin(starPop[i] * Mathf.PI));
                }
            if (resultAnimT >= 0f && resultPanel.activeSelf)
            {
                float prev = resultAnimT;
                resultAnimT += dt;
                for (int i = 0; i < resultStarCount; i++)
                {
                    float st = 0.35f + i * 0.35f;
                    if (prev < st && resultAnimT >= st)
                    {
                        resultStars[i].color = starOn;
                        if (game.sfx) game.sfx.Ding();
                        GameSettings.Haptic(20);
                    }
                    float k = Mathf.Clamp01((resultAnimT - st) / 0.3f);
                    if (resultAnimT >= st) resultStars[i].rectTransform.localScale = Vector3.one * (k < 1f ? Mathf.Lerp(1.8f, 1f, k * k) : 1f);
                }
                if (resultAnimT > 2f) resultAnimT = -1f;
            }
            if (bonusT > 0f)
            {
                bonusT -= dt;
                float total = CalloutDuration * 1.3f;
                float k = 1f - bonusT / total;
                bonusText.rectTransform.localScale = Vector3.one * (k < 0.12f ? Mathf.Lerp(0.3f, 1.2f, k / 0.12f) : Mathf.Lerp(1.2f, 1f, Mathf.Clamp01((k - 0.12f) / 0.2f)));
                var col = bonusText.color; col.a = k > 0.8f ? 1f - (k - 0.8f) / 0.2f : 1f; bonusText.color = col;
                if (bonusT <= 0f) bonusText.gameObject.SetActive(false);
            }
            if (timerFlashT > 0f)
            {
                timerFlashT = Mathf.Max(0f, timerFlashT - dt * 1.2f);
                timerText.color = Color.Lerp(textColor, timerFlashColor, timerFlashT);
                timerText.rectTransform.localScale = Vector3.one * (1f + 0.25f * timerFlashT * timerFlashT);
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

        /// <summary>5 köşeli yıldız (yazı tipine güvenmeden kendimiz çiziyoruz).</summary>
        static float StarAlpha(int x, int y)
        {
            var p = new Vector2(x + 0.5f - 64f, y + 0.5f - 64f);
            float d = p.magnitude;
            float a = Mathf.Atan2(p.x, p.y); // yukarı = 0
            float seg = Mathf.PI * 2f / 5f;
            float t = Mathf.Repeat(a, seg) / seg;           // 0..1 bir uçtan diğerine
            float tri = Mathf.Abs(t - 0.5f) * 2f;           // uçta 1, iki uç arasında 0
            const float outer = 62f, inner = 26f;
            // köşeler arası düz kenar: iç ve dış yarıçap arasında 1/r ile interpolasyon
            float edge = 1f / Mathf.Lerp(1f / inner, 1f / outer, tri);
            return Mathf.Clamp01(edge - d + 0.5f);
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
