using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HiddenPeak
{
    public enum GamePhase { Menu, Placing, ToSide, Aiming, Flying, Resolving, Finished }

    /// <summary>
    /// Hidden Peak — Normal Mod. Akış:
    /// Üstten görünüm: topu sürükle → bırakınca yan görünüm → basılı tut (güç) → bırak (fırlat)
    /// → görünmeyen duvar: çarparsa boya yok / çarpmazsa düştüğü yere yüksekliğe göre leke boyanır (PERFECT x2)
    /// → %100 olunca süre durur, sonuç ekranı.
    /// Genel denge değerleri bu bileşenin Inspector'ında ("Game" objesi), levele özgü olanlar Levels.asset'te.
    /// </summary>
    public class HiddenPeakGame : MonoBehaviour
    {
        [Header("Sahne Bağlantıları")]
        public CameraRig cameraRig;
        public PaintableArena arena;
        public InvisibleWall wall;
        public Transform ball;
        [Tooltip("Topun görsel modeli (ezilip uzama animasyonu bunun üstünde).")]
        public Transform ballVisual;
        public Transform ballShadow;
        public TrailRenderer ballTrail;
        public PaintSplash splash;
        public ProceduralAudio sfx;
        public GameUI ui;
        [Tooltip("Yerleştirirken merkezden topa giden çizgi (dilimin yönü).")]
        public LineRenderer aimLine;
        [Tooltip("Yerleştirirken topun altındaki halka (parmak topu kapatsa da görünür).")]
        public LineRenderer placeRing;
        [Tooltip("Levelin taş sütunlarını dizen bileşen.")]
        public ArenaObstacles obstacles;
        [Tooltip("Bonus hedefler (Altın Halka, Zaman Kristali).")]
        public BonusTargets bonuses;

        [Header("Leveller")]
        [Tooltip("Level listesi (Assets/HiddenPeak/Data/Levels.asset). Duvar, PERFECT eşiği, güç süresi, sütunlar ve yıldız süreleri orada.")]
        public LevelSet levels;
        [Tooltip("'Duvar İpucu' açık levellerde nişan alırken duvarın soluklugu (0-1).")]
        [Range(0f, 1f)] public float wallHintAlpha = 0.22f;

        [Header("Top")]
        [Tooltip("Topun yarıçapı (m).")]
        public float ballRadius = 0.35f;
        [Tooltip("Top merkezden en az bu kadar uzağa konabilir.")]
        public float minPlaceRadius = 0.6f;
        [Tooltip("Top merkezden en fazla bu kadar uzağa konabilir.")]
        public float maxPlaceRadius = 4.4f;
        [Tooltip("Yerçekimi (m/sn²). Büyüdükçe atış daha hızlı biter.")]
        public float gravity = 24f;

        [Header("Güç Toplama (dolma süresi levelde)")]
        [Tooltip("%0 güçte topun çıkacağı yükseklik (m).")]
        public float minShotHeight = 1f;
        [Tooltip("%100 güçte topun çıkacağı yükseklik (m). En yüksek duvardan büyük olmalı ki tam güç riskli olsun.")]
        public float maxShotHeight = 14f;

        [Header("Görünmeyen Duvar (yükseklik ve PERFECT eşiği levelde)")]
        [Tooltip("Atıştan sonra 'Duvara X m kaldı' yazısı ve duvarın bir an görünmesi.")]
        public bool showWallDistance = true;

        [Header("Boyama (playtest ile ayarlanacak)")]
        [Tooltip("Lekenin en küçük boyutu (1 = Blender modelinin kendi boyu, ana gövde ~1 m yarıçap).")]
        public float splatBaseScale = 0.6f;
        [Tooltip("Topun çıktığı her metre için leke ne kadar büyüsün.")]
        public float splatScalePerMeter = 0.1f;
        [Tooltip("Lekenin en büyük boyutu (PERFECT çarpanından önce).")]
        public float maxSplatScale = 2.2f;
        [Tooltip("PERFECT'te boyanan ALAN kaç katına çıkar. GDD başlangıç değeri: x2.")]
        public float perfectAreaMultiplier = 2f;
        [Tooltip("Boyanın zemine yayılma süresi (sn).")]
        public float paintSpreadDuration = 0.7f;
        [Tooltip("Boyama bu yüzdeye gelince kalan küçük boşluklar kendiliğinden dolar ve oyun biter.")]
        [Range(80f, 100f)] public float autoCompletePercent = 97f;
        [Tooltip("Her atışta sırayla kullanılan canlı boya renkleri.")]
        public Color[] paintPalette =
        {
            new Color(1f, 0.25f, 0.55f), new Color(0.15f, 0.85f, 1f), new Color(0.55f, 1f, 0.2f),
            new Color(1f, 0.55f, 0.1f), new Color(0.7f, 0.35f, 1f), new Color(1f, 0.9f, 0.15f)
        };

        [Header("Akış")]
        [Tooltip("Duvara çarptıktan sonra yeni atışa kadar ek bekleme (sn). GDD: 1–2 sn düşünülebilir.")]
        public float failRetryDelay = 0.5f;
        [Tooltip("%100 olduktan sonra sonuç ekranı gelene kadar bekleme (sn).")]
        public float resultDelay = 1.2f;

        public GamePhase Phase { get; private set; } = GamePhase.Menu;
        public float ElapsedTime { get; private set; }
        public float WallHeight => wall ? wall.Height : 0f;
        public bool Paused { get; private set; }
        public int LevelIndex { get; private set; }
        public LevelData Level => levels[LevelIndex];
        public int LevelCount => levels ? levels.Count : 0;

        bool timerRunning, dragging, charging, ignoreUntilRelease;
        float power, height, velocity, apex, wallH;
        bool hitWall, apexReached, perfect, megaPending;
        int shotIndex;
        Vector3 ballXZ;

        float FloorY => arena.FloorY;

        void Awake()
        {
            Application.targetFrameRate = 60;
#if UNITY_EDITOR
            // Telefonda arka plana alınınca oyun durur; editörde ise test ederken pencere odakta olmasa da çalışsın.
            Application.runInBackground = true;
#endif
        }

        void Start()
        {
            if (!levels || levels.Count == 0) levels = LevelSet.CreateDefault();
            ui.Build(this);
            arena.SetStampShape(splash.GetStampTriangles());
            arena.ResetPaint();
            ballXZ = arena.Center + new Vector3(0f, 0f, -2.6f);
            SetBall(0f);
            GoToMenu();
        }

        // ------------------------------------------------------------------ MENÜ / AKIŞ
        bool pendingStart;

        /// <summary>Ana menüdeki OYNA: level seçim ekranı.</summary>
        public void PlayPressed() => ui.ShowLevelSelect();

        /// <summary>Level seçim ekranından bir level.</summary>
        public void StartLevel(int index)
        {
            if (!GameSettings.IsUnlocked(index)) return;
            LevelIndex = Mathf.Clamp(index, 0, LevelCount - 1);
            if (!GameSettings.TutorialSeen) { pendingStart = true; ui.ShowTutorial(true); return; }
            StartRun();
        }

        public void NextLevel()
        {
            if (LevelIndex + 1 < LevelCount) StartLevel(LevelIndex + 1);
            else GoToLevelSelect();
        }

        public void TutorialDone()
        {
            GameSettings.TutorialSeen = true;
            ui.ShowTutorial(false);
            if (pendingStart && Phase == GamePhase.Menu) { pendingStart = false; StartRun(); }
        }

        void ApplyLevel()
        {
            var L = Level;
            RenderSettings.fogColor = L.skyColor;
            if (cameraRig && cameraRig.cam) cameraRig.cam.backgroundColor = L.skyColor;
            arena.SetBlockers(L.pillars);
            if (obstacles) obstacles.Build(L.pillars, arena.Center, FloorY);
            ballXZ = ClampPlacement(ballXZ);
            SetBall(0f);
        }

        public void StartRun()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            Paused = false;
            ApplyLevel();
            if (bonuses) bonuses.Clear();
            wall.Hide();
            ElapsedTime = 0f;
            timerRunning = false;
            shotIndex = 0;
            ui.ShowGame();
            cameraRig.GoTop();
            ignoreUntilRelease = true;
            EnterPlacing();
        }

        public void GoToMenu()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            Paused = false;
            charging = dragging = false;
            sfx.StopCharge();
            Phase = GamePhase.Menu;
            timerRunning = false;
            if (bonuses) bonuses.Clear();
            wall.Hide();
            ShowPlacementGuides(false);
            ballTrail.emitting = false;
            cameraRig.GoTop();
            ui.ShowMenu();
        }

        public void GoToLevelSelect()
        {
            GoToMenu();
            ui.ShowLevelSelect();
        }

        public void Pause()
        {
            if (Paused || Phase == GamePhase.Menu || Phase == GamePhase.Finished) return;
            Paused = true;
            Time.timeScale = 0f;
            // Kesintide atışın yanlışlıkla tetiklenmemesi için gücü sıfırla.
            if (charging) { charging = false; power = 0f; ui.SetCharge(0f); ballVisual.localScale = Vector3.one; }
            sfx.StopCharge();
            if (dragging) { dragging = false; }
            ui.ShowPause(true);
        }

        public void Resume()
        {
            if (!Paused) return;
            Paused = false;
            Time.timeScale = 1f;
            ignoreUntilRelease = true;
            ui.ShowPause(false);
        }

        void OnApplicationPause(bool paused) { if (paused) Pause(); }
#if !UNITY_EDITOR
        void OnApplicationFocus(bool focus) { if (!focus) Pause(); }
#endif

        void EnterPlacing()
        {
            Phase = GamePhase.Placing;
            ui.ShowCharge(false);
            ui.SetHint(shotIndex == 0 && !timerRunning ? "Sürükle: Topu yerleştir\n(süre ilk dokunuşta başlar)" : "Sürükle: Topu yerleştir");
            ShowPlacementGuides(true);
        }

        // ------------------------------------------------------------------ GİRDİ
        void Update()
        {
            if (Phase != GamePhase.Menu && Phase != GamePhase.Finished && timerRunning && !Paused)
                ElapsedTime += Time.deltaTime;
            if (Phase != GamePhase.Menu) { ui.SetTimer(ElapsedTime); if (Phase != GamePhase.Finished) ui.UpdateStarGoal(ElapsedTime); }

            var pointer = Pointer.current;
            bool pressed = pointer != null && pointer.press.isPressed;
            bool down = pointer != null && pointer.press.wasPressedThisFrame;
            bool up = pointer != null && pointer.press.wasReleasedThisFrame;
            Vector2 pos = pointer != null ? pointer.position.ReadValue() : Vector2.zero;

            if (ignoreUntilRelease)
            {
                if (!pressed) ignoreUntilRelease = false;
                down = false; up = false; pressed = false;
            }
            if (Paused) return;

            switch (Phase)
            {
                case GamePhase.Placing: UpdatePlacing(pressed, down, up, pos); break;
                case GamePhase.Aiming: UpdateAiming(pressed, down, up, pos); break;
                case GamePhase.Flying: UpdateFlight(); break;
            }
            UpdateBallExtras();
        }

        void UpdatePlacing(bool pressed, bool down, bool up, Vector2 pos)
        {
            if (down && !ui.IsBlocking(pos))
            {
                dragging = true;
                if (!timerRunning) { timerRunning = true; ui.SetHint("Sürükle: Topu yerleştir"); }
            }
            if (dragging && pressed && RaycastFloor(pos, out var hit))
            {
                ballXZ = ClampPlacement(hit);
                SetBall(0f);
            }
            if (dragging && (up || !pressed))
            {
                dragging = false;
                StartCoroutine(GoToSide());
            }
        }

        /// <summary>Topu arena içinde ve sütunların dışında tutar.</summary>
        Vector3 ClampPlacement(Vector3 p)
        {
            for (int i = 0; i < 2; i++)
            {
                Vector3 rel = p - arena.Center; rel.y = 0f;
                if (rel.sqrMagnitude < 0.0001f) rel = Vector3.back * minPlaceRadius;
                float r = Mathf.Clamp(rel.magnitude, minPlaceRadius, maxPlaceRadius);
                p = arena.Center + rel.normalized * r;
                if (obstacles) p = obstacles.PushOut(p, ballRadius);
            }
            return p;
        }

        IEnumerator GoToSide()
        {
            Phase = GamePhase.ToSide;
            ShowPlacementGuides(false);
            ui.SetHint("");
            wallH = Random.Range(Level.minWallHeight, Level.maxWallHeight);
            wall.SetHeight(FloorY, wallH);
            wall.Hide();
            if (Level.showWallHint) wall.SetHint(wallHintAlpha);
            cameraRig.GoSide(ball.position);
            yield return null;
            while (cameraRig.IsMoving) yield return null;
            Phase = GamePhase.Aiming;
            power = 0f;
            ui.ShowCharge(true);
            ui.SetHint("Basılı tut: Güç topla\nBırak: Fırlat");
        }

        void UpdateAiming(bool pressed, bool down, bool up, Vector2 pos)
        {
            if (!charging && down && !ui.IsBlocking(pos))
            {
                charging = true;
                power = 0f;
                sfx.StartCharge();
            }
            if (!charging) return;
            power = Mathf.Min(1f, power + Time.deltaTime / Mathf.Max(0.05f, Level.chargeTime));
            ui.SetCharge(power);
            sfx.SetCharge(power);
            float squash = 1f - 0.18f * power;
            ballVisual.localScale = new Vector3(2f - squash, squash, 2f - squash);
            if (up || !pressed) Launch();
        }

        void Launch()
        {
            charging = false;
            sfx.StopCharge();
            sfx.Whoosh();
            float targetHeight = Mathf.Lerp(minShotHeight, maxShotHeight, power);
            velocity = Mathf.Sqrt(2f * gravity * targetHeight);
            height = 0f;
            apex = 0f;
            hitWall = apexReached = perfect = megaPending = false;
            ballTrail.Clear();
            ballTrail.emitting = true;
            ui.ShowCharge(false);
            ui.SetHint("");
            Phase = GamePhase.Flying;
            StartCoroutine(Squash(new Vector3(0.75f, 1.35f, 0.75f), 0.25f));
        }

        void UpdateFlight()
        {
            float dt = Time.deltaTime;
            float prevHeight = height;
            velocity -= gravity * dt;
            height += velocity * dt;

            float clearance = wallH - (height + 2f * ballRadius);
            if (!hitWall) wall.SetClearance(clearance);

            if (!hitWall && clearance <= 0f)
            {
                hitWall = true;
                height = wallH - 2f * ballRadius;
                apex = height;
                velocity = -Mathf.Abs(velocity) * 0.2f;
                OnHitWall();
            }
            if (!hitWall && bonuses && velocity > 0f)
                OnBonus(bonuses.TryCollect(ballXZ, prevHeight + ballRadius, height + ballRadius));
            if (!apexReached && velocity <= 0f)
            {
                apexReached = true;
                if (!hitWall)
                {
                    apex = height;
                    float gap = wallH - (apex + 2f * ballRadius);
                    if (gap <= Level.perfectDistance) { perfect = true; OnPerfect(); }
                    if (showWallDistance)
                    {
                        wall.Peek();
                        string m = gap.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
                        ui.SubCallout(perfect ? "Duvara sadece " + m + " m!" : "Duvara " + m + " m kaldı", perfect ? ui.perfectColor : Color.white);
                    }
                }
            }
            if (velocity < 0f && height <= 0f)
            {
                height = 0f;
                SetBall(0f);
                Land();
                return;
            }
            SetBall(height);
        }

        void OnHitWall()
        {
            wall.Flash();
            sfx.Thud();
            GameSettings.Haptic(45);
            cameraRig.Shake(1f, 0.3f);
            splash.Puff(ball.position + Vector3.up * ballRadius, new Color(0.65f, 0.6f, 0.7f), 16);
            ui.Callout("ÇARPTI!", ui.failColor);
            StartCoroutine(Squash(new Vector3(1.4f, 0.6f, 1.4f), 0.2f));
        }

        void OnBonus(BonusType b)
        {
            if (b == BonusType.None) return;
            sfx.Ding();
            GameSettings.Haptic(30);
            cameraRig.Shake(0.4f, 0.15f);
            if (b == BonusType.MegaRing)
            {
                megaPending = true;
                splash.Puff(ball.position, bonuses.ringColor, 24);
                ui.BonusCallout("MEGA LEKE!", bonuses.ringColor);
            }
            else
            {
                ElapsedTime = Mathf.Max(0f, ElapsedTime - bonuses.timeBonusSeconds);
                splash.Puff(ball.position, bonuses.crystalColor, 24);
                ui.BonusCallout("-" + bonuses.timeBonusSeconds.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " SN!", bonuses.crystalColor);
                ui.FlashTimer(bonuses.crystalColor);
            }
        }

        /// <summary>Atış bitti: bonusun ömrünü azalt, gerekirse yenisini çıkar.</summary>
        void BonusAfterShot()
        {
            if (bonuses) bonuses.AfterShot(Level.bonusChance, Level, arena, obstacles, minPlaceRadius, maxPlaceRadius, ballRadius);
        }

        void OnPerfect()
        {
            wall.Flash();
            sfx.Ding();
            GameSettings.Haptic(25);
            cameraRig.PerfectZoom(ball.position);
            cameraRig.Shake(0.5f, 0.2f);
            ui.Callout("PERFECT!", ui.perfectColor);
        }

        void Land()
        {
            ballTrail.emitting = false;
            Phase = GamePhase.Resolving;
            StartCoroutine(Squash(new Vector3(1.45f, 0.55f, 1.45f), 0.3f));
            if (hitWall) StartCoroutine(AfterFail());
            else StartCoroutine(AfterSuccess());
        }

        IEnumerator AfterFail()
        {
            splash.Puff(new Vector3(ball.position.x, FloorY + 0.05f, ball.position.z), new Color(0.5f, 0.45f, 0.6f), 10);
            yield return new WaitForSeconds(0.35f + failRetryDelay);
            wall.Hide();
            cameraRig.GoTop();
            while (cameraRig.IsMoving) yield return null;
            BonusAfterShot();
            EnterPlacing();
        }

        IEnumerator AfterSuccess()
        {
            float scale = Mathf.Min(maxSplatScale, splatBaseScale + apex * splatScalePerMeter);
            if (perfect) scale *= Mathf.Sqrt(perfectAreaMultiplier); // alan x2 → boyut x1.41
            if (megaPending && bonuses) scale *= Mathf.Sqrt(bonuses.megaAreaMultiplier);
            float rot = Random.Range(0f, 360f);
            bool mirror = Random.value < 0.5f;
            Color color = paintPalette.Length > 0 ? paintPalette[shotIndex % paintPalette.Length] : Color.magenta;
            shotIndex++;
            Vector3 floorPos = new Vector3(ball.position.x, FloorY, ball.position.z);
            splash.Splash(floorPos, color, scale, rot, mirror, perfect || megaPending);
            if (megaPending) cameraRig.Shake(0.8f, 0.3f);
            sfx.Splash();
            GameSettings.Haptic(15);
            yield return new WaitForSeconds(0.2f);
            cameraRig.GoTop();
            yield return arena.Paint(floorPos, scale, rot, mirror, color, paintSpreadDuration);
            ui.SetPercent(arena.Percent);
            wall.Hide();
            while (cameraRig.IsMoving) yield return null;
            if (!arena.IsComplete && arena.Percent >= autoCompletePercent)
            {
                // Son küçük boşlukları avlamak sıkıcı olmasın: kalanı tek seferde doldur.
                splash.Splash(arena.Center, color, true);
                sfx.Splash();
                yield return arena.FillRemaining(color, 0.6f);
                ui.SetPercent(100f);
            }
            if (arena.IsComplete) { if (bonuses) bonuses.Clear(); StartCoroutine(Finish()); }
            else { BonusAfterShot(); EnterPlacing(); }
        }

        IEnumerator Finish()
        {
            Phase = GamePhase.Finished;
            timerRunning = false;
            ui.SetHint("");
            float time = ElapsedTime;
            int stars = Level.StarsFor(time);
            bool wasNextLocked = LevelIndex + 1 < LevelCount && !GameSettings.IsUnlocked(LevelIndex + 1);
            bool record = GameSettings.SaveResult(LevelIndex, time, stars);
            bool unlockedNext = wasNextLocked && GameSettings.IsUnlocked(LevelIndex + 1);
            ui.SetPercent(100f);
            ui.Callout("%100!", ui.perfectColor);
            sfx.Win();
            GameSettings.Haptic(40);
            for (int i = 0; i < 6; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                float r = Random.Range(0.5f, 4f);
                splash.Splash(arena.Center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), paintPalette[i % paintPalette.Length], false);
                yield return new WaitForSeconds(0.12f);
            }
            yield return new WaitForSeconds(resultDelay);
            ui.ShowResult(time, stars, record, unlockedNext, LevelIndex + 1 < LevelCount);
        }

        // ------------------------------------------------------------------ TOP GÖRSELİ
        void SetBall(float h)
        {
            ball.position = new Vector3(ballXZ.x, FloorY + ballRadius + h, ballXZ.z);
        }

        void UpdateBallExtras()
        {
            if (ballShadow)
            {
                float h = ball.position.y - FloorY - ballRadius;
                ballShadow.position = new Vector3(ball.position.x, FloorY + 0.03f, ball.position.z);
                float s = Mathf.Lerp(1.1f, 0.35f, Mathf.Clamp01(h / 10f));
                ballShadow.localScale = new Vector3(s, s, s);
            }
            if (aimLine && aimLine.enabled)
            {
                aimLine.SetPosition(0, arena.Center + Vector3.up * 0.04f);
                aimLine.SetPosition(1, new Vector3(ball.position.x, FloorY + 0.04f, ball.position.z));
            }
            if (placeRing && placeRing.enabled)
            {
                int n = placeRing.positionCount;
                float pulse = 0.62f + 0.06f * Mathf.Sin(Time.unscaledTime * 5f);
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    placeRing.SetPosition(i, new Vector3(ball.position.x + Mathf.Cos(a) * pulse, FloorY + 0.05f, ball.position.z + Mathf.Sin(a) * pulse));
                }
            }
        }

        void ShowPlacementGuides(bool show)
        {
            if (aimLine) aimLine.enabled = show;
            if (placeRing) placeRing.enabled = show;
        }

        IEnumerator Squash(Vector3 peak, float time)
        {
            float t = 0f;
            while (t < time)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / time);
                // sönümlü yay: hedefe gider, geri sekip oturur
                float w = Mathf.Sin(k * Mathf.PI) * (1f - k * 0.5f);
                ballVisual.localScale = Vector3.LerpUnclamped(Vector3.one, peak, w);
                yield return null;
            }
            ballVisual.localScale = Vector3.one;
        }

        bool RaycastFloor(Vector2 screen, out Vector3 point)
        {
            var ray = cameraRig.cam.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.up, new Vector3(0f, FloorY + ballRadius, 0f));
            if (plane.Raycast(ray, out float d)) { point = ray.GetPoint(d); return true; }
            point = default;
            return false;
        }
    }
}
