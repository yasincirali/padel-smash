# Tur 5: Tennis Smash ve Birdie Smash'ten padele

yasin 2026-12-28: "Şimdi tennis ve birdie den mekanik vuruş hissi rekabet hissi menu giş dinematikkeri incele kendinde
yapılabilecekleri çıkar ve bitirmeye başla". İki oyun yalnız okundu, dokunulmadı. Kod alınmadı; çözümün ilkesi padelin
kendi yapısına (çiftler, cam, ortak) ve `docs/tasarim_rehberi.md`'ye göre yeniden kuruldu.

## Karşılaştırma

| Başlık | Tennis | Birdie | Padel (tur 5 öncesi) |
|---|---|---|---|
| Vuruş hissi | Raket girer, ses/titreşim/halka birlikte, tutuş, top tam hızla çıkar; üç sınıf; gerçek kayıt sesler | Zamanlama halesi, vuruş yazısı, smaçta yakın plan | Vuruş başına imza (ses, titreşim, halka, duraklama) var; ama raket tek karede topa ışınlanıyor, yazı raketin üstünde, smaç sonrası zaman yavaş açılıyor, sesler sentez |
| Mekanik | Kritik sayıda ağır çekim | 3 zorluk, akıllı rakip | 3 yardım kademesi, tampon, kural eksiksiz; tempo 0,71 vuruş/sn (gerçek 0,80) |
| Rekabet | Maç sonu filmi, en iyi sayının tekrarı, seyirci, yenilgiden sonra açıkça söylenen kolaylık | Patron tanıtımı, zafer kamerası, anında tekrar, laf atan rakip, maç sayısında sessizlik ve kalp atışı | Puan nedeni yazısı, baskı rozeti, seri ve rekorlar, "Tekrar oyna" var; tekrar, maç sonu sahnesi, rakip kimliği, yenilgi nedeni yok |
| Giriş sinematiği | Açılış, maça geçiş | Rakip sahaya girer, VS kartı, kısa tekrar hâli, dokununca atlanır | Açılış var; menüye ve maça geçiş tek karede kesme |

## Sıra (oyuncuya etkisine göre)

| # | İş | Neden | Durum |
|---|---|---|---|
| 1 | Temas anı: raket → ses/titreşim → tutuş → tam hızlı çıkış; üç sınıf; yazı raketin üstünden kalkar | Maçta her vuruşta hissedilir | 5a |
| 2 | Maç sonu sahnesi: kazanan çift birlikte sevinir; sonra kart | Maçın duygusu burada bitiyor, şimdi kesmeyle bitiyor | 5b |
| 3 | Sonuç kartı: yenilginin bir nedeni ve bir çaresi, rövanş ana yol | Birdie araştırmasının ilk sıraları | 5d |
| 4 | Menüye ve maça sinematik giriş: kort süzülmesi, rakip çiftin tanıtımı, oyun kamerasına iniş | Her maçta görülür; kısa ve atlanır | 5c |
| 5 | Anında tekrar: camdan çıkış, x3/x4, uzun ralli | Padelin en gösterişli anları | 5e |
| 6 | Kritik sayı gerilimi: altın puan, set ve maç puanı | Rozet yazıyor ama hissettirmiyor | 5e |
| 7 | Adlı rakip çiftler ve aralarındaki geçmiş | Rövanşın anlamı olsun | 5c, 5d |
| 8 | Yenilgi serisinde açıkça söylenen kolaylık | Gizli yardım yok | 5d |
| 9 | Gerçek kayıt sesler (lisansı açık depoya uygun) | Sentez vuruş sesi en zayıf kanal | aranıyor (aşağıda) |
| 10 | Tempo 0,71 → 0,80 vuruş/sn | `core_test -- gercek` ile ölçülerek | yazıldı (tur 5h): güçlü YZ 0,79; alt basamaklar bilerek aynı |
| 11 | Kort kenarı seyircisi | Atmosfer; kare hızı izin verirse | 5f |

Padele uymayan: tenisin nefes/dayanıklılık düzeni (çiftlerde koşu paylaşılır), Birdie'nin feint'leri (cam zaten aldatmanın yeri),
Birdie'nin tek rakipli tanıtım düzeni (padelde iki çift var).

Ortak sınırlar: yeni parça ana daldan ağır olamaz; ışık patlaması vuruş animasyonunu örtmez; üst üste binen gösterge yok; süreli
teklif ve kaçınca kaybolan ödül yok; oyuncuya verilen yardım açıkça söylenir; hareketi azalt her parçada karşılığını bulur.

## 5a: temas anı

Bulgu (ana dal, r74): oyuncunun vuruşunda poz tek karede temas karesine atlıyor; vole karesinde "Vole / İyi" yazısı ve 8 ışınlı
altın patlama tam raketin üstünde; geç vuruşta raket topun 1,1 m (en kötü 1,8 m) önünde kalıyor.

Değişen (`Core/VurusHis.cs`, tek saat `TemasAni`; Core maçı değişmedi):
1. Raket uzaktaysa 17–50 ms içinde topa girer; ses (bir kare önce), titreşim ve halka raketin vardığı karede.
2. Tutuş: zayıf 0, temiz 20 ms, mükemmel 45 ms, mükemmel smaç 95 ms. Çıkışta yavaş açılma kalktı; top tam hızla çıkar.
3. Üç sınıf: zayıf (kısık, pes, yumuşak titreşim, küçük halka) · temiz · mükemmel (çan, altın halka, üç kısa yön çizgisi, kalın iz,
   ilk sekmede yerde altın halka).
4. Temas dönüşü: gövde topa döner (en çok 45°).
5. Vuruş adı ve zamanlama tek satır, oyuncunun ayaklarının altında.

| Ölçü (`core_test -- temas`) | Sonuç |
|---|---|
| Temas karesinde top–temas noktası | 0,0 cm |
| Çizilen topun fizik topuna yetişmesi | en çok 217 ms, hız en çok 1,37 kat |
| Raket–top, geç vuruş (geometrik ızgara) | 1,82 → 1,23 m |

Cihazda denenmedi.

Ekran turunda görülen eski eksik (r74–r84): vuruş halkası, zemin tozu, sekme izi ve cam dalgası çiziliyordu ama seçilmiyordu. Kamera
40 m uzakta, 1 m ekranın ~%7'si; halka 0,5 m'ye açılıp hemen sönüyor, sekme izi 0,2 m kalıyordu. Boylar kameraya göre büyüdü, sönme
yavaşladı. Halkanın içi boştur, vuranı örtmez.

## 5b: maç sonu sahnesi

Kurgu `Core/MacFilm.cs` (saf matematik), oynatma `Game/MacFilmi.cs`, kol pozları `Game/SporcuFilm.cs`.
- Kazan (3,8 sn): son top ağırlaşarak biter → kesme → çift birbirine yürür, raketlerini tokuşturur, kollar havada zıplar → kamera
  kesmeden kart pozuna kayar; çift kartın arkasında kalır.
- Kaybet (3,5 sn): son top → rakip çift sevinir → bizim çift başı önde → kart.
- Dokununca kart gelir. Uygulama arka plana giderse ödül hemen yazılır. Hareketi azalt: kesmeler kalır, yaklaşma ve zıplama yok.
- Sevinç klibi yok (Blender ister): kollar mevcut klibin üstüne iki kemikli IK ile yazılır, bilek en çok 45° döner.

`core_test -- film`: dört ekran oranı, 42 960 kare; çift her karede ekranda, telefonda üst %10 yazıya boş, kamera file düzleminden
en az 1 m uzakta. Ekran turu `film.mp4` üretir. Cihazda denenmedi.

## 5c: menüye ve maça giriş

- Açılış kapanınca kamera filenin üstünden kort boyunca süzülüp oyuncuya iner (1,9 sn), arayüz son üçte birde belirir. Maçtan
  menüye dönüşte kısa hâli (0,85 sn).
- Maça giriş (3,2 sn, dokununca geçer): rakip çift raketlerini tokuşturur, adları ve basamak yazılır → kamera bizim çiftin
  arkasından yükselip oyun kadrajına kesmesiz oturur. Aynı çiftle yeniden oynanıyorsa yalnız yükseliş (1,25 sn).
- Rakip çiftlerin adı var (`Core/Rakipler.cs`, basamak başına üç uydurma çift): kazanınca sıradaki, kaybedince aynı çift gelir.
- Kurulumun takılması lacivert perdenin arkasında kalır (`Game/Perde.cs`). Hareketi azalt: süzülme ve yükseliş yok.

## 5d: sonuç kartı ve rövanş

- Yenilgide tek neden, tek çare: maçta sayılan kayıplardan (file, dışarı, servis, baş üstü, boşluk) en çoğu; üçten azsa yazılmaz.
- Yenilgide ana düğme "Rövanş", altında "Menüye dön". Galibiyette "Devam" ana düğme olarak kalır.
- Aranızdaki skor saklanır (`ps_rakip`, ilerleme kaydından ayrı).
- Kolaylık: aynı çifte üst üste ikinci yenilgiden sonra rakibin becerisi .07, üçüncüden sonra .14 iner (en çok .21), kazanınca kalkar.
  Kartta "Rövanşta rakip biraz daha sakin oynayacak", maça girişte "Rakip bu maçta biraz daha sakin" yazar.

| Ölçü (`core_test -- rakip`, 60 maç, oyuncu .45, rakip .5) | Galibiyet |
|---|---|
| Kolaylık yok | %38 |
| 2 yenilgi sonrası | %53 |
| 3 yenilgi sonrası | %72 |

Aynı koşuda 37 yenilginin 37'sinde bir neden belirgin. Cihazda denenmedi.

## 5e: anında tekrar ve kritik sayı

- Tekrar yalnız oyuncunun kendi kazandığı sayıda: camdan çıkış, x3 / x4, bajada ya da 14+ vuruşluk ralli. Maçta en çok iki; dokununca
  geçer; vuruş anı ağırlaşır. Görünen pozlar kaydedilir, benzetim yeniden koşmaz (`Game/Tekrar.cs`).
- Kritik sayı (altın, maç ve set puanı): sayı bitince zaman ,55 sn ağırlaşır. Altın ve maç puanında servisi oyuncu beklerken elde
  hafif kalp atışı (en çok dört). Hareketi azalt: tekrar ve ağırlaşma yok.
- Tekrar kamerası topun gittiği doğrunun arkasında ve yüksekte durur. İlk hâli (r77) omuz hizasındaydı: ekran vuranın kafasıyla doluyor,
  top göğe bakarken kaçıyordu. `core_test -- tekrar`: top karelerin %97'sinde ekranda, temas çevresinde vuranla birlikte %100.

## 5f: seyirci

- Uzak camın arkasında iki sıra küçük figür; sayısı basamakla artar (mahalle kortunda yok, büyük finalde 28). Yakın camın arkası yalnız
  maç sonu sahnesinde dolar. Sayıda zıplarlar, gerçek alkış kaydı çalar (uzun ralli ve gösterişli sayıda daha uzun).
- Maçta hafif mırıltı; altın, set ve maç puanında kort susar. Kayıtların hepsi CC0 (`tool/ses/README.md`).
- Figürler renk başına tek ağ (en çok 6 çizim + basamak), gölgesiz.

## 5g: servis teması

Ekran turunda (r78) serviste raket kafası temas anında topun 1,27 m uzağındaydı; top bacağın yanından kendi kendine kalkıyordu.
Yalnız görünüm değişti (`Game/SporcuServis.cs`), topun yolu ve vuruş anı aynı:
- klibin temas karesi, raket hâlâ sağ yandayken topun yüksekliğine en çok yaklaştığı ana kayar (klibin ölçülen pozu 0,53 m, top 0,9 m);
- servisçi raketi topa gelecek kadar geride durur, vuruşla öne yürür.

Denenip bırakılan (r87): topun bekleyişte sol avuçta durması. Oyun kamerası arkadan ve yukarıdan baktığı için top başın arkasında
kalıyor, oyuncu serviste topu göremiyordu.

## Gerçek sesler: arama notu (2026-12-28)

Freesound'da gerçek padel raketi arandı. 345759 ("Padel" practice, Refrain, CC0, kapalı salonda Zoom H4n) tek uygun kaynak, ama salon
çok yankılı: 20 vuruşun hiçbiri 200 ms içinde sönmüyor (orta bant düşüşü en çok 4 dB), yakın raket sesi olarak kullanılamaz. 813413 ve
816833 (CC0) kimin çektiğini yazmıyor, 764845 ticari olmayan lisanslı. Temiz kayıt bulunana kadar raket sesi olduğu gibi kalır.
