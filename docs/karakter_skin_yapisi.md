# Karakter skin yapısı

2026-12-11, yasin: "amacımız skin almak olacağı için buna uygun da tasarımı gerçekleştir". Oyuncu karakteri
(`Resources/karakter/oyuncak.fbx`) parçalara bölünmüştür; bir skin tek parçanın ağını ya da rengini değiştirir,
ötekilere dokunmaz. Üretim: `tool/karakter/oyuncak.py` + `oyuncak_toy.py` (baş, yüz, kalınlık), `sac_ayk.py` (saç, bant, ayakkabı).

## Değişmezler

- İskelet: 53 kemik, adlar, sıra ve hiyerarşi sabit (`BS_KEMIK_DOKUM=<json>` ile döküp karşılaştır). Dinlenme konumları
  yalnız bir oran geçişinde değişir: 3. geçiş (2026-12-11, konsept ön/yan ölçüsü; `oyuncak.py` TIPLER['atlet']) baş, gövde ve
  kolu kısalttı, bacağı ve ayağı uzattı; deri tepesi aynı (~1,88 m, model × 1,75). Skin geçişi iskelete dokunmaz. Klipler
  (`oyuncak_clips.json`) ad, sıra ve kare aralığı aynı kalır; `adim` (adım boyu) oranla değişir ve json'dan okunur.
- Temas yüksekliği: poz katmanı (`insan.Iskelet.hedef`) uzun bacakta kalçayı yükseltmesin diye çömelme payı uygular
  (`BS_KOK_RS/_A/_TAVAN`); oran değişince `p_remate`…`low` temas yükseklikleri eskisiyle karşılaştırılır (Core erişimi değişmez).
- Parça adı `oy_<parça>__<parça>` (saç `sac_<biçim>__sac`, ayakkabı `ayk_<model>__ayakkabi`). Unity etiketi `__` sonrası.
- Raket FBX'te değil: `PadelRaket.cs`, hep sağ elde (`hand_r`).

## Parçalar

| Parça | Nesne | Yuva | Unity'de kim boyar | Üçgen (bütçe) |
|---|---|---|---|---|
| Baş derisi (kulak, burun dahil) | `oy_bas__bas` | 1, ten | `SporcuView.TEN` | 1500 (1600) |
| Yüz (göz, kapak, ışık, kaş, ağız) | `oy_yuz__yuz` | 1, atlas `oyuncak_govde.png` | doku | 432 (500) |
| Saç (biçim başına) | `sac_<biçim>__sac` | 1, saç rengi × `oyuncak_sac.png` | `SAC_RENK`, katalog `Slot.Sac` | kisa 1408, ötekiler 538–1617 (1650) |
| Kafa bandı | `oy_bant__bant` | 1 | aksan / katalog `Slot.Aksesuar` | 288 (300) |
| Forma ana | `oy_forma__forma` | 1 | takım rengi, katalog `Slot.Kiyafet` | 680 |
| Forma paneli | `oy_panel__panel` | 1 | `Panel(renk)` | 215 |
| Forma çapraz şeridi | `oy_aksan__aksan` | 1 | aksan (biz limon, rakip kırık beyaz) | 101 (üst toplam 1100) |
| Şort | `oy_sort__sort` | 1 | `SORT` (lacivert) | 1268 |
| Şort yan şeridi | `oy_sortserit__sortserit` | 1 | aksan | 280 (alt toplam 1600) |
| Çorap | `oy_corap__corap` | 1 | `KIRIK` | 548 (600) |
| Bileklik (sağ) | `oy_bilek__bilek` | 1 | lacivert / katalog bileklik | 160 (200) |
| Deri: kol, bacak, boyun, el | `oy_ten__ten` | 1, ten | `SporcuView.TEN` | 2254 (2400) |
| Ayakkabı (model başına çift) | `ayk_<model>__ayakkabi` | 3: saya, panel (yan + topuk), atlas (taban, bağcık, balıksırtı) | `KIRIK`, `SAHA_MAVI`, doku | klasik 2084 (2200) |

Bir oyuncu (seçili tek saç + tek ayakkabı): 11 218 üçgen (sınır 14 000; önceki geçiş 11 272). Raket ayrı (`PadelRaket`).

3. geçişte (2026-12-11) ağı yeniden kurulanlar, hepsi `oyuncak_toy.py`: varsayılan saç `sac_kisa` (yeni başa doğrudan kurulur,
9 iri yassı topak + kulak önü favori), kafa bandı (`bant_kur`, yeni başın yüzeyine oturur; öteki saçlar `bant_ez` ile altında
ezilir, afro ve pompadur bantsız: `oyuncak_clips.json` `sac[].bant`), sütun bacak (`sutun_bacak`), ayakkabı profili (`ayk_profil`).
Ten `#F4B183` (oyuncak.py `TEN` = `SporcuView.TEN`). Parça adları ve malzeme yuvaları değişmedi.

Renk ataması `SporcuView.Kur` içinde, `Build` anında bir kez (kare başı tahsisat yok). Giyilen eşya `Ilerleme` kataloğundan
`GameRoot.OyuncuKur` → `SporcuView.Gorunum`; menüde deneme `UI/Sahne.cs` aynı yoldan geçer. Rakipler mercan forma, kırık beyaz aksan.

## Kurallar (yeni skin)

1. **Yalnız renk:** katalogda yeni öğe (`Ilerleme.KATALOG`), renk `#rrggbb`; `SporcuView`'da parçanın malzemesine bağla.
   Yeni boyanabilir parça gerekiyorsa önce bu tabloya satır ekle.
2. **Yeni ağ (saç, ayakkabı, aksesuar):** ayrı nesne, aynı ad kalıbı, yalnız `head`/`neck_01`/`spine_03` (saç) ya da
   `foot`/`ball`/`calf` (ayakkabı) ağırlıkları. Seçilmeyen biçim gizlenir (`goster`), hepsi FBX'te durur.
3. **Giysi değişimi:** giysiler deri ağının kendi yüzeyidir (altında gizli ten yok), bu yüzden üst/alt/çorap değişiminde
   içten ten çıkmaz. Yeni giysi ağı kuran skin, değiştirdiği parçayı gizler; daha kısa kollu/paçalı bir giysi gelirse
   açılan bölge için `oy_ten` ağına deri eklenir (ağırlıklar aynı kemiklerden).
4. **Pay:** saç ve bant yeni baş derisinin en az 7,5 mm (tasarım ölçüsü; `BS_TOY_SACPAY`) dışında; yeni saç biçimi
   `oyuncak_toy.ite` ile denetlenir. Göz/kaş/ağız diskleri deriden 2–11 mm (`H` oranı) dışarıda, tek yüzlü.
5. **Bütçe:** parça bütçesini aşan skin, aynı turda başka parçadan düşmeden girmez; toplam 14 000.
6. **Doğrulama:** `BS_PADEL=1 BS_MODEL=oyuncak python3 -I karakter.py -- <çıktı> konsept` (ön, yan, çapraz, arka, yüz, smaç,
   diz, hazır duruş), sonra tam FBX (`unity_fbx.py`, ~70 dk) ve iskelet/klip karşılaştırması.
