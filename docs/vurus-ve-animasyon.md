# Padel: kural, vuruş ve animasyon şartnamesi

Tarih: 2026-12-08 · Dil: Türkçe · Kapsam: kural motoru, vuruş sözlüğü, animasyon, kaydırma eşlemesi, YZ çift taktiği.

## Okuma notu

- **[K]** kaynaklı (URL, Kaynaklar bölümünde numaralı).
- **[T]** tahmin: kaynak yok; oyun tasarımı başlangıcı, playtest ve referans videoyla ayarlanır.
- **[?]** çelişkili veya doğrulanamadı: kaynak var ama metin resmi PDF'ten okunmadı ya da kaynaklar ayrışıyor.
- FIP PDF'leri doğrudan açılamadı; yalnız arama özetleri okundu. Kural maddeleri
  "FIP metni doğrulanacak" diye işaretli. Kural motoru yazılmadan önce FIP Rules PDF'inin
  güncel (01.01.2026) sürümü insan tarafından okunmalı [K 1].
- Animasyon süreleri (ms) ve tutuş/kol detayları kaynak değildir; hepsi **[T]**.

---

> **Çekirdekte uygulanan kural yorumu (8 Ara 2026, `Core/Kural.cs`, `Core/Kort.cs`):** top önce rakip zemine sekmeli;
> sekmeden cama ya da tele değen top aut. Sektikten sonra cam ve tel oyunda. Kendi camından karşıya geçirmek serbest,
> kendi teline değdirmek kayıp. Servis: çapraz kutuya sekmeli, sekip cama değebilir, tele değerse hata; fileye değip
> kutuya düşerse tekrar; servis volesi yok; iki hak. Sekip duvarların üstünden çıkan top vuranın sayısı (kort dışı oyun
> yok). Duvar: arka 3 m cam + 1 m tel; yan duvar köşeden 2 m boyunca 3 m cam + 1 m tel, sonraki 2 m'de 2 m cam + 1 m
> tel, fileye kadar 3 m tel. Altın puan varsayılan açık (ayar). Aşağıda "doğrulanmadı" işaretli maddeler resmi FIP
> metniyle karşılaştırılana kadar bu yorum geçerlidir.

## 1. Kural özeti (FIP)

### 1.1 Saha ve file

| Konu | Kural | Durum |
|---|---|---|
| Saha iç ölçüsü | Uzunluk 20 m, genişlik 10 m (iç ölçü) [K 1, K 6] | Kesin |
| File uzunluğu | 10 m; merkez yüksekliği 0,88 m, uçlarda 0,92 m; tolerans 0,005 m; direk üstü en çok 1,05 m [K 1 arama özeti] | Kesin (arama özeti) |
| File üst bandı | Beyaz şerit; genişlik 5,0–6,3 cm [K 2] | Kesin |
| Arka ve yan duvar | FIP özeti: ilk 3 m şeffaf/opak herhangi malzeme (cam, tuğla vb.), üst kısım metal file, toplam 4 m [K 3] | [?] başka bir kaynak arka cam 4 m, yan 3 m cam + 2 m file diyor [K 7] |
| Tavan | Yeni tesisler için en az 8 m önerilir (FIP metni, "öneri") [K 1] | Öneri |

Motor için: duvar tipi bir bölge haritası olarak tanımlanmalı (cam / file / boş). Oyunda
"cam" ile "file" ayrımı kural sonucunu değiştirir (bkz. 1.3).

### 1.2 Servis

| Kural | Ne demek | Kaynak |
|---|---|---|
| Alttan vuruş | Raket topa alttan temas eder | [K 8, K 9] |
| Temas yüksekliği | Bel hizasının altında (LTA: "at or below waist"); bir kaynak "kalça altı" diyor | [K 9] [?] |
| Sekme | Top, raket dokunmadan önce zemine bir kez sekmeli. Sekme yeri kaynaklarda çelişiyor: servis kutusu içinde mi, rakip kutusunda mı | [K 8, K 9] [?] |
| Diagonal | Sağ kutudan rakibin sol kutusuna, sol kutudan sağ kutuya | [K 8, K 10] |
| Yan cam | Servis sekmeden sonra yan veya arka CAM'a çarparsa servis geçerli, oyun sürer | [K 9] |
| Yan file (tel) | Sekmeden sonra tele çarpan servis hata sayılır | [K 11] [?] (LTA kulüp sayfası, Pelotista; resmi FIP değil) |
| Net | File'ye değip doğru düşen servis "let" (tekrar); tekrar kuralının resmi metni doğrulanmadı | [K 8] [?] |
| Deneme | İki servis hakkı | [K 8, K 10] |

Motor kararı: servis sekmesi "kutu içi" varsayılmalı; kaynak uyumsuzluğu çözülene kadar
rakip kutusu seçeneği bayrakla ayrı tutulur [T].

### 1.3 Top oyunda (sekme, duvar, dışarı)

| Konu | Kural | Kaynak |
|---|---|---|
| İade (servis cevabı) | İkinci sekmeden önce vurulur; servis iadesi VOLEYLE yapılamaz | [K 9] |
| İlk sekme | Rakip tarafında, top rakibin zemininde önce bir kez sekmeli | [K 9, K 12] |
| Rakip duvarı | Rakip tarafında duvara, topun önce zeminde sekmesinden sonra çarpması gerekir; sekmeden önce duvara çarpan top hata (rakip puanı) | [K 9, K 12] |
| Kendi camı | Rakip sekmesinden sonra kendi tarafındaki cam kullanılabilir; file geçmeden önce | [K 12] |
| Kendi file'ı | Kendi tarafında file (tel) ile vuruş: Wilson "cam dönebilir, file dönemez" diyor; LTA kafesten sekmeyi oyunda kabul ediyor | [K 13, K 9] [?] |
| İki sekme | Kendi tarafında top iki kez sekerse rakip puan alır | [K 9, K 13] |
| Dışarı | Top sekmeden önce çit veya zemine giderse out; sekmeden sonra dışarı çıkarsa out | [K 9, K 12] |
| "Por tres / por cuatro" | Bu terim kaynaklarda bulunamadı. FIP Regla 16 "Juego autorizado fuera de la pista" (01.01.2026 sürümü, sayfa 22) başlığı doğrulandı, metni doğrulanmadı [K 14] | [?] yasin'e sorulmalı: terimin tanımı ne |
| Dışarıdan oynama | Bir kaynak, rakip tarafta sekip çıkan topa çıkışla geri vurmanın izinli olduğunu söylüyor; FIP metni doğrulanmadı | [?] |

### 1.4 Puan ve tur

| Konu | Kural | Kaynak |
|---|---|---|
| Puan dizisi | 0, 15, 30, 40, avantaj, oyun; set; maç | [K 9] |
| Altın puan (golden point) | 40-40'ta tek sayı oyunu belirler; FIP tarafından bir seçenek olarak tanınır; hangi kategoride zorunlu olduğu doğrulanmadı | [K 15] [?] |
| Yıldız puan | Premier Padel 2026'da hibrit "Star Point" kullandığı belirtiliyor (ikincil kaynak) | [K 15] [?] |

Motor kararı: puan sistemi ayar seçeneği olarak yazılır (avantaj / altın puan). Varsayılan
altın puan [T]: kısa maçlar ve tek sayı kararı arcade akıcılığına uygun.

### 1.5 Top

| Özellik | Değer | Kaynak |
|---|---|---|
| Kütle | 56,0–59,4 g | [K 16] |
| Çap | 6,35–6,77 cm | [K 16] |
| Sekme (2,54 m, sert zemin) | 135–145 cm (standart) | [K 16] |
| Sekme (yüksek irtifa) | 121,92–135 cm | [K 16] [?] (özet çelişkili) |
| İleri deformasyon | 0,56–0,74 cm | [K 16] |
| Geri deformasyon | 0,80–1,08 cm | [K 16] |
| Renk | 2025 tablosu: beyaz veya sarı; 2026 belgesi: "any" | [K 16, K 17] [?] |
| Maç başına top | 2 veya 3 (turnuvaya göre) | [K 18] [?] (ikincil) |

Motor: top fiziği bu aralıklarla başlar [T]; ses ve görsel top rengi oyunun kararı.

---

## 2. Top ve hız verileri

### 2.1 Ölçülmüş değerler

| Ölçü | Değer | Kaynak |
|---|---|---|
| Overhead smash hızı, yarı profesyonel (14 kişi), tek başına | 133,1 km/h | [K 19] |
| Aynı, rakip varken | 120,7 km/h | [K 19] |
| Amatör (30 kişi), tek başına | 124,6 km/h | [K 19] |
| Amatör, rakip varken | 104,5 km/h | [K 19] |
| Bandeja, víbora, volley, lob, servis hızı | Ölçüm bulunamadı | [T] (aşağıda) |

Smash verisi radar ile ölçüldü ve baskı etkisini gösterir: rakip varken hız düşer (amatörde
yaklaşık %16 [K 19, hesap]). Bu, oyunda "baskı" hissi için bir referans: topun hızı rakibin
konumuna bağlı olmalı.

### 2.2 Maç ritmi (WPT 2020 çeyrek–final, 20 maç)

| Ölçü | Değer | Kaynak |
|---|---|---|
| Analiz edilen vuruş / sayı | 35.145 vuruş / 3.239 sayı | [K 20] |
| Erkek sayı süresi | 13,5–14,8 s | [K 20] |
| Erkek sayı başına vuruş | 10–11 | [K 20] |
| Erkek tempo | 0,80 vuruş/s | [K 20] |
| Kadın tempo | 0,73–0,75 vuruş/s | [K 20] |
| Voleler, lob ve direkler | Sayıların >%60'ında, sayı başına 1–3 kez | [K 20] |
| Bandeja | Sayıların %50–60'ında, sayı başına 1–2 kez | [K 20] |
| Duvar vuruşu ve düz smash | Sayıların %30–48'inde en az bir kez | [K 20] |

Oyun tasarımı için çıkarım: ortalama sayı 10–11 vuruş ve 14 saniye civarı. Arcade hedefi
[T]: 8–14 vuruşluk sayılar, 20–30 sn'ye kadar uzayan istisnai sayılar.

### 2.3 Konum ve oran

| Ölçü | Değer | Kaynak |
|---|---|---|
| Vuruşların saha bölgesi dağılımı (net / duvar / arka) | %42,9 / %24,5 / %25,4 (eski, 2011 derleme) | [?] kaynak URL'si doğrulanmadı; bir eski derleme |
| Lob oranı, tüm vuruşlar | %16 (1.963 vuruş, 4 WPT oyuncusu) | [?] kaynak URL'si doğrulanmadı |
| Filede kazanılan eylemlerde lob | %60 (416 file yaklaşımı, 2015) | [?] kaynak URL'si doğrulanmadı |
| Final sayılarında kullanım sırası | Volley en çok, sonra bandeja, sonra smash | [?] (2017 WPT finali) |
| Duvar vuruşu dağılımı | Ana duvar vuruşu: dönüşsüz, forehand tarafından (4.665 vuruş, 12 WPT maçı, 2020) | [?] kaynak URL'si doğrulanmadı |
| Arka camla oynanan vuruşlar | Groundstroke en çok hem kazanç (%25,2) hem hata (%31,1); uzaklık arttıkça etkinlik düşer (8 çift) | [?] kaynak URL'si doğrulanmadı |
| Net bölgesinde kazanan çiftlerin kazanç/hata oranı | Kazanan çiftte kazanç, hatanın yaklaşık %20 üstü | [?] (Madrid 2021 finali) |

### 2.4 Biyomekanik

| Konu | Bulgu | Kaynak |
|---|---|---|
| Temas noktası | Eğitimli oyuncular servis ve üst vuruşlarda topu vücudun daha gerisinde vurur; defansif lobda daha öne | [K 21] (sayı yok) |
| Kinetik zincir | Enerji ayak ve diz → bacak → gövde → omuz → dirsek → bilek → raket sırasında akar | [K 22] (niceliksel katkı yok) |
| Omuz iç rotasyon hızı | Video geri bildirimiyle ~%19,7 artış (30 amatör, 2026) | [?] kaynak URL'si doğrulanmadı |
| Smash kinematiği | Düz smash'ta seviyeye göre varyasyon çalışması (tez) | [K 23] |
| Alt beden EMG katkısı | Padel'de ölçüm bulunamadı; tenis masası için yakın bir çalışma var | [T] (boşluk) |

Boşluk: bilek, dirsek ve gripin (continental) biyomekanik ölçümü bulunamadı. Bunlar
koçluk kaynaklarıyla sınırlı [K 24, K 25]; sayısal hedef yok, [T].

---

## 3. Vuruş sözlüğü

Hız sütunu: smash için ölçüm [K 19]; diğerleri [T]. "Temas" raketin topa göre konumu
(vücuda göre: ön, yan, üst). Spin: koç kaynakları ve [T].

| Vuruş | Ne zaman (topun yüksekliği / saha bölgesi / niyet) | Temas | Spin | Hız (km/h) | Hedef bölge |
|---|---|---|---|---|---|
| Derecha (forehand groundstroke) | Orta yükseklik, arka saha; oyunu kurma | Bel–diz arası, ön taraf | Hafif üst | [T] 35–60 | Rakibin arka köşesi veya cam |
| Revés (backhand groundstroke) | Aynı; kendi tarafının sol yarısı | Bel–diz, vücudun önü, sol yan | Hafif üst / kesme | [T] 35–60 | Aynı |
| Salida de pared, derecha / revés | Arka cam sekmesi, top sekip geri gelir | Sekme sonrası bel–omuz | Hafif üst | [T] 40–70 | Rakip arka alan |
| Doble pared (çift cam) | Top iki camdan dönerek gelir (kendi tarafı cam) | Bel–omuz | Değişken | [T] 30–60 | Rakip alan / köşe |
| Contrapared | Karşı camdan dönüş, rakibin arka camına karşı | Sekme sonrası | Değişken | [T] 30–55 | Rakip arka köşe |
| Bajada de pared | Top duvardan indikten sonra alçak (zemine yakın) temas | Diz–bel | Kesme | [T] 25–50 | Rakibin ayağına |
| Volea (derecha/revés, blok) | Top net üstünde, kısa, yumuşak | Omuz hizası, öne | Az | [T] 40–70 | Rakibin ayakları / boş köşe |
| Volea (punch) | Net üstü, hızlı, sert | Omuz hizası, öne | Az | [T] 60–90 | Köşe, ayaklar |
| Bandeja | Üstten, ağır, top göz hizasına yakın; net yakınında hızlı kapanış | Baş üstü, öne; topu vücudun önünde ve yanında | Gevşek bilekle kesme [K 26] | [T] 60–90 | Rakibin ayakları arası, köşe |
| Víbora | Üstten, dik kayış; bilekle hızlı pronasyon | Baş üstü, hafif yan | Yan üst (lateral topspin) [K 26] | [T] 70–100 | Rakibin ayakları / köşe |
| Remate plano (düz smash) | Üst, yüksek, net yakını; kapanış | Baş üstü, öne | Az | [K 19] 105–133 (tek başına), [K 19] 105–121 (baskı) | Rakibin ayakları / köşe |
| Smash x3 / x4 (kick smash) | Yüksek, arka saha, topu zeminde sıçratma | Baş üstü, geride | Üst (sıçrama) [T] | [T] 90–110 | Rakibin ayakları / boş alan |
| Rulo (roll) | Alçak, arka saha, zemine yakın kayma | Diz–zemin | Yan / alt [T] | [T] 30–50 | Köşe |
| Gancho | Yan spin ile yanlamasına yönlendirme | Bel, yan | Yan spin | [T] 40–65 | Yan köşe |
| Chiquita | Kısa, alçak, net yakını; topu yavaş dejada | Diz–bel | Kesme | [T] 20–40 | Rakibin ön alanı |
| Globo (lob) | Yukarı, net arkasına; savunma veya kurtarma | Bel–baş üstü | Hafif üst | [T] 35–60 | Rakibin arka alanı |
| Dejada (drop) | Kısa, net önüne, yumuşak | Bel, ön | Kesme | [T] 20–40 | Net yakını |
| Servis | Alttan, bel altı; sekme sonrası | Bel altı | Hafif üst / kesme | [T] 60–100 | Diagonal kutu |
| İade (servis cevabı) | İkinci sekmeden önce; voleyle yapılamaz [K 9] | Bel–diz | Değişken | [T] 50–90 | Rakibin ön veya arka alanı |

Terim notları:
- "Smash x3 / x4" terimi kaynaklarda bulunmadı. Bu tablo yalnız "kick smash" ile eşledi [T];
  yasin'e sorulmalı.
- "Rulo", "gancho", "chiquita", "bajada" tanımları kaynaksız, [T]; Türkçe karşılıkları ve
  oyun içi adları yasin'in sözlüğüyle eşleşmeli.
- Yan vuruşlar (yan camdan dönüş) ayrı klip değil, derecha/revés varyantı olarak tutulur.

---

## 4. Animasyon şartnamesi

### 4.1 Genel kurallar (her vuruş için)

- Aşamalar: **hazırlık → üniter dönüş → adım/yükleme → temas → takip → toparlanma**.
- Süreler ms, 60 fps: **[T]**. Her klip için temas karesi (frame) belirtilir.
- Raket HER ZAMAN sağ elde (proje kuralı). Backhand ayrı klip, aynalama yok.
- Serbest kol (sol kol): denge ve hedef gösterme; üst vuruşta sol kol omuz hizasında
  yukarı kalkar ve raketle aynı anda açılır, ardından göğüse döner [T].
- Tutuş: continental (raket yüzü bakışı) [K 26 "wrist/relax" bağlamı]. Kaynak
  continental'i açıkça söylemiyor; **[T]**.
- "Tenis değil padel" ayırt edici detayı: **kısa geri çekilme, net yakınında
  ayakla yaklaşma, duvardan kayma**. Tenisteki büyük üst smash geri çekilip
  topu tam aşağıya indirir; padelde raket topu göğsün önünden çapraz bitirir [K 26].

### 4.2 Vuruşlar

Her satırda: adımlar · kalça/omuz · serbest kol · raket yolu · ayırt edici detay.

| Vuruş | Süre (ms, [T]) | Adımlar | Kalça/omuz | Serbest kol | Raket yolu | Padel detayı |
|---|---|---|---|---|---|---|
| Derecha | hazır 150 · dönüş 200 · temas 80 · takip 200 | Ön ayak yan, arka ayak diz bükülü | Kalça 45–60°, omuz kapanır | Dengede, öne | Arkadan öne, yatay | Kısa geri alış, vücut yan |
| Revés | hazır 150 · dönüş 180 · temas 80 · takip 180 | Vücut sol yan, ön ayak öne | Kalça döner, omuz açılır | Göğse, sonra aşağı | Göğüs hizası, yatay | Raketin kenarı gövdeye yakın, ön temas |
| Salida de pared | hazır 120 · dönüş 150 · temas 70 · takip 160 | Duvara doğru 1 adım, sonra vurma | Kalça kapalı, omuz açık | Duvara uzatılır | Hafif yukarı, kısa | Sekme zamanına uyum, kamera baktırma |
| Doble pared | hazır 120 · dönüş 160 · temas 70 · takip 150 | Dengeli, geri adım | Gövde döner | Dengede | Yatay | İki sekme okuma, kısa hazırlık |
| Contrapared | Benzer, 200 ms ek | Çapraz adım | Omuz açık | Dengede | Çapraz | Duvar dönüşü açısı |
| Bajada de pared | hazır 150 · temas 80 | Diz çök, alçak | Gövde öne | Yere yakın | Alt yay | Dizden başlayan düşük yükleme |
| Volea (blok) | hazır 100 · temas 60 · takip 120 | Net adımı, kısa | Gövde dik | Göğüs önünde | Kısa, durdurucu | Raket kapalı, geri alış yok |
| Volea (punch) | hazır 80 · temas 60 · takip 100 | Öne sıçrama, 1 adım | Gövde öne | Göğüs önünde | Kısa, sert | Dirsek sabit, bilek kapanış |
| Bandeja | hazır 250 · dönüş 150 · temas 90 · takip 200 | Geri adım, sonra yükleme; ön ayak öne | Omuz açık, gövde yan | Baş üstüne, sonra yan | Üstten çapraz, kısa | Kesme için gevşek bilek [K 26], topu göz hizasında yakala |
| Víbora | hazır 250 · temas 80 · takip 180 | Benzer bandeja, daha hızlı yük | Gövde yan | Baş üstüne | Üst, yan spin için pronasyon | Bilek ile pronasyon [K 26] |
| Remate plano | hazır 300 · yük 180 · temas 80 · takip 250 | Geri adım, zıplama, öne düşme | Kalça ve omuz hızlı döner | Baş üstü | Üst, kapanış | Kinetik zincir: ayak → gövde → kol [K 22] |
| Smash x3 / x4 | hazır 280 · temas 80 · takip 220 | Zıplama + iniş | Üst gövde dönüş | Baş üstü | Üst, öne | Zemine çarpma ile sıçratma [T] |
| Rulo | hazır 150 · temas 100 | Alçak çömelme | Gövde öne | Dengede | Alt yay | Zemine yakın yüksek kesme |
| Gancho | hazır 150 · temas 90 | Yan adım | Yan dönüş | Dengede | Yanlamasına | Yan spin çizgisi |
| Chiquita | hazır 120 · temas 80 | Kısa adım | Gövde öne | Dengede | Kısa, kesme | Yumuşak dokunuş |
| Globo (lob) | hazır 200 · temas 100 · takip 200 | Geri adım, arka çapraz | Gövde dik, yukarı | Yukarı uzanır | Alttan, yukarı | Top yükseklikte, kol yukarı |
| Dejada | hazır 150 · temas 80 | Kısa öne | Gövde öne | Dengede | Kısa, alttan | Yumuşak, kısa bitiş |
| Servis | hazır 300 · temas 120 · takip 180 | Sekme, ayak öne | Gövde öne | Topu bırakma | Alttan yukarı | Temas bel altı [K 9] |
| İade | hazır 200 · temas 100 · takip 150 | Kısa adım, yan | Gövde dönüş | Dengede | Vuruş | Sekme sonrası, voleye izin yok [K 9] |

Not: "Padel değil tenis" ayrımını yapan işaretler (tenis smash'ta raketin tam aşağı inmesi,
padelde yan ve çapraz bitiş) [K 26] kaynaklıdır; süre sayıları [T].

### 4.3 Ayak işi (kaynaklı ilkeler, süreler [T])

| Klip | İlke | Kaynak | Süre (ms, [T]) |
|---|---|---|---|
| Split step | Rakip vurduğu anda inmek; tenisteki alçak split'ten daha yüksek ve hafif [K 27] | K 27, K 28 | 250 |
| Küçük ayar adımları | Vuruş öncesi topu hizalamak; net'e yakın kısa adımlar | K 28 | 150 |
| Yan kaydırma (file boyunca) | Düşük ağırlık merkezi, yan adımlar, çapraz | K 28 | 300 |
| Çapraz geri (lob) | Yan adım + arka çapraz; savunma | [T] (kaynak sınırlı) | 500 |
| Arka cama geri sekme | Geri çekilme, cam yanında adım; en zor hareketlerden [K 29] | K 29 | 600 |
| Top yan camda dönerken döndürme | Yan camdan dönen topa pozisyon; kalça döner | [T] | 400 |
| Lunge volley | Net'te öne uzanma, tek adım, toparlanma | [T] | 350 |
| Net'e dönüş (toparlanma) | Merkeze dönüş; sayıdan sonra yönsüz kalma yanlış [K 28] | K 28 | 400 |

### 4.4 Klip listesi (öncelik ve ID)

Tek seferlik (one-shot) veya döngü (loop). Uzunluk ve temas karesi [T].

| Öncelik | ID | Tip | Uzunluk (ms) | Temas (ms) | Not |
|---|---|---|---|---|---|
| 1 (ilk oynanabilir) | `idle_ready_loop` | loop | 1000 | — | Hazır duruş, split step döngüsü |
| 1 | `split_step_oneshot` | one-shot | 250 | 200 | Rakip temasında başlat |
| 1 | `derecha_groundstroke` | one-shot | 500 | 240 | Ana vuruş |
| 1 | `reves_groundstroke` | one-shot | 500 | 240 | Ayna yok; ayrı klip |
| 1 | `volea_blok_oneshot` | one-shot | 300 | 150 | Net vuruşu |
| 1 | `bandeja_oneshot` | one-shot | 650 | 400 | Ayırt edici vuruş |
| 1 | `remate_oneshot` | one-shot | 700 | 420 | Yüksek top |
| 1 | `servis_oneshot` | one-shot | 800 | 500 | Alttan |
| 1 | `adim_ayar_loop` | loop | 400 | — | Küçük ayar |
| 1 | `toparlanma_net_oneshot` | one-shot | 400 | — | Sayı sonrası |
| 2 | `vibora_oneshot` | one-shot | 700 | 420 | Bandeja varyantı |
| 2 | `salida_pared_oneshot` | one-shot | 550 | 280 | Duvar çıkışı |
| 2 | `doble_pared_oneshot` | one-shot | 600 | 300 | |
| 2 | `bajada_pared_oneshot` | one-shot | 550 | 300 | |
| 2 | `volea_punch_oneshot` | one-shot | 350 | 180 | |
| 2 | `lob_oneshot` | one-shot | 650 | 380 | |
| 2 | `dejada_oneshot` | one-shot | 450 | 260 | |
| 2 | `yan_kaydirma_loop` | loop | 700 | — | File boyunca |
| 2 | `lob_geri_capraz_oneshot` | one-shot | 500 | — | Savunma |
| 2 | `cam_geri_sekme_oneshot` | one-shot | 600 | — | Arka cam hareketi |
| 3 (sonra) | `rulo_oneshot`, `gancho_oneshot`, `chiquita_oneshot` | one-shot | 500 | 280 | Tanımları onaylanınca |
| 3 | `smash_x4_oneshot` | one-shot | 800 | 450 | Kick smash |
| 3 | `lunge_volea_oneshot` | one-shot | 400 | 220 | |
| 3 | `kamera_yan_cam_donus_oneshot` | one-shot | 400 | — | Yan cam dönüşü |

---

## 5. Kaydırma eşlemesi (ÖNERİ)

Öneridir; playtest ile kesinleşir. Hız, eğri ve zamanlama ölçüleri [T].

### 5.1 Tek parmak hareket tanımı

- **Yön:** başlangıç noktasından son noktaya vektör; sekiz yön.
- **Hız:** px/s; "yavaş" 300 altı, "hızlı" 900 üstü [T].
- **Eğri:** yol sapması / uzunluk; düz (<%5), kavisli (>%15) [T].
- **Zamanlama:** topun sekme anına göre erken (önce) / tam / geç [T].
- **Dokunma:** kısa dokunma (<150 ms, hareket <10 px) = basit vuruş (derecha/revés hedef
  tabanlı). Dokunma seçimi hedef köşeyi değil, sekme noktasını belirler [T].

### 5.2 Eşleme tablosu (topun yüksekliği × saha bölgesi)

| Bağlam | Hareket | Vuruş |
|---|---|---|
| Alçak top, arka saha | Yukarı, yavaş, düz | Derecha / revés (yönü yön belirler) |
| Yüksek top, net yakını, yavaş | Yukarı, kısa | Bandeja |
| Yüksek top, net yakını, hızlı | Yukarı, çok hızlı, düz | Remate plano |
| Yüksek top, net yakını, kavisli | Yukarı + yan kavis | Víbora |
| Orta top, arka saha | Yukarı, uzun | Globo (lob) |
| Orta top, file yakını | Kısa, yavaş | Dejada |
| Alçak top, file yakını | Kısa, alt-yan | Volea blok |
| Net üstü, hızlı top | Hızlı, düz | Volea punch |
| Top cam yakını | Sekme sonrası, yukarı | Salida de pared |
| Top yan camdan geliyor | Yan kavis | Gancho / yan cam dönüş |
| Servis anı | Alttan çek-bırak | Servis (yön diagonal) |

### 5.3 Camdan geçmesine izin verme kararı

- **Kural:** Oyuncu topun camdan geçmesini "pas" (boş bırakma) ile seçer. Dokunma yoksa top
  sekmesini bekler ve yan camda sekme sonrası kendiliğinden dönebilir [T].
- **Pozisyon:** Top oyuncunun sağ/sol kenarına ve camın aynı tarafına gidiyorsa, cam yönü
  kaydırma ile seçilir (kaydırmanın son noktası cam tarafı) [T].
- **Geri bildirim:** Her seçim için görsel + ses + titreşim (proje kuralı: üç kanal) [T].
  Ayrıca "pas" sonucu HUD'da görünmeli (üç kanal kuralı).
- **Erişilebilirlik:** Hareketi azalt açıkken kaydırma hassasiyeti aynı kalır; hız
  eşikleri değişmez, sadece kamera sarsıntısı kapanır [T].

---

## 6. Çift taktiği (YZ için kurallar)

Kurallar koşul → eylem biçiminde; her biri YZ partner ve rakip için uygulanabilir [T].

1. **Birlikte konum:** İki oyuncu da ya öne ya geride olur (ya ikisi net'te, ya ikisi arka
   sırada). Biri öne, diğeri geride kalmaz; tek kişi file'da fazla durursa rakip lob ile
   kazanır [T] (kaynak yok; oyun tasarımı kararı).
2. **Birlikte hareket:** Topun sahadaki X konumu değişince iki oyuncu aynı yöne kayar; mesafe
   iki oyuncu arasında 4–6 m civarı tutulur [T].
3. **Orta top sahipliği:** Orta hatta gelen top, forehand tarafı olan oyuncuya ait; eşit
   ise dışta olan oyuncu oynar (koç kuralı, [T]).
4. **Lob sahipliği:** Lob topu geride olan oyuncuya gider; net'teki oyuncu yukarı ya da
   geriye koşmaz, yerinde bekler [T].
5. **File'a çıkış:** Rakip bandeja/lob hazırlığı yapmıyorsa (top düşük, rakip hazırlık
   sürüyorsa) ve iki oyuncu geri kalmışsa, net'e çıkış yapılır [T].
6. **Geri çekilme:** Rakip hızlı top gönderir ve topun geri dönüş zamanı < 0,6 s ise
   ikisi birden geri çekilir (arka cam tercih edilir) [T].
7. **Ayak adımı zamanlaması:** Rakip vuruş yaptığı anda split step; ikisi aynı anda değil,
   biri önce (bir gecikme ile) yapar [K 27, T].
8. **Sayı sonrası dönüş:** Sayı biter bitmez net'e veya merkeze dönüş; iki oyuncu sayıda
   yanıt verir [K 28, T].
9. **Duvar paylaşımı:** Topun duvara gittiği oyuncu duvar vuruşunu üstlenir; diğeri
   merkezde kalır ve sekme sonrası dönüş için hazırlanır [T].
10. **Dengesizlik kuralı:** İki oyuncu da aynı yere koşarsa YZ'den biri başka bir top bekler
    (yer çakışmasını önlemek için ikinci oyuncu bir adım geri alır) [T].

---

## 7. Kaynaklar

1. FIP Rules of Padel (PDF, 2025/12): https://www.padelfip.com/wp-content/uploads/2025/12/FIP_Rules-of-Padel.pdf
2. FIP Reglas del Padel (ES, 2025/12): https://www.padelfip.com/wp-content/uploads/2025/12/FIP_Reglas-del-Padel.pdf
3. FIP Reglas del Padel (ES, kanarya kopyası, 2026/01): https://canariaspadel.es/wp-content/uploads/2026/01/FIP_Reglas-del-Padel.pdf
4. Padel Court Dimensions (padelmarket): https://padelmarket.com/en-gb/blogs/blog/padel-court-dimensions
5. Padel Court Construction Guide (ccgrass): https://www.ccgrass.com/padel-court-construction-guide/
6. Padel Wikipedia: https://en.wikipedia.org/wiki/Padel
7. Padel court construction (ccgrass, aynı kaynak 5)
8. Padel how to serve (Red Bull): https://www.redbull.com/int-en/padel-how-to-serve-beginners-guide
9. LTA Padel Rules: https://www.ltapadel.org.uk/play/how-to-get-started-playing-padel/rules/
10. Padel Serve Rules (Bounce): https://www.bounce.game/blog/padel-serve-rules
11. LTA club padel rules (Barnton Park): https://clubspark.lta.org.uk/BarntonParkLTC/Coaching/Camps/TheRules
12. Decathlon, How to play padel: https://www.decathlon.co.uk/c/learn/how-to-play-padel-padel-rules-and-scoring_211821e9-3648-4384-a075-c592c259db3e
13. Wilson, How do you score a point in padel: https://www.wilson.com/en-gb/blog/padel/how-do-you-score-point-padel-and-other-common-rules
14. FIP Reglas del Padel, Regla 16 (kayıt: sayfa 22, metin doğrulanmadı): https://www.padelfip.com/wp-content/uploads/2025/12/FIP_Reglas-del-Padel.pdf (aynı kaynak 2)
15. Padel's golden point explained (Tennistonic): https://tennistonic.com/tennis-news/1064531/padels-golden-point-explained-how-strategy-shapes-the-sudden-death-rule/ ; FIP Technical Rules 2022: https://www.padelfip.com/wp-content/uploads/2023/02/6-TECHNICAL-RULES-BOOK-INTERNATIONAL-TOURNAMENTS-FIP-TOUR-2022.pdf
16. FIP Padel Balls Approval 2025: https://www.padelfip.com/wp-content/uploads/2023/09/PADEL-BALLS-APPROVAL-2025.pdf
17. FIP Game Ball Certification Process (2026/04): https://www.padelfip.com/wp-content/uploads/2026/04/FIP_Ball_Certification_Process_EN_GB.pdf
18. Pelotista padel rules (ikincil): https://pelotista.com/blog/padel-rules
19. Rivilla-García et al. (2019), Overhead smash velocity with/without opposition, Kinesiology: https://abacus.universidadeuropea.com/entities/publication/80626d63-26a3-4db5-b792-7aca5fc8708e
20. Martín-Miguel et al. (2024), Game Dynamics in Professional Padel, Sports: https://www.ncbi.nlm.nih.gov/pmc/articles/PMC11359520/
21. Ball impact position in recreational male padel players (PubMed 33430496): https://pubmed.ncbi.nlm.nih.gov/33430496/
22. Musculoskeletal disorders in padel: from biomechanics to sonography: https://www.ncbi.nlm.nih.gov/pmc/articles/PMC11178742/
23. Universidad Pontificia Comillas, tez: flat smash kinematics and variability: https://repositorio.comillas.edu/items/ccc58a1e-d046-4258-8765-a66e23aa4eff/full
24. LTA, Essential tips on padel overheads, bandeja and smash: https://ltapadel.org.uk/play/padel-tips-and-techniques/overheads-bandeja-and-the-smash/
25. Pelotista, The bandeja shot in padel: https://pelotista.com/blog/the-bandeja-shot-in-padel
26. Babolat, Padel hitting techniques: https://www.babolat.com/gb/news-articles-blog-padel-hitting-techniques/padel-hitting-techniques.html?section=news
27. The Padel School, How to move your feet: https://thepadelschool.com/padel-tips/how-to-move-your-feet
28. The Padel School, The one padel skill you are ignoring (footwork): https://thepadelschool.com/post/skills-padel-footwork
29. Podcast, Move like a player (footwork): https://www.spreaker.com/episode/move-like-a-player-footwork-patterns-that-change-everything--72674157
30. Çift konumlanma, orta top ve lob sahipliği kuralları için kaynak bulunamadı; §6 kuralları [T] olarak işaretli.
31. Bates, geri koşu ve ileri koşu karşılaştırması (azami geri koşu hızı ileri koşunun ort. %69,8'i, bireysel %60,3–79,2): https://pages.uoregon.edu/btbates/backward/alan2.htm
32. Movement patterns and player load: insights from professional padel (Biology of Sport 2025; 83 erkek profesyonel, 23 maç, WIMU Pro): azami hız medyan 15,2 km/h, azami ivme 4,61 m/s², azami yavaşlama −4,54 m/s², ivmelerin ~%80'i 1–2 m: https://pmc.ncbi.nlm.nih.gov/articles/PMC11694210/

Kaynak eşlemesi: [?] işaretli sayısal değerlerin (lob oranı, bölge dağılımı, duvar
vuruşu, Madrid 2021, omuz %19,7) URL'leri arama çıktısında net değildi; bunlar kullanılmadan
önce ilgili makaleye bakılmalı.

---

## 8. Fizik ve kural tasarımına etki (özet)

- Top fiziği: kütle/çap/sekme aralığı [K 16] başlangıç olabilir; sekme katsayısı
  135–145 cm'lik aralığa göre kalibre edilir [K 16, T].
- Duvar mantığı, en önemli fark: "sekmeden önce cam" = out. Bu tek kural, motorun ilk
  kontrol sırası olmalı.
- Servis: alttan + diagonal + sekme. Yan cam geçerli, yan file hata [?].
- Net'te %16 lob (tek kaynak) ile %60 filede kazanılan lob (ikinci kaynak) çelişmiyor ama
  ölçü farklı; oyunda lob sıklığı tasarım hedefi olarak [T] belirlenmeli.
- Zaman: sayı süresi 13,5–14,8 s ve 10–11 vuruş [K 20]; maç tempo hedefi bu aralıkta.

## 9. Açık sorular (yasin'e sorulmalı)

1. "Por tres" / "por cuatro" terimlerinin tanımı ve FIP Regla 16 metni.
2. Servis sekme yeri (servis kutusu mu, rakip kutusu mu) ve yan file'ın servis hatası
   olup olmadığı: FIP metni.
3. Altın puan: oyunda varsayılan mı, seçenek mi?
4. "Smash x3 / x4" tanımı; rulo, gancho, chiquita, bajada tanımları.
5. Bandeja, víbora, lob, volley ve servis için hız hedefleri (şu an tahmin).
