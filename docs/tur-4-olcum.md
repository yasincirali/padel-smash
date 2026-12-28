# Tur 4: oyun dinamikleri (adımlama, vuruş, duvar, top fiziği)

yasin 2026-12-19: "burada oyun dinamiklerine odaklanalım adımlamalar vuruşlar bu spora özel duvar kullanımı, top fiziği
bunları iteratif sürekli iyileştirelim otomated şekilde başla". Her tur aynı ölçüyle başlar ve biter:
`dotnet run -c Release --project tool/core_test -- gercek` (≈10 sn; 30 maç eşit YZ .6 + 16 maç güçlü YZ .85, sabit tohum).
Kaynaklar `docs/vurus-ve-animasyon.md` §7: K20 (WPT 2020), K31 (geri koşu), K32 (profesyonel padel cihaz ölçümü).
Denetim: `dotnet run -c Release --project tool/core_test` (15 test) ve `tool/ayak_olc` (ayak kayması).

## Tur 4a (2026-12-19): yöne bağlı koşu ve hareket alanı

Değişen (Core `Mac.cs`):
1. **Yöne bağlı azami hız** (`YonHiz`, `YAN_K .88`, `GERI_K .72`). Sporcu fileye bakar; geri koşu ileri koşunun %72'si
   (K31 ort. %69,8; padelde uzun geri koşuda kalça çevrilip çapraz adım atıldığı için biraz üstü), yan kaydırma %88
   (tahmin). Yuru, planlayıcı (KosuSure) ve tampon tahmini (KosuYol) aynı değeri kullanır.
2. **Hareket alanı hedefe de uygulanır** (`ALAN_X/ON/ARKA`). Cama yapışık topun duruş noktası alanın dışındaydı; sporcu tam
   hızla 9,6 m sınırına koşup tek karede duruyor ve iç hızı sıfırlanmadığı için sınıra karşı "yerinde koşuyordu".

| Ölçü | Önce | Sonra | Gerçek |
|---|---|---|---|
| Vuruş/sayı, eşit YZ .6 | 9,5 | 8,3 | 10–11 [K20] |
| Vuruş/sayı, güçlü YZ .85 | 12,8 | 11,0 | 10–11 [K20] |
| Sayı süresi, güçlü YZ | 18,4 sn | 16,5 sn | 13,5–14,8 sn [K20] |
| 6 m geri koşu (dinamik [2]) | 1,66 sn, ort. 3,61 m/s | 2,03 sn, ort. 2,96 m/s | geri < ileri [K31] |
| Rallide geri koşu ort. hızı | 3,19 m/s | 2,76 m/s | |
| Azami ivme (0,1 sn pencere) medyanı | 46,9 m/s² | 20,0 m/s² | 4,6 m/s² [K32] |
| Sınıra çakılma (> 25 m/s², rallide) | çok (medyan 46,9) | 0 kare | |
| botmac eşit YZ vuruş/sayı | 9,4 | 8,4 | |
| botmac dokunuş Yardımlı (kilit ≥ 11) | 12,5 | 11,4 | |
| botmac akıllı Pro / .85 | 11,1, taraf0 %60 | 10,2, taraf0 %50 | |
| Ayak kayması (ayak_olc, 4 maç, ham ort.) | 0,21 m/s | 0,20 m/s | |

Denenip bırakılan: savunmada lob payı (`Mac.LOB_FILE`, tarama için static). .62 → .50/.42/.35: tempo 0,66 → 0,75 vuruş/sn
(K20 0,80'e yaklaşır) ama bandejalı sayı %49 → %32, smaçlı sayı %20 → %12 (K20 %50–60 ve %30–48'den uzaklaşır), vuruş/sayı
değişmez. .62'de kaldı.

Ölçülüp henüz dokunulmayan (tur 4b adayları, öncelik sırasıyla):
- **Fren/ivme:** FREN 16 m/s² cihaz ölçüsünün (−4,5) çok üstünde; azami ivme medyanı hâlâ 20 m/s². Cihaz ölçüsü yumuşatılmış
  olduğu için hedef 8–10 m/s² (tahmin); planlayıcı ve kilitlerle ölçülerek.
- ~~Camda dönüş etkisi yok~~ (4b'de ölçüldü, değişiklik gerekmedi; aşağıda).
- ~~Duvar fazla~~ (tur 4e: K20'nin tablosu okundu, duvar payı gerçeğe uygun; aşağıda).
- **Vuruş karışımı:** Drive vuruşların %2'si, Bajada ~%0; eşit YZ'de smaçlı sayı %20 (K20 %30–48).
- Servis kurulumu: servisçi çizgiye yürürken (hata sonrası) 0,1 sn'de ~43 m/s² sıçrama (çizgi bandı kırpması; ralli dışı).

Cihazda denenmedi.

## Tur 4b (2026-12-19): cam sekmesinde dönüş — ölçüldü, değişmedi

Soru: yalın 45° testinde yan dönüş camda çıkış açısını değiştirmiyor (46°/47°/47°); MU_CAM .12 (tahmin) düşük mü?
Ölçü gerçek vuruşlarla yapıldı (`gercek` testinin [cam] satırları): file önünden (y −4) dibe atılan top sekip arka cama gider;
camdan sonraki ilk sekmenin cama uzaklığı (küçükse top camda "ölür").

| MU_CAM | bandeja | víbora | vole | drive | sert | víbora yan cam açısı | eşit YZ vuruş/sayı |
|---|---|---|---|---|---|---|---|
| .12 (şimdiki) | 2,24 m | 4,79 | 3,80 | 7,47 | 9,93 | 21° (bandeja 25°, vole 25°) | 8,3 |
| .25 | 2,47 | 4,99 | 3,80 | 8,51 | 9,82 | 23° | 7,9 |
| .40 | 2,47 | 4,99 | 3,80 | 8,51 | 9,82 | 26° | 8,2 |

Sonuç: padelin bilinen davranışı şimdiki değerle zaten var: kesik bandeja camdan sonra cama 2,2 m'de ölüyor, düz drive
7,5 m'ye çıkıyor, víbora yan camdan en dar açıyla (cama en yakın) çıkıyor. Bunu zemin sekmesindeki kesik modeli (Top.KESIK_*)
yapıyor. Sürtünmeyi artırmak kaynaksız ve farkı büyütmüyor (bandeja daha uzağa çıkıyor), ralliyi kısaltıyor. MU_CAM .12'de kaldı;
ölçü satırları testte kalıyor.

## Tur 4c (2026-12-20): servis kurulumunda geri yürüyüş, fren denemesi

Değişen: servisçi çizginin 5 cm önündeki bantta her adımda çizgiye kırpılıyordu; servis hatasından sonra fileden geri yürürken
banda girince 3–5 cm geriye atlıyordu. Artık yalnız çizgiyi öne doğru geçerken durur. Ölçü (`gercek`, `LOB_FILE=.35
CHIQ_FILE=.35` ile, hatanın çok göründüğü ayar): 0,1 sn'de > 25 m/s² sıçrama 73 + 9 kare → 0; eşit YZ ivme medyanı 40,3 → 19,9.
`gercek` iddiası artık servis kurulumunu da sayar. 15/15 yeşil.

Denenip gönderilmeyen (fren/ivme): ileri ve yanal ivmeyi tek elipste sınırlamak (azami ivme medyanı 20 → 16 m/s²) ve FREN
16 → 12 (→ 12 m/s²; güçlü YZ 10,0 vuruş, 15,3 sn, K20'ye daha yakın). İkisi de botmac kilidini kırdı: kaydırma Kolay'da topun
oyuncuya değdiği sayı 0,87 → 2,36–2,64/100 (sınır 2); FREN 12'de dokunuş Yardımlı 10,9 vuruş (kilit ≥ 11). Çeviklik düşünce
sporcular topun yolundan çekilemiyor. Sıra: önce topun yolunda durmama planı (Mac.YoldaDurur, GOVDE_YOL_*) ve ortak/ev
konumu güçlenecek, sonra fren gerçeğe yaklaştırılacak.

## Tur 4d (2026-12-20): fren 16 → 12 — ölçüldü, gönderilmedi

Elipssiz, yalnız FREN 12: 15/15 yeşil, tam hızdan durma 0,27 → 0,35 sn, azami ivme medyanı 20 → 17 m/s². Ama topun oyuncuya
değdiği sayı (botmac "gövde temiz", 100 sayıda) her ayarda arttı: eşit YZ 0,84 → 1,19, akıllı Pro/.85 0,82 → 2,04, dokunuş
Yardımlı 0,68 → 1,99, ilerleme tavan 1,40 → 2,19 (kilit yalnız kaydırma ayarlarında, < 2, orada 1,0–1,4). Gerçekçi fren ile
"top bana çarptı, sayıyı kaybettim" hissi arasında oyun hissi kararı: yasin'e soruldu. Ayrıca duruşu topun yolundan 0,35 m'ye
kadar kaydırmak (YoldanCekil) denendi: temas düşmedi (kaydırma Kolay 1,00 → 1,09), dokunuş kilidi kırıldı; bırakıldı.

## Tur 4e (2026-12-20): K20 kıyası düzeltildi

K20'nin makalesindeki Tablo 3–4 (erkek, set aralığı) okundu: arka cam forehand sayıların %42–45'inde, backhand %34–36'sında, yan
cam %7–26'sında; lob %76–81, vole %58–78, bandeja %44–48, düz smaç %30–33. Özetteki "%30–48" arka cam ve düz smacın birlikte
aralığıydı. Oyunda duvarlı sayı %66–74, lob %84–88, bandeja %49–56 (eşit/güçlü YZ): gerçeğe yakın, değişiklik gerekmez.
Kalan fark: düz smaç eşit YZ'de %20 (güçlü YZ %32, uygun), drive vuruşların %2'si.

## Tur 4f (2026-12-20): arka camdan dönen yüksek topa bajada

Önce: bajada vuruşların %0'ı, sayıların %0'ı (K20 erkek Tablo 4: sayıların %14–17'si). Planlayıcı cam sonrası topu yer vuruşunun
ideal boyunda (0,95 m) almak için hep inmesini bekliyordu; YZ bajadayı ancak top tesadüfen 1,6 m üstündeyken %30 olasılıkla seçiyordu.
Değişen (`Mac.Planla`, `YzSec`): arka camdan dönen (|y| > 7), inen, 1,6–2,5 m'deki top için bajada maliyeti (BAJADA_M .65 +
|z − 2,05| × .6 + klip aralığı dışı) yer vuruşu maliyetiyle karşılaştırılır; YZ bu boyda bajadayı .3 + beceri × .3 olasılıkla seçer.

| BAJADA_M / P | eşit YZ bajadalı sayı | güçlü YZ | bandeja (eşit/güçlü) | vuruş/sayı (eşit/güçlü) |
|---|---|---|---|---|
| (önce) | %0 | %0 | %51 / %57 | 8,2 / 11,1 |
| .55 / .5 | %33 | %46 | %46 / %44 | 8,6 / 11,3 |
| .60 / .3 | %23 | %36 | %48 / %47 | 8,6 / 11,7 |
| .66 / .3 | %11 | %13 | %50 / %55 | 8,3 / 11,2 |
| **.65 / .3** | **%15** | **%18** | %50 / %55 | 8,4 / 11,7 |

15/15 yeşil; `gercek` artık bajadalı sayı payını (%8–30) kilitler. Cihazda denenmedi.

## Tur 4g (2026-12-20): savunmada lob payı

Tempo ölçüsü (güçlü YZ, 30 maç, vuruştan sonraki vuruşa süre): lob 2,77 sn, vole 0,85, bandeja 0,68, ortalama 1,44 sn (K20 0,80
vuruş/sn ≈ 1,25 sn). Lob vuruşların %28'i. Savunmada (rakip filede) lob/chiquita payı (Mac.LOB_FILE/CHIQ_FILE):

| lob / chiquita | güçlü YZ lob | bandeja | smaç | bajada | sayı sn | tempo | eşit YZ lob / bandeja |
|---|---|---|---|---|---|---|---|
| .62 / .20 (önce) | %88 | %55 | %30 | %18 | 17,1 | 0,68 | %84 / %50 |
| **.54 / .24** | **%86** | **%52** | %29 | %17 | **16,4** | **0,71** | %81 / %46 |
| .48 / .27 | %82 | %43 | %25 | %14 | 15,3 | 0,74 | %75 / %41 |

K20 erkek: lob %76–81, bandeja %44–48, düz smaç %30–33, bajada %14–17, sayı 13,5–14,8 sn, 0,80 vuruş/sn. .54/.24 seçildi:
hepsini biraz yaklaştırıyor, smacı korumak için .48'e inilmedi. 15/15 yeşil. Cihazda denenmedi.

## Tur 5h (2026-12-28): usta YZ lobu alçak atar (tempo)

Sayıyı uzatan lobun havada kalışı. Tablo açısını (1,02 rad) herkese indirmek tempoyu yükseltti ama iki şeyi bozdu: cam çıkışı
alçaldığı için bajada %17 → %4, yalnız dokunan aceminin Yardımlı rallisi 11,1 → 10,5 vuruş (kilit 11). Bu yüzden açı YZ becerisine
bağlandı: `beceri ≤ .6` tablo açısı aynen (oyuncunun kendi lobu ve alt basamaklar değişmez), `≥ .8` LOB_USTA. Bajada eşiği aynı
geçişle BAJADA_M_USTA kadar kolaylaşır.

| güçlü YZ (.85), 16 maç | vuruş/sayı | sayı sn | tempo | lob | bandeja | smaç | bajada |
|---|---|---|---|---|---|---|---|
| önce (1,02) | 11,6 | 16,4 | 0,71 | %86 | %52 | %29 | %17 |
| .95 / .03 | 10,1 | 13,4 | 0,76 | %86 | %53 | %30 | %14 |
| **.93 / .05** | **10,6** | **13,4** | **0,79** | %84 | %53 | %30 | %17 |
| .91 / .06 | 9,8 | 12,3 | 0,80 | %85 | %57 | %31 | %15 |
| K20 erkek | 10–11 | 13,5–14,8 | 0,80 | %76–81 | %44–48 | %30–33 | %14–17 |

Eşit YZ .6: değişmedi (8,7 vuruş, 12,5 sn, 0,70). Akıllı oyuncu / .85 240 maçta %45 ve %52 (başa baş kalıyor). `gercek` artık güçlü
YZ temposunu (≥ 0,75) ve bajadasını (%8–30) da kilitler. Cihazda denenmedi.
