# Birdie Smash'ten taşınacak katmanlar (8 Ara 2026 envanteri, birdie-smash main 411a7f5)

Yalnız okunarak kopyalanır; Birdie reposu değişmez. Sınıflar: AYNEN / AD DEĞİŞİR / SPORA ÖZEL (yeniden yazılır).

## Core
- AYNEN: `Lig` (Glicko-2, kupa), `Json`, `Gezinti` (menü sekme/geri), `BulutKayit`, `Gelisim` (5 dal puanı).
- AYNEN (para birimi adı değişir): `Hedef`, `TuyDukkan`, `OdulluReklam`.
- AD DEĞİŞİR: `Ilerleme`, `KariyerVeri`, `Rakipler`, `Hikaye`, `Kozmetik`, `OyuncuKarti`, `Oturum`, `Ozet`, `Career`,
  `UstaYolu`, `Gunluk`, `Gorev`, `Kadraj` (top ve kort değişince genel), `Uzak` (eşleme iskeleti).
- SPORA ÖZEL: `Match`, `Court`, `Dril`, `Aldatma`, `Imza`, `Ogr`, `Tarz`, `NetWave`, `Gear` (ekonomi/XP kalıbı alınır,
  raket/tel/grip içeriği padel raketine göre yazılır). Padel karşılıkları: `Mac`, `Kort`, `Top`, `Kural`, `Atis`.

## Game
- AYNEN: `Yerel` + `Desen` (haptic), `Bulut`, `ReklamSdk`, `Online` + `Ugs*` (taşıma), `Kalite`, `KareOlcum`, `Cokme`,
  `UiOge`, `Duyarli`, `Erisilebilirlik`, `AyarlarEkran`, `PelerinSalinim`.
- AD DEĞİŞİR: `Ayar` (PlayerPrefs anahtarları), `Basarim`, `Magaza` (ürün kimlikleri), `Sfx` (sentez motoru kalır,
  sesler padel: raket "pop", cam, tel), `Lang`, `UiKok` ve `Game/UI` ekranları, `Vitrin`, `Portre`, `Afis`, `Fx`, `Kit`.
- SPORA ÖZEL: `GameRoot` (maç döngüsü, girdi), `PlayerView`, `ShuttleView`, `CourtView`, `NetView`, `Hud`,
  `EkranTuru` (`-bsekran` düzeneği taşınır, sahneler yeniden yazılır).
- Kaydırma okuma: `GameRoot.ReadInput` (parmağı fingerId ile izler), `SwipeVec` (son 90 ms: dx, dy, hız). Padelde
  karşılığı Core `Kaydirma` yapısı.

## Hat
- Sahne ve prefab yok: her şey `GameRoot` içinde koddan kurulur. `ProjectSettings.asset` commit edilmez; ayarlar
  `Editor/CiBuild.cs` `Ayarla`'dan. Unity 6000.0.58f2.
- CI: `ci.yml` (Unity'siz C# derleme kapısı: `tool/unity_test/derleme`), `ios-testflight.yml` (kapı → GameCI → fastlane
  `beta_unity`), `unity-ekran.yml` (Linux oyuncu + ekran turu).
- Gerekli secret adları: UNITY_LICENSE/EMAIL/PASSWORD, ASC_KEY_ID/ISSUER_ID/KEY_CONTENT, APPLE_ID, APPLE_TEAM_ID,
  ITC_TEAM_ID, MATCH_PASSWORD, MATCH_GIT_URL, MATCH_GIT_BASIC_AUTH.
- Paketler: purchasing 4.12.2, google ads mobile 11.6.0, UGS authentication/relay/lobby/leaderboards, transport 2.4.0.

## Devralınacak tuzaklar
1. Core'da UnityEngine yok (Unity'siz test buna dayanır).
2. Bundle id üç yerde sabit: CiBuild, Fastfile, Matchfile/Appfile. Yeni uygulama için match dalı ayrı olmalı.
3. Game Center ve iCloud yetkileri derlemeden önce profilde olmalı.
4. IL2CPP dönüştürme ara sıra çöker: yeniden deneme adımı kalsın. macOS dakikası pahalı: ubuntu kapısı önce.
5. Dokunuş fingerId ile okunur (`GetTouch(0)` değil).
6. Unity 6000.0.x CAMetalDisplayLink donması: `Editor/MetalEkranBagi.cs` yaması bu oyuna da gerekir.
7. Görsel ekleme ana iş parçacığında yeniden kurulum tetiklememeli (portre önbelleği, FBX figür, senkron PlayerPrefs.Save).
8. IMGUI HUD'da VoiceOver etiketi yok: yeni oyunda HUD UI Toolkit ile yazılır.
