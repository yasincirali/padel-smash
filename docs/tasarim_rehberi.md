# Padel Smash: sanat ve tasarım kural seti

> 10 Aralık 2026. Kaynak: yasin "iki oyun için de bana tasarım dili, yönü, fonksiyonalitesi gibi bize yön gösterecek ve kural
> seti oluşturtacak artifactler ver"; "tasarım ögesi olarak birdie-smash'teki tüm özellikleri kullan, ekstrası gerekirse webden
> araştır". Görsel sürüm: `/home/user/padel-rehber/index.html` (aynı numaralar). Birdie'nin
> `docs/arayuz_tasarim_dili.md` §7–10'u (sadelik, renk rolü, denetim listesi, AI slop yok) burada da geçerlidir.

Etiketler: **[kesin]** yasin'in kararı, yeniden açılmaz; **[öneri]** bu rehberin önerisi, yasin değiştirebilir.
"Ölçüm" diyen kural ekran turu karesinde, `tool/core_test`'te ya da kontrast hesabıyla sınanır. Kaynaksız sayı "tahmin" yazar.
Bir kuraldan bilerek sapılırsa nedeni kodda karar yorumu olarak ve PR'ın "HIG kontrolü" bölümünde yazılır.

## Y. Yön ve sabitler

- **Y1 [kesin]** Her spor ayrı uygulama. Padel Smash'te tenis ya da badminton markası, ekranı, raketi, topu yok.
- **Y2 [kesin]** Güçlü yanımız oynanış. Maç hissini bozan (kare süresi, girdi gecikmesi, top okunurluğu) özellik girmez.
- **Y3 [kesin]** Oyuncu tek karakteri yönetir; ortak YZ'dir (sonra arkadaş). Kontrol tek parmak: dokun = güvenli vuruş, kaydır = yön, güç ve tür.
- **Y4 [kesin]** Top fiziği gerçek simülasyondur (Core, 240 Hz). Elle çizilmiş yay yok; görsel efekt yörüngeyi değiştirmez.
- **Y5 [kesin]** Arcade öğeler var (güç hazır, özel sayı yazısı, kısa ağır çekim); kuralı Core'da, etkisi `core_test` ölçüm satırıyla.
- **Y6 [kesin]** Premium ve sportif: sade, net, zarif. Gereksiz gradyan, neon parıltı, jenerik AI görünümü yok.
- **Y7 [öneri]** Her yeni öğe beş sütundan birine hizmet eder (Kort gerçek, Vuruş hissedilir, Tek parmak, Skor tabelası dili, Sakin premium); hiçbirine hizmet etmiyorsa girmez.

## G. Görsel kimlik

- **G1 [kesin]** Menü paleti yön C'den gelir. 11 Ara 2026'dan beri menü zemini düz mavi değil, kariyer basamağının kortundaki gerçek 3B sahnedir (oyuncunun karakteri sahnede); arayüz onun üstünde lacivert cam katmanlarda durur (dolgu opaklığı .72–.93, üstte 1 px açık kenar, bulanıklık ve gölge yok). Kort mavisi `#1a5fc4` vurgu yüzeyi, koyu panel `#143f85`, lacivert `#0b1630`, kırık beyaz `#f4f1ea` yazı, limon `#d7f23c` vurgu. Yeni ham renk yazılmaz; renk `padel_menu.uss` ve `Tema.cs`'ten okunur.
- **G2 [öneri]** 60-30-10: ekranın ~%60'ı zemin, ~%30'u panel, en çok ~%10'u limon. Ölçüm: ekran karesinde limon piksel oranı ≤ %12.
- **G3 [kesin]** Limon yalnız tek birincil eylem, seçili durum ve toptur. Mavi üstünde yazı rengi olmaz (4,8:1); limon üstünde yazı lacivert (14,2:1).
- **G4 [öneri]** Takımlar: oyuncu ve ortak kırık beyaz `#f2f4f7`, rakipler mercan `#e4572e`. "Sen" işareti ayak altında limon halka ve skor şeridinde limon nokta + "Siz" yazısı.
- **G5 [öneri]** Top her kortta zeminden ayrışır: ölçülen renk kontrastı ≥ 3:1 (WCAG grafik eşiği) ve topun altında her zaman koyu temas gölgesi. Sahil (3,45:1 taban renkte, ışıkta daha düşük) ve uzak yarı ilk düzeltilecek yerdir.
- **G6 [öneri]** Topun görünür çapı okunurluk için büyütülür (başlangıç ×1,6, tahmin; Birdie tüy topta ×3,2), fizik çapı aynı kalır. Hızlı vuruşta kısa iz.
- **G7 [öneri]** Kit zeminden parlaklıkla ayrılır: her kitte zemine karşı ≥ 3:1 olan en az bir büyük parça. Mercan tek başına bütün zeminlerde 1,2–3,1:1 kalır; rakip kitine kırık beyaz şort ya da yaka eklenir.
- **G8 [kesin]** Farklı zeminli kortlar: Gece mavi (varsayılan), Yeşil kulüp, Toprak rengi, Sahil, Salon. Yeni tema `Tema.cs`'e tek satır + G5, G7, G9 ölçümü.
- **G9 [öneri]** Kort çizgisi zeminden ≥ 4:1 ayrışır (bugün en düşük Sahil 4,2:1).
- **G10 [öneri]** Atmosfer: tek yönlü ışık, sert gölge. Projektör halesi yalnız Gece mavi ve Salon'da; gündüz temalarında yok. Salon'daki mor reklam şeridi (`#7f5cff`) neon kuralına aykırı, panel rengine çekilir.
- **G11 [öneri]** Tipografi: tek aile (şimdilik Unity yerleşik yazı tipi), iki ağırlık (normal, kalın). Rakam kahramandır: kalın, sabit genişlikli, sıkı aralık (−2 px). Boy ölçeği (26 Ara 2026, tasarım şartnamesi) yedi rol: 34 / 28 / 22 / 17 / 15 / 13 / 11 pt. Tek istisna skor tabelası rakamı ve "Kazandın": 56 (kısa telefonda 34). Ölçüm: `tool/tasarim_kontrol.py`.
- **G12 [kesin]** Yazı ve animasyon kodda yaşar; görsele pişirilmiş yazı yok. Logo yalnız işarettir, oyunun adı kodda yazılır.
- **G13 [öneri]** Simgeler kodda çizilir (jeton halkası, ok, seviye kutucuğu); çizgi 1,5, vurgu 3; emoji ve yazı tipi glifi yok.
- **G14 [öneri]** Şekil dili (26 Ara 2026): köşe öğenin türüne bağlı: 8 etiket, 12 düğme ve satır, 16 kart, 24 alt sayfa; hap ve daire yarı boy; kalın düz çizgi skor tabelasından gelir. Gölge, parıltı, cam bulanıklığı yok.
- **G15 [kesin]** Karakter anatomik oranlıdır; raket her zaman sağ elde ve her zaman padel raketidir (delikli dolu yüz, köprü üçgeni, bilek kordonu). Her önizlemede padel raketi görünür.
- **G16 [öneri]** Raket şekli (yuvarlak, damla, elmas) şimdilik yalnız görünüştür; ileride değer taşırsa etkisi zamanlamanın yarısını geçmez ve gerçek parayla satılmaz.
- **G17 [öneri]** Yapay görüntü yalnız dekor içindir (açılış, mağaza arka planı, uzak çevre). Arayüz, yazı, karakter, top, kort çizgisi ve simge asla üretilmez (açık karar A6).

- **G18 [öneri]** Aralık tek ölçek: 4, 8, 12, 16, 24, 32, 48. Kenar 16; 600 pt'den geniş ekranda 24, 840'tan genişte 32. 1 panel birimi = 1 pt. Ölçüm: `tool/tasarim_kontrol.py`.

## H. Hareket ve his

- **H1 [kesin]** Hareket tüm vücut ve anatomik olarak akıcıdır: hazırlık, gövde dönüşü, yükleme, temas, takip, toparlanma. Tek uzuv pozu ("kalas gibi") yok.
- **H2 [kesin]** Backhand ayrı klip; aynalama yok.
- **H3 [öneri]** Ayak işi: rakip vurduğu anda split step, ayak zeminde kaymaz, adım gidilen yöne döner, sayıdan sonra merkeze dönüş.
- **H4 [kesin]** Vuruş hissi: smaç, kesik (bandeja, víbora), backhand, bırakma (dejada) ve vole ayırt edilir. Her vuruş üç kanalda (ses + titreşim + görsel) ve üçü `VurusImza`'daki tek satırdan.
- **H5 [öneri]** Vuruş duraklaması yalnız sert vuruşlarda: smaç 72 ms, bajada 40, víbora 34, sert 28, bandeja 22; yumuşak vuruşta 0. Rakip/ortak vuruşunda yarısı.
- **H6 [kesin]** Ağır çekim kısa, hafif ve yalnız vuruştan hemen önce; top havada asılı kalmaz. Öneri sınırı: ≤ 0,35 sn gerçek zaman, zaman ölçeği ≥ 0,5 (tahmin).
- **H7 [kesin]** Kamera dinamik, taban eğim 46°. Ofsetler küçük (kayma ≤ 0,7 m, yaw ≤ 2,2°); kortun yakın köşeleri ve insan çifti hep kadrajda; kaydırılmış izdüşüm yok.
- **H8 [öneri]** Kamera sarsıntısı yalnız smaç ve sert cam vuruşunda; şu an 0,18 sn, literatür ≤ 0,12 sn öneriyor: playtest ile kısaltılır.
- **H9 [kesin]** Zemin ve top hissi kritik: yere değince toz + iz (renk temadan), cama değince dalga, tele değince parıltı; her temasın sesi ayrı.
- **H10 [öneri]** Geri bildirim sırası: 1 top ve temas, 2 kendi vuruşun, 3 sayının sonucu, 4 ödül. Kortta aynı anda en çok 2 yüzen yazı.
- **H11 [öneri]** Titreşim temas başına bir çağrı (karede en güçlüsü); rakip vuruşunda yalnız smaçta hafif tık.
- **H12 [kesin]** Hareketi azalt (oyunun ayarı ya da telefonunki, `Ayar.cs`): duraklama, sarsıntı, genişleyen halka ve ışın yok, menü geçişi anında; ses ve titreşim aynen kalır.
- **H13 [öneri]** Menü hareketi 150–300 ms ease-out (sayfa kayması 240 ms); her dokunuşa 100 ms içinde görünür tepki + ses + titreşim.

## A. Arayüz

- **A1 [kesin]** Menü yön C "Maç kartı": skor tabelası dili, dev rakam, yatay sayfalar (Oyna, Karakter, Yetenekler). Sekme çubuğu 11 Ara 2026'dan beri ALTTA (Birdie gibi, başparmak erişimi); kariyer haritası ve maç sonu ayrı katmandır.
- **A2 [öneri]** Ekran başına tek iş, tek birincil eylem (limon dolgu, tam genişlik, altta). İlk ekranda en çok 7 ± 2 dokunulabilir öğe.
- **A3 [kesin]** Skor şeridi üstte ortada. Maçta başka kalıcı öğe: skorun altında güç noktaları, uzun rallide sağ üstte vuruş sayacı.
- **A4 [öneri]** Maçın alt yarısı kaydırma alanıdır; orada düğme, yazı ya da reklam yok. Duraklat düğmesi sol üstte (44 pt).
- **A5 [öneri]** Sonuç kartı: büyük "Kazandın" ya da "Kaybettin" + skor, en çok üç ödül satırı (xp, jeton, puan), tek birincil "Devam"; ödüllü reklam ikincil.
- **A6 [kesin]** Durum yazıyla: Giyili, Sende, fiyat, "Sv 5'te açılır", "Eksik 120 jeton", "Tavan". Kilitte neden ve ne zaman birlikte.
- **A7 [kesin]** Yazı asla üst üste binmez: 320×568'den 430×932'ye, TR + EN, ×1 + ×2 yazı boyunda. Etiket daralmaz, değer daralır. Ölçüm: ekran turu `yazi_tasma` + `yazi_cakisma` toplam 0.
- **A8 [öneri]** Türkçe metin: cümle düzeni, büyük harfli başlık yok, düğme fiil ("Oyna", "Giy", "Yükselt"), ek ünlü uyumu koddan (`BulunmaEki`), binlik ayırıcı nokta.
- **A9 [öneri]** Boş durum tek cümle + tek eylem. "Yakında" öğesi ekrana konmaz (26 Ara 2026: yapılamayan iş yer tutmaz).
- **A10 [öneri]** Skor şeridi ve HUD menülerle UI Toolkit'e taşınır (VoiceOver etiketi için).

## İ. İşlev ve oyun döngüsü

- **İ1 [öneri]** Çekirdek döngü: maç (2–4 dk) → sonuç kartı → ilerleme → tek dokunuşla sıradaki maç.
- **İ2 [öneri]** Kariyer 7 basamak, her basamak bir kort; yenilgi ilerlemeyi geri almaz.
- **İ3 [kesin]** Yetenek puanı yalnız maçtan gelir, hiçbir zaman satılmaz.
- **İ4 [kesin]** Zamanlama yetenekten önemlidir: tüm yetenekler tavanda bile ralli kazanma oranı farkı zamanlamanın etkisinden küçük kalır (bugün +2,6 puan, `core_test` ölçer).
- **İ5 [kesin]** Gelir = reklam + görünüm + yumuşak para.
- **İ6 [öneri]** Görünüm oyunu etkilemez.
- **İ7 [öneri]** Dürüst dükkân: rastgele sandık, geri sayım, süreli teklif yok; fiyat mağazanın yerel fiyatıyla.
- **İ8 [öneri]** Reklam yeri (Birdie): maç üstünde şerit yok, geçiş reklamı yok; ödüllü reklam yalnız maç sonunda, gönüllü (+%50 jeton); Karakter sayfasında reklam yok; maçta reklam yalnız kort kenarı panosunda.
- **İ9 [öneri]** Günlük içerikte seri, kaçırma cezası ve geri sayım yok.
- **İ10 [kesin]** Çevrim içi sonra: (1) arkadaşla aynı takım, YZ rakibe karşı; (2) dört arkadaş 2'ye 2; (3) dereceli eşleşme. Tek başına kariyer her zaman kalır.

## E. HIG ve erişilebilirlik

- **E1 [kesin]** Dokunma alanı ≥ 44 pt (menüde 44 birim, 1 birim = 1 pt; birincil düğme 52), komşu alanlar arası ≥ 6 pt.
- **E2 [kesin]** Yazı ölçeklenir (×2'de taşma yok), en küçük 11 pt. Telefonun yazı boyu izlenir (`Ayar.YaziOlcek`); büyük yazıda sayfa kayar, birincil düğme yerinde kalır.
- **E3 [kesin]** Kontrast: gövde yazısı ≥ 4,5:1, büyük kalın ≥ 3:1, simge ve çerçeve ≥ 3:1.
- **E4 [kesin]** Anlam yalnız renkle verilmez (seçili: kalın + çizgi; takım: konum + ad; vuruş türü: ses + şekil + renk).
- **E5 [kesin]** Güvenli alan; menüde kenardan 24 pt içeride başlamayan kaydırma sistem geri hareketine bırakılır.
- **E6 [öneri]** Erişim etiketi her basılabilir öğede (`MenuErisim.cs`, VoiceOver ve TalkBack); ses düzeyi, titreşim ve hareketi azalt Ayarlar'da (`MenuAyar.cs`).
- **E7 [öneri]** İzin ve mağaza puanı isteği oyuncu birkaç maç oynadıktan sonra, bağlamında.

## P. Performans ve üretim

- **P1 [kesin]** Takılma yok: karede tahsisat yok, havuz, kayıt maç ve sevinç bittikten sonra.
- **P2 [kesin]** Core saf C#, UnityEngine yok; yeni kural = Core değişikliği + `core_test` satırı.
- **P3 [öneri]** Tasarım kararı gerçek oyun karesiyle doğrulanır (ekran turu), mock-up'la değil.
- **P4 [öneri]** Katalog sırası değişmez, yeni eşya sona eklenir (kayıt sıra tutar).
- **P5 [öneri]** Cihaz kalite basamakları (Birdie `Kalite`): eski telefonda gölge ve MSAA düşer, 60 fps korunur.

## Açık kararlar (yasin'in)

| # | Karar | Öneri | Neden |
|---|---|---|---|
| A1 | Logo | A (düz) | Küçük boyda (29–60 pt) gren ve turuncu yay B'yi bulanıklaştırır; düz renk yön C ile aynı dil. Mavi `#1a5fc4`, zemin `#0b1630`'a çekilsin. |
| A2 | Figür stili | Birdie'nin oyuncak iskeleti + klip hattı, padel'e özgü görünüş | 13 padel klibi bu iskelette hazır; yeni figür klipleri baştan pişirmek demek. Ayrım kıyafet, saç ve oranla. |
| A3 | Para birimi adı | "Jeton" kalsın | "Top" topla karışır, "pala" Türkçede kılıç; jeton anlaşılır, glif kodda hazır. |
| A4 | Yetenek bonusu gücü | Şimdilik aynı, playtest sonra en çok +5 puan | Zamanlama önce gelir kuralı; "hissedilmiyor" denirse sınırlı artış, sayısı ölçümle. |
| A5 | Sayı biçimi | Kısa maç + altın sayı varsayılan; Star Point ileride "uzun maç" seçeneği | Kısa seans; Skor.cs ikisini de destekliyor. |
| A6 | Dekor için görüntü üretimi | Yalnız açılış ve mağaza arka planı, yasin onayıyla | G12, G15, G17; oyun içi öğe kodda. |
