# Claude Development Guidelines — Padel (çalışma adı padel-smash)

Bağımsız padel mobil oyunu (yasin 2026-12-08: "her spor ayrı uygulama; güçlü yanımız oynanış; animasyonlar
sporun doğasına uygun; HTML değil, Birdie gibi Unity; mekanikler zevk açısından Birdie'ye benzesin, tasarım dili
farklı olabilir"). Ad, bundle id ve mağaza hattı yasin'in kararını bekliyor; `padel-smash` geçicidir.
Çalışma biçimi, push saatleri (hafta içi 08:00–18:00 TR push/PR/merge yok) ve HIG kontrolü Birdie ile aynı.
Birdie'nin skill, MCP ve stüdyo ajanı seti burada da kullanılır (`birdie-unity`, `3d-animator`, `birdie-karakter`,
`ui-ux-pro-max`, `unslop`, animasyon skill'leri); kurallar birdie-smash `CLAUDE.md` yönlendirme tablosundaki gibi.

- **Core saf C#** (`unity/PadelSmash/Assets/PadelSmash/Core`, namespace `PadelSmash.Core`): UnityEngine yok,
  240 Hz sabit adım, karede tahsisat yok. Yeni kural/denge = Core değişikliği + `tool/core_test` ölçüm satırı.
  `Game/` yalnız görünüm ve girdi (`GameRoot`, `KortView`, `TopView`, `SporcuView`, `Sfx`, `Kit`); sahne Birdie gibi
  koddan kurulur, built-in render hattı, eski Input. Skor şeridi (üstte ortada, yasin 2026-12-09 seçti; `GameRoot.OnGUI`) hâlâ IMGUI; menülerle UI Toolkit'e taşınacak. `SporcuView` gerçek karakteri çizer (Birdie'nin `oyuncak` FBX'i + klipleri, `Resources/karakter`, içe aktarma `Editor/KarakterImport.cs`; 37 badminton klibi + 13 padel klibi `p_*`; döngü klibi `unity_fbx.py` LOOP/ADIM_KLIP listelerine de yazılır). Yeni klip: `tool/karakter/karakter.py` "PADEL KLİPLERİ" bloğuna poz yaz, önizle (`BS_PADEL=1 BS_KEYBAKIS=yan,on BS_MODEL=oyuncak BS_OLCEK=2 BS_KEYS=<grup> python3 -I karakter.py -- /tmp/pk keys`), `BS_MODEL=oyuncak BS_KLIPLER=idle,<yeni> python3 -I unity_fbx.py -- /tmp/ara oyuncak`, sonra `python3 -I klip_ekle.py -- <Resources/karakter> /tmp/ara /tmp/cikti oyuncak` (sona ekler, eski kareler değişmez). Gerekenler: `pip install bpy==5.2.2` + MakeHuman verisi (birdie `tool/bulut_kurulum.sh`)). Görünüm (yasin 2026-12-11 konsept görseli `/mnt/project-files/padel/marka/karakter_konsept_gpt.png`): tombul oyuncak baş/yüz/uzuv `tool/karakter/oyuncak_toy.py` (mesh; oranlar `oyuncak.py` TIPLER['atlet'], 3. geçişte iskelet dinlenme konumları konsepte göre değişti, kemik adı/sayısı sabit), parça ve skin sözleşmesi `docs/karakter_skin_yapisi.md`, karşılaştırma karesi `karakter.py -- <çıktı> konsept`; tam FBX dışa aktarma ~70 dk, önce önizlemeyle yinele. `CevreView` kort çevresinin gece atmosferi, `Acilis` açılış ekranı.
- **Doğrulama:** `dotnet run --project tool/core_test` (skor, fizik, kural, botmac; ~1,5 dk).
  Tek test: `-- botmac`. Ayrıntılı döküm: `BOTMAC_AYRINTI=1`. Hızlı deneme: `BOTMAC_HIZLI=1`.
  Game derlemesi: `bash tool/unity_derleme/derle.sh` (Unity 2021.3 modül DLL'leriyle Roslyn; Editor klasörü derlenmez).
  Bulutta Unity yok: Game ve Editor kodu gerçek Unity'de henüz HİÇ derlenmedi/çalışmadı (ilk CI derlemesinde bakılır).
- **Mağaza kimliği tek dosyada:** `ios/kimlik.env` (bundle id, ad, sürüm; yasin'in kararı, bundle id ASC kaydından sonra
  değişmez). TestFlight hattı `ios-testflight.yml` (GameCI Xcode projesi → macOS fastlane `beta_unity`), tek seferlik
  profil `setup-match.yml`. Match dalı Birdie/Harçlıklarım ile ORTAK (`harcliklarim`, aynı `MATCH_PASSWORD`): Apple'ın 3
  dağıtım sertifikası sınırı dolu, ayrı dal kırılır. Test notu `store_listing/whats_new.txt` (sade testçi dili, simge yok).
  `ios/ikon/ikon_1024.png` GEÇİCİ ikon (logo seçimi bekliyor).
- **Eksenler Birdie ile aynı:** x enine, y boyuna (file y = 0), z yukarı. Taraf 0 (oyuncu + ortak) y < 0.
- **Dosyalar:** `Kort` (ölçü, duvar düzeni, servis kutusu), `Top` (uçuş + cam/tel/file), `Kural` (ralli hakemi),
  `Skor` (tenisle ortak; kopyası `/mnt/project-files/raket-ortak/`), `Atis` (vuruş sözlüğü + çözücü),
  `Mac` (dört sporcu, otomatik ortak, vuruş penceresi, YZ, kaydırma).
- **Tenis thread'iyle ortaklık:** şimdilik her spor kendi Core'u; paylaşılan dosyalar `/mnt/project-files/raket-ortak/`
  (Skor.cs bizden, Ball.cs tenisten). Ortak paket iki oyun oturunca çıkarılır (yasin kararı bekliyor).
- **Birdie'ye dokunulmaz** (1.0 incelemede); oradan yalnız okunarak kopyalanır. Taşınacak katmanlar ve tuzaklar:
  `docs/birdie-envanter.md`.
- Vuruş, animasyon ve kural araştırması: `docs/vurus-ve-animasyon.md` (kaynaksız sayılar "tahmin" işaretli).
- Hareket ölçüsü (yasin, Birdie'den): anatomik olarak akıcı, tüm gövde; "kalas gibi" tek uzuv pozu olmaz.
  Performans ve takılma sorunu olmamalı.
