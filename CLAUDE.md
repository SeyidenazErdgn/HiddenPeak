# Hidden Peak — Claude Code için proje rehberi

Kullanıcı: **Naz** (bilgisayar mühendisliği 3. sınıf). **Türkçe konuş.** Ayarların nereden yapıldığını her seferinde söyle (obje → bileşen → alan); Naz ince ayarı kendisi öğrenmek istiyor.

## Oyun
- Mobil (dikey ekran), tek oyunculu, casual/speedrun. Tasarım kaynağı: `Docs/GDD.pdf` (Naz'ın gönderdiği "HIDDEN PEAK – Game Design Document").
- Döngü: üstten görünüm → topu sürükle → bırakınca kamera yana geçer → basılı tut (güç) → bırak (fırlat) → görünmeyen duvar.
  Çarpmazsa topun çıktığı yüksekliğe göre düştüğü yere PaintSplat lekesinin şekli boyanır (rastgele açı/ayna, yüksekliğe göre boyut; Naz 17 Aralık'ta dilim yerine karışık lekeyi seçti). %97'de kalan otomatik dolar. Duvara çok yaklaşırsa PERFECT (x2). %100 olunca süre durur.
- Level sistemi (17 Aralık): 10 level `Assets/HiddenPeak/Data/Levels.asset` (`LevelSet`). Levele özgü değerler (duvar aralığı, PERFECT eşiği, güç süresi, sütunlar, gökyüzü rengi, yıldız süreleri) orada, `HiddenPeakGame`'de değil. Kurulum aracı bu asset'in üstüne yazmaz.
- Bonus hedefler (17 Aralık): `BonusTargets` (`Bonuslar` objesi). Altın Halka → MEGA LEKE, Zaman Kristali → −3 sn; topu altına koyup içinden geçirince alınır. Level başına *Bonus Olasılığı* Levels.asset'te.
- Değerler "playtest ile belirlenecek": uydurma, Inspector alanı yap, varsayılan ver, Naz'a söyle.

## Teknik
- Unity **6000.3.25f1**, URP (mobil şablon), yeni Input System. Cinemachine yok, kamera geçişi `CameraRig.cs` içinde.
- Kod: `Assets/HiddenPeak/Scripts/Runtime` (namespace `HiddenPeak`). Ana bileşen: sahnedeki `Game` objesi → `HiddenPeakGame`.
- Sahne `Assets/HiddenPeak/Scenes/Game.unity`, **elle değil kodla kurulur**: menü **Hidden Peak → Sahneyi Kur** (`Scripts/Editor/HiddenPeakSetup.cs`). Sahneyi yeniden kurmak elle yapılan sahne değişikliklerini siler; kalıcı değişiklikleri kurulum koduna da yaz.
- Arayüz çalışma anında kodla kurulur (`GameUI.cs`, legacy `Text`, TMP yok).
- Sesler kodla üretilir (`ProceduralAudio.cs`).
- Modeller Blender'da kodla üretilir: `Tools/Blender/make_assets.py` → `Assets/HiddenPeak/Art/Models/*.fbx`.
  Çalıştırma: `& "C:\Program Files (x86)\Steam\steamapps\common\Blender\blender.exe" -b -P Tools/Blender/make_assets.py -- "C:/Projects/HiddenPeak/Assets/HiddenPeak/Art/Models"`
  Renkler vertex color (doku yok). Boya sıçraması `PaintSplat` modelinin `Spread` shape key'i ile oynar.
  Unity blendshape'li FBX'i MeshRenderer ile getiriyor; kurulum aracı onu SkinnedMeshRenderer'a çeviriyor.

## Unity MCP
- Editör odakta değilken MCP yavaşlayabilir. Editörde `Application.runInBackground = true` (HiddenPeakGame.Awake).
- Play modundayken script değiştirme. Değişiklikten sonra console'da hata kontrol et, gerçekten test et.

## Kurallar
- Git commit/push'u **Naz yapar**; sen komutları yaz.
- Her oturum sonunda `Docs/GELISTIRME_GUNLUGU.md` en üstüne bölüm ekle.
