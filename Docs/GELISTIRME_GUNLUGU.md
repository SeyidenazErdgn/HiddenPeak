# Hidden Peak — Geliştirme Günlüğü

## 17 Aralık 2026 (3) — Bonus hedefler

**Yapılanlar**
- İki bonus (`BonusTargets.cs`, sahnede `Bonuslar` objesi). Arenanın boyanmamış bir yerinin üstünde havada asılı dururlar; yerde renkli bir halka, yerden bonusa uzanan bir ışık huzmesi var. Topu altına koyup içinden geçirirsen toplanır:
  - **Altın Halka** (Blender `BonusRing.fbx`): levelin duvar aralığında bir yükseklikte durur → o atışta **MEGA LEKE** (alan x2.5). Risk: duvar halkadan alçaksa top duvara çarpar.
  - **Zaman Kristali** (Blender `TimeCrystal.fbx`): 2–4 m'de durur → süreden **−3 sn**, süre yazısı yeşil yanıp büyür.
- Arenada aynı anda en fazla 1 bonus olur. Her atıştan sonra levelin *Bonus Olasılığı* ile yenisi çıkar. 3 atış içinde alınmazsa kaybolur; son atışta yanıp söner.
- Bonus yazısı ayrı bir satırda çıkıyor, PERFECT yazısıyla çakışmıyor. Öğretici metne bonus satırı eklendi.

**Test (editör)**
- Altın Halka topun üstünde 3 m'de: yan görünümde halka ve huzme görünüyor; içinden geçince MEGA, tek atışta %25.5 (normal atış ≈ %9) ✅
- Zaman Kristali 2.6 m'de: süre 3 sn geri gitti ✅
- Ömür: 3 atış sonra kayboldu; olasılık 1 iken yenisi boyanmamış yerde çıktı ✅. Konsolda hata yok.
- Not: MCP ile ekran görüntüsü ~10 sn sürdüğü için "MEGA LEKE!" / "-3 SN!" yazısı normal animasyonuyla fotoğraflanamadı; yazının konumu doğrulandı.

**Ayar yerleri**
- `Bonuslar` → `BonusTargets`: *Ring Share* (halka/kristal oranı, 0.5), *Life Shots* (3), *Collect Radius* (0.7 m), *Crystal Height* (2–4 m), *Ring Top Margin* (1.5 m), *Time Bonus Seconds* (3), *Mega Area Multiplier* (2.5), renkler, dönme/salınım.
- Level başına bonus olasılığı: `Assets/HiddenPeak/Data/Levels.asset` → her level → *Bonus Olasılığı* (şu an hepsi 0.35; 0 = o levelde bonus yok).

**Sıradaki:** Naz'ın playtest'i (yıldız süreleri, bonus sıklığı), sonra Android build.

## 17 Aralık 2026 (2) — Level sistemi

**Yapılanlar**
- 10 level (`Assets/HiddenPeak/Data/Levels.asset`, sınıf `LevelSet` / `LevelData`). Her levelde: duvar aralığı, PERFECT eşiği, duvar ipucu, güç dolma süresi, taş sütunlar, gökyüzü/sis rengi, 2 ve 3 yıldız süreleri.
- Yıldızlar: bitirmek 1 yıldız; 2 ve 3 yıldız süreye göre. Bir level bitince sonraki açılır. Kayıt PlayerPrefs: `HP_L{n}_Stars`, `HP_L{n}_Best` (n 0'dan başlar).
- Arayüz: ana menüde LEVELLER → level seçim ekranı (3 sütunlu ızgara, kilitli leveller "?", toplam yıldız). Oyunda sol üstte level numarası, ilerleme çubuğunun altında 3 yıldız ve sıradaki süre hedefi; süre geçtikçe yıldız söner (küçük zıplama + tık sesi). Sonuç ekranında yıldızlar tek tek "ding" ile gelir; SONRAKİ LEVEL / TEKRAR OYNA / LEVELLER. Duraklatmaya YENİDEN BAŞLA eklendi.
- Blender: yeni `Pillar.fbx` (üç kat yosunlu taş + tepede kristal). `ArenaObstacles` (sahnede `Engeller` objesi) sütunları levele göre dizer, yerden yükseltir, topu sütunların dışına iter. Sütunların altı boyanmaz ve yüzdeye sayılmaz (`PaintableArena.SetBlockers`).
- Duvar ipucu (Level 1–2): nişan alırken duvar soluk görünür (`InvisibleWall.SetHint`).
- Yıldız simgesi yazı tipine güvenmeden kodla çiziliyor (`GameUI.StarAlpha`).

**Sorunlar ve çözümleri**
- Nişan ipucu yazısı ve toplam yıldız simgesi yıldız satırıyla çakışıyordu → konumlar kaydırıldı.
- Bitişte yerleştirme ipucu sonuç ekranının altında kalıyordu → `Finish` ipucunu temizliyor.
- Eski tek rekor (`HP_BestTime`, Naz'ın 293.02 sn'si) silinmedi ama artık kullanılmıyor; her levelin kendi rekoru var.

**Test (editör, 1080×1920)**
- Level seçim ekranı, kilitler, yıldızlar ✅ · Level 7 sütunları, mavi-yeşil gökyüzü ✅ · Topu sütunun içine sürükleme → kenara itildi (0.9 m) ✅ · Atış sonrası sütun altında 0 boyalı piksel, etrafında boya var ✅ · Bitiş: 2 yıldız, YENİ REKOR, LEVEL 8 AÇILDI ✅ · SONRAKİ LEVEL → Level 8 ✅ · Level 1: sütunlar kalktı, mor gökyüzü, duvar ipucu görünüyor ✅. Test kayıtları silindi.
- Yıldız süreleri tahmini; gerçek oynanışla ayarlanmalı.

**Ayar yerleri**
- Level ayarları: Project → `Assets/HiddenPeak/Data/Levels.asset` → *Levels* listesi (her eleman bir level: Ad, En Alçak/Yüksek Duvar, PERFECT Eşiği, Duvar İpucu, Güç Dolma Süresi, Taş Sütunlar (x, z, yarıçap), Gökyüzü / Sis Rengi, 3/2 Yıldız Süresi). Sıfırlamak için menü **Hidden Peak → Levelleri Varsayılana Sıfırla**. "Sahneyi Kur" bu dosyanın üstüne yazmaz.
- Duvar ipucunun soluklugu: `Game` → `HiddenPeakGame` → *Wall Hint Alpha* (0.22).
- Sütunların yükselme süresi: `Engeller` → `ArenaObstacles` → *Rise Time* (0.45 sn).
- Yıldız renkleri: `Game` → `GameUI` → *Star On / Star Off*.

**Sıradaki:** Bonus hedefler.

## 17 Aralık 2026 — Karışık leke boyama, %97 otomatik tamamlama, PERFECT geri bildirimi

**Naz'ın geri bildirimi:** Boya daire dilimi gibi değil, sıçrama efektinin bıraktığı gibi karışık dağılsın; PERFECT hiç olmuyor; oyuna heyecan katacak bir şey (level, bonus) lazım.

**Yapılanlar**
- Dilim boyama kaldırıldı. Artık her atışta Blender'daki `PaintSplat` lekesinin açılmış (`Spread`) şekli, kolları ve damlalarıyla birlikte, topun düştüğü yere aynen basılıyor. Her atışta rastgele açı ve ayna (sağ/sol), boyut topun çıktığı yüksekliğe göre (`PaintableArena.RasterizeStamp`, `PaintSplash.GetStampTriangles`).
- %97 kurala geldi: zemin %97'yi geçince kalan küçük boşluklar ortadan dışa doğru tek seferde dolar ve oyun biter (son pikselleri avlamak sıkıcı olmasın diye).
- PERFECT eşiği 0.6 m → 1.2 m. Her başarılı atışta duvar kısa süre görünür ve "Duvara X m kaldı" yazar, böylece oyuncu ne kadar yaklaştığını görür.

**Sorunlar ve çözümleri**
- Leke şekli editörde okunuyor ama Play'de okunamıyordu ("isReadable is false") → zemin hiç boyanmıyordu. Kurulum aracı artık `PaintSplat.fbx` için **Read/Write**'ı açıyor. Ayrıca şekil okunamazsa oyun yuvarlak leke basıyor (yedek).
- MCP testi sırasında model yeniden içe aktarılınca Play modu kapandı; yeniden başlatıldı.

**Test (editör, 1080×1920)**
- Tek atış (duvar 13.5 m, tepe 7.9 m): leke kollar ve damlalarla birlikte boyandı, %9.1. ✅
- Otomatik tamamlama (eşik geçici olarak %10): kalan alan doldu, %100, süre durdu, sonuç ekranı açıldı. ✅ Test rekoru silindi, Naz'ın 293.02 sn rekoru geri yazıldı.
- PERFECT ve "Duvara X m kaldı" yazısı ekranda gözle henüz doğrulanmadı.

**Ayar yerleri**
- `Game` → `HiddenPeakGame`: *Splat Base Scale* (0.6), *Splat Scale Per Meter* (0.1), *Max Splat Scale* (2.2), *Perfect Area Multiplier* (2), *Auto Complete Percent* (97), *Perfect Distance* (1.2), *Show Wall Distance* (açık), *Paint Spread Duration* (0.7).
- `Arena/ArenaTop` → `PaintableArena`: *Texture Size* (384), *Spread Softness* (0.4).

**Sıradaki:** Level sistemi, sonra bonus hedefler.

## 16 Aralık 2026 — Proje kuruldu, ilk oynanabilir sürüm

**Yapılanlar**
- Yeni Unity projesi: `C:\Projects\HiddenPeak` (Unity 6000.3.25f1, URP mobil şablonu, yeni Input System, MCP for Unity paketi). Örnek şablon içeriği silindi.
- Blender modelleri kodla üretildi (`Tools/Blender/make_assets.py`, Blender 5.3.1):
  - `Arena.fbx`: boyanan disk (r=5 m), taş bloklu kenar, 8 parlayan kristal, altta asılı ters dağ zirvesi (kaide).
  - `StoneWall.fbx`: yatay, iki kat taş bloktan, yosunlu "görünmeyen duvar" (alt yüzü y=0).
  - `PaintSplat.fbx`: boya lekesi; `Spread` shape key'i küçük damladan dallı sıçramaya açılıyor.
  - `Ball.fbx`, `Peaks.fbx` (arka plan zirveleri + süzülen kayalar).
- Shader'lar: `HiddenPeak/Stylized` (vertex color, yarı-lambert, kenar parıltısı, saydamlık), `HiddenPeak/ArenaPaint` (boya dokusu, dalgalı ıslak kenar, erişilebilirlik için çizgili desen), `HiddenPeak/SoftParticle`.
- Oyun kodu (`Assets/HiddenPeak/Scripts/Runtime`): yerleştirme, kamera geçişi, güç toplama, görünmeyen duvar, PERFECT, çarpma, dilim boyama, %100 → sonuç ekranı, yerel rekor, ayarlar (ses/titreşim/ekran sarsıntısı), öğretici, duraklatma, safe area.
- Boya sıçrama hissi: top düşünce leke modeli 0.28 sn'de açılır (hafif taşmalı), renkli damlacıklar saçılır, splash sesi çalar; ardından zemin boyası düştüğü noktadan "parmaklar" çıkararak dilim boyunca akar.
- Sahne kurulum aracı: **Hidden Peak → Sahneyi Kur**.

**Sorunlar ve çözümleri**
- Unity blendshape'li FBX'i `MeshRenderer` ile getirdi (shape key oynatılamıyor) → kurulum aracı `SkinnedMeshRenderer`'a çeviriyor.
- MCP Play modunda zaman aşımına düştü: mobil için `runInBackground` kapalı, editör odakta değilken Play donuyordu → editörde `Application.runInBackground = true`.

**Ayar yerleri** (Hierarchy → `Game` → `HiddenPeakGame`)
- Duvar aralığı: *Min/Max Wall Height* (4–12 m). PERFECT eşiği: *Perfect Distance* (0.6 m).
- Güç: *Charge Time* (1.3 sn), *Min/Max Shot Height* (1–14 m).
- Boyama: *Degrees Per Meter* (5), *Min/Max Slice Degrees* (12–70), *Perfect Multiplier* (2), *Paint Spread Duration* (0.8 sn), *Paint Palette*.
- Çarpma sonrası bekleme: *Fail Retry Delay* (0.5 sn).
- Kamera: `Main Camera` → `CameraRig` (geçiş süresi 0.55 sn, PERFECT zoom, sarsıntı).
- Sıçrama: `Game` → `PaintSplash` (leke süreleri, damlacık sayısı/hızı).
- Boya kenarı: `Arena/ArenaTop` → `PaintableArena` (dalga, yumuşaklık, parmak gücü).
- Duvarın belirme mesafesi: `GorunmeyenDuvar` → `InvisibleWall`.

**Editör testi (MCP, Game penceresi 1080x1920 "Telefon Dikey")**
- Test edildi ve çalışıyor: menü, topu sürükleme (süre ilk dokunuşta başlıyor), yan kameraya geçiş, güç toplama, fırlatma + iz, duvara çarpma (boya yok, yerleştirmeye dönüş), başarılı atışta dilim boyama (%10), sıçrama efekti, duvarın belirip sönmesi. Console'da oyun hatası yok.
- Test sırasında düzeltilenler: `SoftParticle` shader'ında `SRGBToLinear` tanımsızdı (Color.hlsl eklendi); ekran en-boy oranı değişince üstten kamera yeniden sığmıyordu; yan görünümde top, güç halkası ve ipucunun arkasında kalıyordu (zemin ekranın alt %22'sine alındı, halka küçüldü, ipucu üste çıktı); bir süzülen kaya üstten kameranın önüne giriyordu.
- MCP ile test notu: editör odakta değilken Input System fareyi kapatıyor. Testte `InputSystem.EnableDevice(Mouse.current)` ve `editorInputBehaviorInPlayMode = AllDeviceInputAlwaysGoesToGameView` geçici olarak verildi (dosyaya yazılmaz).
- İkinci tur (Play modunda geçici değerlerle: duvar 12 m, PERFECT eşiği 20 m, dilim 100–200°):
  - PERFECT: dilim x2 oldu (100° → 200°, %55).
  - Tam oyun: iki atışta %100, süre durdu, sonuç ekranı "SÜREN: 52.92 sn" + "YENİ REKOR!", rekor PlayerPrefs'e yazıldı.
  - Düğmeler dokunmayla çalışıyor: ANA MENÜ, OYNA, duraklat (II), DEVAM. Düğmeye basmak topu oynatmıyor, süreyi başlatmıyor.
  - Güç toplarken uygulama arka plana alınırsa güç sıfırlanıyor, dönünce atış tetiklenmiyor. (Topun ezik kalması düzeltildi.)
  - Test rekoru ve "öğretici görüldü" kaydı silindi.
- Henüz test edilmedi: telefonda gerçek dokunma, titreşim, safe area (çentik), performans; PERFECT yazısı/zoom anının görüntüsü (kod yolu doğrulandı, ekran görüntüsü alınamadı).

**Sıradaki iş**
- Android build alıp telefonda denemek.
- Android build ve telefonda deneme; titreşim, safe area, performans.
- Denge: kaç atışta bitiyor, ortalama süre.
