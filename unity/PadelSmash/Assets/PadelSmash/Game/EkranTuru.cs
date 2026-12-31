// CI ekran turu (Birdie EkranTuru kalıbı, 2026-12-08): yalnız `-bsekran <klasör>` argümanıyla açılır, mağaza yapısında
// hiç çalışmaz. Bulutta Unity Editor ve cihaz yok; bu tur oyunu Linux oyuncusunda (xvfb, yazılım GL) koşturur, bot maçından
// kareler çeker ve rapor.txt'ye ölçüm yazar. Game katmanının gerçek Unity'de çalıştığının tek kanıtı budur.
// Kareler: ilk kare, servis, ralli boyunca aralıklı kareler, ilk cam teması, ilk sayı yazısı, tablet ve küçük telefon oranı.
// Ölçüm: kare süresi (yazılım GL olduğu için yalnız göreli), kare başı bellek tahsisatı, günlüğe düşen hata sayısı.
// 2026-12-10 menü (yön C): bot maçından önce 40–42 menü kareleri (sabit ilerleme, PlayerPrefs'e yazılmaz), maç bölümünden
// sonra 43 maç sonu kartı, en sonda küçük telefonda 44–45 menü; rapora "menu uss_kural <n> font <ad|YOK> yazi_tasma <n>"
// satırı: ilk gerçek render stilin ve yazı tipinin yüklenip yüklenmediğini ve yazı taşmasını söyler. Bot maçı kareleri eski
// görünümle (varsayılan ilerleme) çekilir ki önceki koşularla kıyaslanabilsin.
// 2026-12-10 göstergeler (yasin "top perspektifi", "tam ne zaman vurmalıyım"): bot maçından itibaren GameRoot.GostergeHep açık
// (insanBot'ta oyuncu slotunu da YZ oynar; vuruş halkası ve hale yine çizilsin). Kareler: 50_top_isaret (rakip topu havada,
// iniş halkası + yükseklik çubuğu), 51_vurus_halkasi (oyuncunun planlanan temasına ≤ .15 oyun sn: halka hedefe oturmak üzere).
// Rapor: "gosterge inis <n> halka <n> tik <n>" (40 sn maçta her birinin kaç plan/vuruşta göründüğü).
// 2026-12-11 menü sahnesi (yasin "menüler hiç profesyonel değil"): menü kareleri artık gerçek sahnenin (oyuncunun karakteri,
// portre kamerası) üstünde cam paneller; 46_menu_kariyer (kariyer haritası katmanı) ve 47_menu_tablet (768x1024) eklendi. Yazı taşma
// taraması yeni ekranları da kapsar (kariyer katmanı ve maç sonu alt sayfası kökün içinde). Rapor satırının sonuna menü kamerasının
// durumu ("sahne kamera menu fov … poz …") eklenir: kadrajın çözüldüğünü ve maç kamerasından ayrıldığını gösterir.
// 2026-12-11 uygulamalı öğretici: gecikme ölçümünden sonra OgreticiTur (60_ogretici_1, 61_ogretici_vurus, "ogretici adim <n> bitti <0|1>").
// 2026-12-12 raket–top (tur-2 B1, yasin "raket topa değsin"): her vuruşun ilk görünüm karesinde raket kafasının merkezi ile topun
// Core vuruş anındaki yeri arasındaki uzaklık (SporcuView.TemasKaydet). Rapor: bot maçından sonra "temas_mesafe ort <m> p90 <m> n <k>"
// (dört YZ), gecikme ve öğretici turundan sonra "temas_mesafe_oyuncu ..." (insan vuruşları) ve "temas_mesafe_yz ...". Hedef p90 < 0,35 m.
// Ölçüm vuruştan sonraki ilk karededir (klip temas karesinin en çok bir kare ötesi); core_test dinamik aynı ölçünün tablo tahminini verir.
// 2026-12-12 video (yasin cihazda: "top hâlâ havada uçuyor/süzülüyor gibi"): Core sayıları fiziğe uygun, sorun sunumda olmalı; ama
// yazılım GL ~8 fps verdiği için kareler ve duvar saatiyle oynatma hareketi telefondaki gibi göstermez. En sonda VideoBolumu: her kare
// tam 1/60 sn oyun zamanı (Time.captureFramerate + Kit.cs Zaman), insan maçı sentetik parmakla (gerçek Isle yolu: ağır çekim penceresi,
// temas beklemesi, göstergeler cihazdaki gibi), 840 kare JPG + top.csv. CI 60 fps (video.mp4) ve 30 fps (video_yavas.mp4) kodlar.
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public class EkranTuru : MonoBehaviour
    {
        public GameRoot root; string dir; readonly StringBuilder rap = new StringBuilder(); int hata, tasma;
        // Sabit tur ilerlemesi: Sv 7, 1250 jeton, 5 yetenek puanı, Kulüp turnuvası 2/3; sahip: at kuyruğu, mercan forma, beyaz bant.
        const string TUR_IL = "PI1|7|40|1250|5|30|18|1|1|2|0|2,3,1,2,1|3,5,1,3|0,0,0,0";   // giyili 0,0,0,0: tur kareleri varsayılan (konsept) görünümü göstersin

        public static string Dizin()
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-bsekran") return a[i + 1];
            return null;
        }

        void OnEnable() { Application.logMessageReceived += Gunluk; }
        void OnDisable() { Application.logMessageReceived -= Gunluk; }
        void Gunluk(string msg, string iz, LogType tip)
        {
            if (tip != LogType.Exception && tip != LogType.Error && tip != LogType.Assert) return;
            hata++; if (hata <= 10) rap.AppendLine("HATA " + tip + ": " + msg + " | " + (iz ?? "").Replace('\n', ' '));
        }

        IEnumerator Start()
        {
            dir = Dizin(); Directory.CreateDirectory(dir); int w0 = Screen.width, h0 = Screen.height;   // telefon boyu (video bölümü buna döner)
            rap.AppendLine("EkranTuru padel " + Application.unityVersion + " " + Screen.width + "x" + Screen.height + " " + SystemInfo.graphicsDeviceName);
            Debug.Log("EkranTuru başladı: " + dir);
            // Açılış: iki lamba yanmışken bir kare, sonra bitmesini bekle (15 sn'de bitmezse rapora düşer).
            float ab = Time.unscaledTime; bool ac = false;
            while (root.AcilisAcik && Time.unscaledTime - ab < 15) { if (!ac && root.AcilisLamba >= 2) { ac = true; yield return Cek("0a_acilis"); } yield return null; }
            rap.AppendLine("acilis sure_sn " + (Time.unscaledTime - ab).ToString("0.0") + (root.AcilisAcik ? " BITMEDI" : "") + (ac ? "" : " kare_yok"));
            // Menü: Oyna, Karakter (Kıyafet, satın alınabilir "Limon" seçili), Yetenekler (Servis, yükseltilebilir).
            root.TurIlerleme(Ilerleme.Yukle(TUR_IL)); root.MenuAc(0);
            yield return Bekle(12); yield return MenuCek("40_menu_oyna");
            if (root.Menu != null)
            {
                root.Menu.TurSec(Slot.Kiyafet, 3); root.Menu.SayfaAc(1, false); yield return Bekle(12); yield return MenuCek("41_menu_karakter");
                root.Menu.TurYetenek(0); root.Menu.SayfaAc(2, false); yield return Bekle(12); yield return MenuCek("42_menu_yetenek");
                // 2026-12-11 kariyer haritası (fikir 10): Oyna'nın kariyer kartından açılan katman, hareketsiz açılır
                root.Menu.SayfaAc(0, false); root.Menu.TurKariyer(true); yield return Bekle(12); yield return MenuCek("46_menu_kariyer");
                root.Menu.TurKariyer(false);
                // 2026-12-13 tur 3: Bugün (hediye 2. gün hazır, bir görev bitmiş alınmamış, biri yarıda) ve Seviye yolu
                var gl = new Gunluk(); gl.HediyeAl(new Ilerleme(), root.Gun - 3);   // 2026-12-31: üç gün sonra dönen oyuncu, üç hediye bekliyor
                var oz = new MacOzet { bandeja = 4, vibora = 2, smac = 3, kazanan = 5, voleKazanan = 2, duvarCikisi = 1, tamOrta = 6, enUzunRalli = 9 }; oz.Bitti(true);
                gl.MacEkle(oz, root.Gun - 1); gl.MacEkle(oz, root.Gun - 1);   // 2026-12-31: dünün bitmiş, alınmamış görevleri "Bekleyen ödül" satırında
                gl.MacEkle(oz, root.Gun); root.TurGunluk(gl);
                root.Menu.TurKatman(1); yield return Bekle(12); yield return MenuCek("48_menu_bugun");
                root.Menu.TurKatman(2); yield return Bekle(12); yield return MenuCek("49_menu_seviye");
                root.Menu.TurKatman(-1); root.TurGunluk(new Gunluk());
                // 2026-12-13 tur 3: Market (Gece kulübü seti denemede) ve Karakter'de ayakkabı yuvası (Limon seçili, deneme)
                root.Menu.TurSet(0); root.Menu.SayfaAc(3, false); yield return Bekle(12); yield return MenuCek("50_menu_market");
                root.Menu.TurSec(Slot.Ayakkabi, 3); root.Menu.SayfaAc(1, false); yield return Bekle(12); yield return MenuCek("51_menu_ayakkabi");
                // 2026-12-26 tasarım şartnamesi: Ayarlar katmanı, Vuruş rehberi ve telefonun yazı boyu ×2 iken ana sayfalar
                root.Menu.SayfaAc(0, false); root.Menu.TurKatman(4); yield return Bekle(12); yield return MenuCek("52_menu_ayarlar");
                root.Menu.TurKatman(3); yield return Bekle(12); yield return MenuCek("53_menu_rehber"); root.Menu.TurKatman(-1);
                Ayar.TurYazi(2f); root.Menu.AyarYenile();
                root.Menu.SayfaAc(0, false); yield return Bekle(16); yield return MenuCek("54_x2_oyna");
                root.Menu.TurSec(Slot.Kiyafet, 3); root.Menu.SayfaAc(1, false); yield return Bekle(16); yield return MenuCek("55_x2_karakter");
                root.Menu.SayfaAc(2, false); yield return Bekle(16); yield return MenuCek("56_x2_yetenek");
                root.Menu.TurSet(0); root.Menu.SayfaAc(3, false); yield return Bekle(16); yield return MenuCek("57_x2_market");
                root.Menu.SayfaAc(0, false); root.TurGunluk(gl); root.Menu.TurKatman(1); yield return Bekle(16); yield return MenuCek("58_x2_bugun");
                root.Menu.TurKatman(4); yield return Bekle(16); yield return MenuCek("59_x2_ayarlar");
                root.Menu.TurKatman(-1); root.TurGunluk(new Gunluk()); Ayar.TurYazi(0); root.Menu.AyarYenile();
                root.Menu.TurSec(Slot.Kiyafet, 3); root.Menu.SayfaAc(0, false); yield return Bekle(12);
            }
            root.TurIlerleme(Ilerleme.Yukle(null));   // bot maçı varsayılan görünümle
            // Sabit tohumlu bot maçı: dört sporcuyu da yapay zekâ oynatır, kareler koşudan koşuya karşılaştırılabilir.
            root.GostergeHep = true;
            root.YeniMac(new MacAyar { tohum = 20261208, insanBot = true });
            if (root.Gosterge != null) root.Gosterge.SayacSifirla();
            SporcuView.TemasSifirla();
            for (int i = 0; i < 10; i++) yield return null;
            for (int i = 0; i < 4; i++) rap.AppendLine("sporcu " + i + " " + root.SporcuTani(i));
            yield return Cek("00_ilk_kare");
            var mac = root.Mac; var gos = root.Gosterge; bool isaretCekildi = false, halkaCekildi = false;
            bool camCekildi = false, sayiCekildi = false, servisCekildi = false; int ralliNo = 0; float sonKare = -10, bas = Time.unscaledTime;
            int kare = 0; float dtTop = 0, dtMax = 0; long bellek0 = System.GC.GetTotalMemory(false), tahsis = 0; int cop0 = System.GC.CollectionCount(0);
            // 40 sn gerçek zaman: ralli kareleri 3 sn arayla; olay kareleri ilk görüldükleri anda.
            while (Time.unscaledTime - bas < 40)
            {
                bool cam = false, sayi = false, vurus = false;
                // Olay kuyruğu GameRoot.Update'te boşaltılır; bu yüzden durum alanlarından okunur.
                if (mac.faz == Faz.Ralli && mac.kural.duvarSonrasi) cam = true;
                if (mac.faz == Faz.Ara) sayi = true;
                if (mac.faz == Faz.Ralli && mac.ralliVurus == 1) vurus = true;
                if (vurus && !servisCekildi) { servisCekildi = true; yield return Cek("01_servis"); }
                else if (cam && !camCekildi) { camCekildi = true; yield return Cek("02_cam_sonrasi"); }
                else if (sayi && !sayiCekildi) { sayiCekildi = true; yield return Cek("03_sayi"); }
                else if (!isaretCekildi && gos != null && gos.InisGorunur && mac.top.z > 1.2f) { isaretCekildi = true; yield return Cek("50_top_isaret"); }
                else if (!halkaCekildi && gos != null && gos.HalkaGorunur && mac.IdealKalan > 0 && mac.IdealKalan <= .15f) { halkaCekildi = true; yield return Cek("51_vurus_halkasi"); }
                else if (mac.faz == Faz.Ralli && Time.unscaledTime - sonKare > 3 && ralliNo < 8) { sonKare = Time.unscaledTime; yield return Cek("ralli_" + (ralliNo++).ToString("00")); }
                else yield return null;
                float dt = Time.unscaledDeltaTime; kare++; dtTop += dt; if (dt > dtMax && kare > 5) dtMax = dt;
                long b = System.GC.GetTotalMemory(false); if (b > bellek0) tahsis += b - bellek0; bellek0 = b;
            }
            rap.AppendLine("perf kare " + kare + " ort_ms " + (dtTop / Mathf.Max(1, kare) * 1000).ToString("0.0") + " en_uzun_ms " + (dtMax * 1000).ToString("0.0")
                + " tahsis_bayt_kare " + (tahsis / Mathf.Max(1, kare)) + " cop_toplama " + (System.GC.CollectionCount(0) - cop0) + " (kare çekimi dahil; yazılım GL, yalnız göreli)");
            for (int i = 0; i < 4; i++) rap.AppendLine("ayak " + i + " " + root.AyakTani(i));
            rap.AppendLine("kamera " + root.KameraTani());
            if (gos != null) rap.AppendLine("gosterge inis " + gos.InisSayi + " halka " + gos.HalkaSayi + " tik " + gos.TikSayi + (isaretCekildi ? "" : " kare50_yok") + (halkaCekildi ? "" : " kare51_yok"));
            rap.AppendLine("temas_mesafe " + SporcuView.TemasTani());
            rap.AppendLine("mac sayi " + mac.sayiNo + " vurus " + mac.toplamVurus + " skor_oyun " + mac.skor.SetOyunu(0) + "-" + mac.skor.SetOyunu(1));
            // Maç sonu kartı: tur ilerlemesine bir galibiyet (günün ilki, basamak atlar); kart yalnız gösterilir, kayıt yok.
            // 2026-12-13: kart maç özetiyle görünsün diye sabit özet + bir rekor + 3 maçlık seri (yalnız tur karesi; gerçek maçta GameRoot.MacSonu).
            { var il2 = Ilerleme.Yukle(TUR_IL); var od = il2.MacBitti(true, 20000); od.ozVurus = 38; od.ozKazanan = 7; od.ozTamOrta = 12; od.ozRalli = 14; od.ozSeri = 4; od.ozBandeja = 3; od.ozVibora = 1; od.ozSmac = 2; od.rekorRalli = true; od.galibiyetSerisi = 3; root.TurIlerleme(il2); root.SonucGoster(od); }
            yield return Bekle(12); yield return MenuCek("43_mac_sonu");
            root.TurIlerleme(Ilerleme.Yukle(null));
            // r20: 40 sn'lik maçta (yazılım GL, 7 vuruş) top hiç 0 numaralı sporcuya planlanmadı, zaman halkası görülemedi.
            // Halka görünene kadar başka tohumlarla kısa maçlar denenir (en çok 60 sn); kare ve sayaç rapora düşer.
            if (!halkaCekildi && gos != null)
            {
                float hb = Time.unscaledTime; uint th = 777;
                while (!halkaCekildi && Time.unscaledTime - hb < 60)
                {
                    root.YeniMac(new MacAyar { tohum = th++, insanBot = true }); float mb = Time.unscaledTime;
                    while (!halkaCekildi && Time.unscaledTime - mb < 15)
                    {
                        if (gos.HalkaGorunur && root.Mac.IdealKalan <= .6f /* r21: yazılım GL'de kare 130 ms, dar aralık hiç denk gelmedi */) { halkaCekildi = true; yield return Cek("51_vurus_halkasi"); }
                        else yield return null;
                    }
                }
                rap.AppendLine("gosterge_ek halka " + gos.HalkaSayi + " tik " + gos.TikSayi + (halkaCekildi ? "" : " kare51_yok"));
            }
            // Kamera eğimi adayları ve kort temaları (2026-12-10): ralli ortasından aynı tohumla kareler; seçim yasin'in.
            float[] egim = { 54f, 46f, 38f };
            for (int e = 0; e < egim.Length; e++) { root.EgimKur(egim[e]); yield return RalliKare("20_egim_" + egim[e].ToString("0")); }
            root.EgimKur(54f);
            for (int t = 0; t < Tema.Sayi; t++) { root.TurSeyirci(t + 2); root.TemaKur(t); yield return RalliKare("30_tema_" + t); rap.AppendLine("tema " + t + " " + Tema.Ad(t)); }
            root.TurSeyirci(-1); root.TemaKur(0);
            SporcuView.TemasSifirla();
            yield return GecikmeOlc();
            yield return OgreticiTur();
            rap.AppendLine("temas_mesafe_oyuncu " + SporcuView.TemasTani(true));
            rap.AppendLine("temas_mesafe_yz " + SporcuView.TemasTani(false));
            rap.Append(SporcuView.TemasAyrinti());
            // Başka oranlar: tablet (3:4) ve küçük telefon (9:16). Kadraj ekran oranına göre yeniden çözülür.
            yield return Boyut(768, 1024, "10_tablet");
            yield return Boyut(320, 568, "11_kucuk_telefon");
            // Küçük telefonda menü (uzun Türkçe satırlar taşmasın): Oyna ve Karakter.
            root.TurIlerleme(Ilerleme.Yukle(TUR_IL)); root.MenuAc(0); yield return Bekle(12); yield return MenuCek("44_menu_kucuk_oyna");
            if (root.Menu != null) { root.Menu.TurSec(Slot.Kiyafet, 3); root.Menu.SayfaAc(1, false); yield return Bekle(12); yield return MenuCek("45_menu_kucuk_karakter"); root.Menu.TurSet(0); root.Menu.SayfaAc(3, false); yield return Bekle(12); yield return MenuCek("45b_menu_kucuk_market"); root.Menu.SayfaAc(0, false); root.Menu.TurKatman(4); yield return Bekle(12); yield return MenuCek("45c_menu_kucuk_ayarlar"); root.Menu.TurKatman(-1); }
            // 2026-12-11 tablet (768x1024): menü yüksekliğe göre ölçeklenir, içerik ortalı sütunda, sahne kadrajı oranla çözülür.
            Screen.SetResolution(768, 1024, FullScreenMode.Windowed); yield return Bekle(8);
            root.MenuAc(0); yield return Bekle(12); yield return MenuCek("47_menu_tablet");
            rap.AppendLine("menu " + (root.Menu != null ? root.Menu.Tani() : "YOK") + " yazi_tasma " + tasma + " sahne " + root.KameraTani());
            yield return FilmBolumu(w0, h0);
            yield return VideoBolumu(w0, h0);
            rap.AppendLine("hata_sayisi " + hata);
            File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString());
            Debug.Log("EkranTuru bitti, hata " + hata);
            Application.Quit(0);
        }

        // Kaydırma gecikmesi (2026-12-11, yasin "swipe hareketlerimin birebir anında gecikme olmadan"): insan maçında sentetik
        // parmak (GameRoot.TurParmak, gerçek dokunuşla aynı Isle yolu) topun ekrandaki yerinden yukarı ~1,5 px/ms (640 px ölçeği)
        // kaydırır. Çift denemeler planlanan temasın tam orta aralığında (anında vuruş), tek denemeler erişimden hemen önce
        // (tampon). Rapor: "gecikme kare <dokunuş→Vurus> komit <dokunuş→Core> temas <Core→Vurus> tampon <0|1> ms <dokunuş→Core>".
        // Yazılım GL'de kare ~100+ ms: kare sayısı anlamlı, ms yalnız göreli. Cihazda ölçülmedi.
        IEnumerator GecikmeOlc()
        {
            root.YeniMac(new MacAyar { tohum = 31337, yardim = Yardim.Yardimli });
            int olcN = 0; float bas = Time.unscaledTime;
            while (olcN < 4 && Time.unscaledTime - bas < 90)
            {
                var m = root.Mac;
                if (m.faz == Faz.Bitti) { root.YeniMac(new MacAyar { tohum = 31338 + (uint)olcN, yardim = Yardim.Yardimli }); yield return null; continue; }
                if (m.faz == Faz.ServisBekle && m.servisci == 0 && m.araT <= 0) m.KaydirServis(0, -160, 1f);
                float erisKalan = m.planErisBas - m.saat;
                bool an = m.InsanAlici && (olcN % 2 == 0 ? m.saat >= m.planTamBas && m.saat <= m.planT : erisKalan <= .08f && erisKalan > .02f);
                if (!an) { yield return null; continue; }
                int olc0 = root.TaniOlcum, tp0 = root.TaniTamponlu;
                Vector2 p = root.TopEkran(); float olcek = Screen.height / 640f;
                root.TurParmak(p, true); yield return null;
                for (int f = 0; f < 8; f++) { p.y += 1.5f * Time.unscaledDeltaTime * 1000f * olcek; root.TurParmak(p, true); yield return null; }
                root.TurParmak(p, false); yield return null; root.TurParmakBitir();
                for (int f = 0; f < 30 && root.TaniOlcum == olc0; f++) yield return null;
                bool vurdu = root.TaniOlcum > olc0;
                rap.AppendLine("gecikme kare " + (vurdu ? (root.TaniKomitKare + root.TaniTemasKare).ToString() : "vurmadi") + " komit " + root.TaniKomitKare + " temas " + (vurdu ? root.TaniTemasKare.ToString() : "-")
                    + " tampon " + (root.TaniTamponlu > tp0 ? 1 : 0) + " ms " + root.TaniKomitMs.ToString("0") + " deneme " + (olcN % 2 == 0 ? "zamaninda" : "erken"));
                olcN++;
                float w = Time.unscaledTime; while (root.Mac.InsanAlici && Time.unscaledTime - w < 3) yield return null;
            }
            rap.AppendLine("gecikme_ozet " + root.GecikmeTani() + " ses_arabellek " + Sfx.ArabellekTani + (olcN < 4 ? " eksik " + olcN + "/4" : ""));
        }

        // Uygulamalı öğretici (2026-12-11, Game/Ogretici.cs): OgreticiTekrar ile açılır (tur PlayerPrefs'e yazmaz; OgreticiBitir de
        // Tur'da yazmaz). Sentetik parmak (TurParmak, gerçek Isle yolu) her adımın öğrettiği kaydırmayı halka hedefe otururken yapar:
        // 1 orta hızda yukarı, 2 yavaş yukarı, 3 yay (yukarı sonra sağa), 4 hızlı yukarı. Kareler: 60_ogretici_1 (talimat + halka,
        // vuruştan önce), 61_ogretici_vurus (vuruş adı). Rapor: her adım için "ogretici adim <n> bitti <0|1>". Yazılım GL'de kare
        // ~100+ ms: parmak geç kalabilir; öğretici 3 beslemede kendiliğinden geçer, tur takılmaz (en çok 120 sn, sonra Geç).
        IEnumerator OgreticiTur()
        {
            root.OgreticiTekrar();
            float bas = Time.unscaledTime; bool kare1 = false, kare2 = false; int sonAdim = -1, parmakNo = -1;
            while (root.OgreticiAcik && root.OgreticiDurum != GameRoot.OgrDurum.Bitis && Time.unscaledTime - bas < 120)
            {
                var m = root.Mac;
                if (root.OgrSonAdim != sonAdim) { sonAdim = root.OgrSonAdim; rap.AppendLine("ogretici adim " + (sonAdim + 1) + " bitti " + (root.OgrSonBasari ? 1 : 0)); }
                if (root.OgreticiDurum == GameRoot.OgrDurum.Ucus && root.OgrVurdu && !kare2) { kare2 = true; yield return Bekle(2); yield return Cek("61_ogretici_vurus"); tasma += root.OgrYaziTasma("61_ogretici_vurus", rap); continue; }
                bool an = root.OgreticiDurum == GameRoot.OgrDurum.Ucus && !root.OgrVurdu && m.InsanAlici && m.saat >= m.planT - .12f;
                if (!kare1 && root.OgreticiDurum == GameRoot.OgrDurum.Ucus && m.InsanAlici && m.IdealKalan <= .6f) { kare1 = true; yield return Cek("60_ogretici_1"); tasma += root.OgrYaziTasma("60_ogretici_1", rap); continue; }
                if (!an || parmakNo == m.planNo) { yield return null; continue; }
                parmakNo = m.planNo;   // besleme başına bir kaydırma
                int adim = root.OgrAdim; float hiz = adim == 1 ? .5f : adim == 3 ? 2.4f : 1.4f, olcek = Screen.height / 640f;
                Vector2 p = root.TopEkran(); root.TurParmak(p, true); yield return null;
                for (int f = 0; f < 10 && !root.OgrVurdu; f++)
                {
                    // yay: kare başı sabit 20 px (640 ölçeği) önce yukarı, sonra sağa; eşik (70 px) bükülmeden önce geçilmesin ki kavis okunsun
                    float d = adim == 2 ? 20f * olcek : hiz * Time.unscaledDeltaTime * 1000f * olcek;
                    if (adim == 2 && f >= 3) { if (f >= 6) break; p.x += d; } else p.y += d;
                    root.TurParmak(p, true); yield return null;
                }
                root.TurParmak(p, false); yield return null; root.TurParmakBitir();
            }
            if (root.OgrSonAdim != sonAdim) rap.AppendLine("ogretici adim " + (root.OgrSonAdim + 1) + " bitti " + (root.OgrSonBasari ? 1 : 0));
            rap.AppendLine("ogretici durum " + root.OgreticiDurum + " sure_sn " + (Time.unscaledTime - bas).ToString("0.0") + (kare1 ? "" : " kare60_yok") + (kare2 ? "" : " kare61_yok"));
            root.OgreticiBitir();   // "Maça başla" (ya da 120 sn'de Geç): kariyer maçı açılır; turda kayıt yok
            yield return Bekle(4);
        }

        // ---- Video kaydı (2026-12-12) ----
        // Neden sabit adım: duvar saatiyle kaydedilen 8 fps görüntü topun uçuşunu ne hızlı ne yavaş, yalnız kesik gösterir; "süzülme"
        // yargısı için kare başı oyun zamanı telefondakiyle aynı olmalı. Time.captureFramerate = 60 ölçekli zamanı (TrailRenderer,
        // Animation iç saati) sabitler; oyunun okuduğu ölçeksiz zaman ve kaydırma damgası Zaman.SabitKur ile sabitlenir (Kit.cs notu).
        // Oyuncu insan yolundan oynar (insanBot değil): Girdi → Isle → Komit/tampon, Core ağır çekim penceresi ve temas beklemesi
        // açık, yardım varsayılan (Yardımlı), kamera 46°, tema 0, HUD ve göstergeler oyundaki gibi (GostergeHep kapalı). Parmak:
        // planlanan temasın tam orta aralığına göre başlar; baş üstü top hızlı (smaç), rakip filedeyse ya da her üçüncüde yavaş
        // (lob), arada orta/hızlı, yönü sağa-sola sırayla. Servis yarım sn hazır bekledikten sonra orta hızda yukarı kaydırma.
        // Tohum sabit: aynı yapı aynı videoyu verir (kare adımı gerçek zamandan bağımsız). Sınırlar: 840 kare, 240 sn duvar; bölüm
        // kendi coroutine'inde koşar, 20 sn ilerlemezse ya da sınır aşılırsa kesilir ve tur devam eder. Önce ara rapor yazılır ki
        // bölüm kırılsa da rapor.txt kalsın. PlayerPrefs'e yazılmaz (GameRoot.Kaydet Tur'da susar).
        const int VD_FPS = 60, VD_KARE = 840; const float VD_DUVAR = 240f;
        int vdKare; bool vdBitti, vdAcik; string vdDurum = "kurulum"; Texture2D vdTex; StringBuilder vdCsv, vdOlay = new StringBuilder(64);
        bool vdGosterge0; int vdSonVuran = -1; string vdSonVurus = "-";
        int vdVurus, vdOyuncuVurus, vdGlobo, vdSmac, vdArkaCam, vdCam, vdFileOnu, vdSayi, vdServis;
        static readonly CultureInfo IC = CultureInfo.InvariantCulture;

        // Sahne filmi (tur 5b): maç sonu sahnesi galibiyet ve yenilgide, 30 fps sabit adımla, karta oturana kadar. Kareler
        // <klasör>/film/f_0000.jpg; CI film.mp4 kodlar. Ödül ve kayıt tur ilerlemesine gider (Kaydet Tur'da susar), sonra sıfırlanır.
        const int FILM_FPS = 30, FILM_KART = 45;
        static void FilmKare(Texture2D tex, string fd, int no)
        {
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); tex.Apply(false);
            File.WriteAllBytes(Path.Combine(fd, "f_" + no.ToString("0000") + ".jpg"), tex.EncodeToJPG(85));
        }
        IEnumerator FilmBolumu(int w0, int h0)
        {
            if (Screen.width != w0 || Screen.height != h0) { Screen.SetResolution(w0, h0, FullScreenMode.Windowed); yield return Bekle(8); }
            string fd = Path.Combine(dir, "film"); Directory.CreateDirectory(fd); int no = 0; float bas = Time.realtimeSinceStartup;
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            Time.captureFramerate = FILM_FPS; Zaman.SabitKur(1f / FILM_FPS);
            // tur 5c: menüye giriş, sonra maça giriş (tanıtım + yükseliş) ve servise kadar yarım saniye
            root.TurIlerleme(Ilerleme.Yukle(TUR_IL)); root.TemaKur(0); root.EgimKur(46f); root.MenuAc(0); yield return Bekle(12);
            root.MenuGirisiKur();
            for (int i = 0; i < 75; i++) { yield return new WaitForEndOfFrame(); FilmKare(tex, fd, no++); }
            root.YeniMac(new MacAyar { tohum = 4240u }); root.TurGiris();
            for (int i = 0, son = 0; i < 180 && son < 20; i++) { yield return new WaitForEndOfFrame(); FilmKare(tex, fd, no++); if (!root.FilmAcik) son++; }
            rap.AppendLine("film giris kare " + no);
            // tur 5e: tekrar (ralliden son saniyeler), perdeyle girip çıkışı dahil
            root.YeniMac(new MacAyar { tohum = 4241u, insanBot = true }); for (int i = 0; i < 40 * FILM_FPS && !(root.Mac.faz == Faz.Ralli && root.Mac.ralliVurus >= 4 && root.Mac.SonVuran == 0 && root.Mac.s[0].sw > 0 && root.Mac.s[0].sw < .1f); i++) yield return null;
            for (int i = 0; i < 15; i++) yield return null;   // vuruştan sonra topun gidişi de kaydolsun
            root.TurTekrar(.8f); for (int i = 0, son = 0; i < 180 && son < 15; i++) { yield return new WaitForEndOfFrame(); FilmKare(tex, fd, no++); if (!root.TekrarAcik) son++; }
            rap.AppendLine("film tekrar kare " + no);
            for (int k = 0; k < 2; k++)
            {
                root.TurIlerleme(Ilerleme.Yukle(TUR_IL)); root.TemaKur(0); root.EgimKur(46f);
                root.YeniMac(new MacAyar { tohum = 4242u + (uint)k, insanBot = true });
                for (int i = 0; i < 90; i++) yield return null;   // ralli kurulsun
                root.TurSeyirci(k == 0 ? 6 : -1); root.TurFilm(k == 0); int kart = 0; float enUzun = 0;
                while (kart < FILM_KART && Time.realtimeSinceStartup - bas < 260)
                {
                    yield return new WaitForEndOfFrame();
                    FilmKare(tex, fd, no++);
                    enUzun = Mathf.Max(enUzun, Time.unscaledDeltaTime);
                    if (root.Durum == GameRoot.EkranDurum.Sonuc) kart++;
                }
                rap.AppendLine("film " + (k == 0 ? "kazan" : "kaybet") + " kare " + no + " kart " + kart + " son " + root.FilmTani + " en_uzun_ms " + (enUzun * 1000).ToString("0"));
                yield return MenuCek(k == 0 ? "60_film_kart_kazan" : "61_film_kart_kaybet");
            }
            Time.captureFramerate = 0; Zaman.SabitKur(0); Destroy(tex);
            // tur 5d: yenilgi kartı (neden + çare + rakip satırı + kolaylık) telefon ve küçük telefonda; taşma raporlanır
            { var il3 = Ilerleme.Yukle(TUR_IL); var od = il3.MacBitti(false, 20000); od.ozVurus = 31; od.ozKazanan = 4; od.ozTamOrta = 6; od.ozRalli = 11; od.ozSeri = 2; od.kayip = Kayip.File; od.kayipN = 5;
              od.rakipVar = true; od.rakipNo = 19; od.rakipG = 1; od.rakipK = 2; od.kolaylik = true; root.TurIlerleme(il3); root.SonucGoster(od); }
            yield return Bekle(12); yield return MenuCek("62_kart_yenilgi");
            Screen.SetResolution(320, 568, FullScreenMode.Windowed); yield return Bekle(12); yield return MenuCek("63_kart_yenilgi_kucuk");
            Screen.SetResolution(w0, h0, FullScreenMode.Windowed); yield return Bekle(8);
            root.TurIlerleme(Ilerleme.Yukle(null));
        }

        IEnumerator VideoBolumu(int w0, int h0)
        {
            File.WriteAllText(Path.Combine(dir, "rapor.txt"), rap.ToString() + "video BITMEDI (ara rapor)\nhata_sayisi " + hata + "\n");
            vdKare = 0; vdBitti = false; float b0 = Time.realtimeSinceStartup, sonIl = b0; int sonK = -1;
            var co = StartCoroutine(VideoKayit(w0, h0));
            while (!vdBitti)
            {
                float s = Time.realtimeSinceStartup;
                if (vdKare != sonK) { sonK = vdKare; sonIl = s; }
                if (s - sonIl > 20f || s - b0 > VD_DUVAR + 40f) break;
                yield return null;
            }
            if (!vdBitti) { StopCoroutine(co); rap.AppendLine("video KESILDI kare " + vdKare + " asama " + vdDurum); VideoKapat(); }
        }

        IEnumerator VideoKayit(int w0, int h0)
        {
            if (Screen.width != w0 || Screen.height != h0) { Screen.SetResolution(w0, h0, FullScreenMode.Windowed); yield return Bekle(8); }
            vdGosterge0 = root.GostergeHep; root.GostergeHep = false;
            root.TurIlerleme(Ilerleme.Yukle(null)); root.TemaKur(0); root.EgimKur(46f);   // tur egim adaylarından sonra 54'te kalmıştı
            var ayar = new MacAyar { tohum = 20261212 }; root.Ilerleme.Uygula(ayar);   // "Oyna" ile aynı kurulum (varsayılan ilerleme)
            root.YeniMac(ayar); yield return Bekle(4);
            string vd = Path.Combine(dir, "video"); if (Directory.Exists(vd)) Directory.Delete(vd, true); Directory.CreateDirectory(vd);
            vdTex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            vdCsv = new StringBuilder(VD_KARE * 220);
            vdCsv.AppendLine("kare,t_sn,saat,faz,top_x,top_y,top_z,top_hiz,pencereK,his_olcek,son_vuran,son_vurus,oyuncu_x,oyuncu_y,top_px_x,top_px_y,cizilen_x,cizilen_y,cizilen_z,cizilen_px_x,cizilen_px_y,raket_top_m,temas,parmak,olaylar");
            GameRoot.TurOlay = VideoOlay; vdAcik = true;
            // Sabit adım maç kurulduktan hemen sonra: kayıt maçın ilk karesinden (servis hazırlığı) başlar.
            Time.captureFramerate = VD_FPS; Zaman.SabitKur(1f / VD_FPS);
            float bas = Time.realtimeSinceStartup, dtTop = 0, udtTop = 0; vdDurum = "kayit"; int yeniMac = 0;
            while (vdKare < VD_KARE)
            {
                if (Time.realtimeSinceStartup - bas > VD_DUVAR) { rap.AppendLine("video duvar sınırı " + VD_DUVAR + " sn"); break; }
                yield return new WaitForEndOfFrame();
                if (!VideoKareYaz(vd)) break;
                dtTop += Time.deltaTime; udtTop += Time.unscaledDeltaTime; vdKare++;
                if (root.Durum != GameRoot.EkranDurum.Mac || root.Mac.faz == Faz.Bitti)
                {   // maç bittiyse (14 sn'de beklenmez) yeni maçla sürer
                    var a2 = new MacAyar { tohum = 20261213 + (uint)yeniMac++ }; root.Ilerleme.Uygula(a2); root.YeniMac(a2); pDurum = 0; root.TurParmakBitir();
                }
                else ParmakAdim();
            }
            float duvar = Time.realtimeSinceStartup - bas; int n = Mathf.Max(1, vdKare);
            rap.AppendLine("video kare " + vdKare + " sure_sn " + (vdKare / (float)VD_FPS).ToString("0.00", IC) + " duvar_sn " + duvar.ToString("0.0", IC));
            rap.AppendLine("video_saat dt_ort " + (dtTop / n).ToString("0.0000", IC) + " udt_ort " + (udtTop / n).ToString("0.0000", IC) + " zaman_dt " + Zaman.Dt.ToString("0.0000", IC)
                + " duvar_kare_ms " + (duvar / n * 1000).ToString("0", IC) + " (dt/udt captureFramerate etkisi; oyun Zaman.Dt okur)");
            rap.AppendLine("video_icerik vurus " + vdVurus + " oyuncu " + vdOyuncuVurus + " servis " + vdServis + " globo " + vdGlobo + " smac " + vdSmac + " cam " + vdCam + " arka_cam " + vdArkaCam
                + " file_onu " + vdFileOnu + " sayi " + vdSayi + " yeni_mac " + yeniMac + " ekran " + Screen.width + "x" + Screen.height + " piksel_koken sol_alt");
            VideoKapat(); vdBitti = true;
        }

        void VideoKapat()
        {
            if (!vdAcik) return; vdAcik = false;
            Time.captureFramerate = 0; Zaman.SabitKur(0); GameRoot.TurOlay = null; root.TurParmakBitir(); root.GostergeHep = vdGosterge0; pDurum = 0;
            try { if (vdCsv != null) File.WriteAllText(Path.Combine(dir, "video", "top.csv"), vdCsv.ToString()); }
            catch (System.Exception e) { rap.AppendLine("video csv yazılamadı: " + e.GetType().Name); }
            if (vdTex != null) { Destroy(vdTex); vdTex = null; }
            vdCsv = null;
        }

        // Kare sonu: ekran → JPG, durum → CSV satırı. Disk hatası turu bozmaz (rapora düşer, bölüm biter).
        bool VideoKareYaz(string vd)
        {
            var m = root.Mac;
            try
            {
                if (vdTex.width != Screen.width || vdTex.height != Screen.height) vdTex.Reinitialize(Screen.width, Screen.height);
                vdTex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); vdTex.Apply(false);
                File.WriteAllBytes(Path.Combine(vd, "k_" + vdKare.ToString("0000") + ".jpg"), vdTex.EncodeToJPG(80));
            }
            catch (System.Exception e) { rap.AppendLine("video kare yazılamadı (" + vdKare + "): " + e.GetType().Name + " " + e.Message); return false; }
            var t = m.top; Vector3 tp = root.EkranNokta(Kit.W(t.x, t.y, t.z)), cz = root.TopCizilen, cp = root.EkranNokta(cz);
            var c = vdCsv; char v = ',';
            c.Append(vdKare).Append(v).Append(F(vdKare / (float)VD_FPS)).Append(v).Append(F(m.saat)).Append(v).Append(m.faz).Append(v)
             .Append(F(t.x)).Append(v).Append(F(t.y)).Append(v).Append(F(t.z)).Append(v).Append(F(t.Hiz())).Append(v)
             .Append(F(m.pencereK)).Append(v).Append(F(root.HisZamanOlcegi)).Append(v).Append(vdSonVuran).Append(v).Append(vdSonVurus).Append(v)
             .Append(F(m.s[0].x)).Append(v).Append(F(m.s[0].y)).Append(v)
             .Append(F(tp.x, "0.0")).Append(v).Append(F(tp.y, "0.0")).Append(v)
             .Append(F(cz.x)).Append(v).Append(F(cz.z)).Append(v).Append(F(cz.y)).Append(v)   // çizilen: Unity (x, y yukarı, z) → Core (x, y=z, z=y)
             .Append(F(cp.x, "0.0")).Append(v).Append(F(cp.y, "0.0")).Append(v)
             .Append(F(root.RaketTop(cz))).Append(v).Append(root.TemasSaati.Kim < 0 ? '-' : root.TemasSaati.TemasKare ? 'T' : root.TemasSaati.Vardi ? root.TemasSaati.Pay < 1 ? 'c' : '-' : 'g').Append(v)   // tur 5a: g giriş, T temas karesi, c top yetişiyor
             .Append(pDurum == 0 ? "-" : pJest).Append(v).Append(vdOlay.Length > 0 ? vdOlay.ToString() : "-").Append('\n');
            vdOlay.Length = 0;
            return true;
        }
        static string F(float x, string bic = "0.000") { return x.ToString(bic, IC); }

        void VideoOlay(Olgu e)
        {
            if (vdOlay.Length > 0) vdOlay.Append('|');
            vdOlay.Append(e.tur);
            switch (e.tur)
            {
                case Ev.Vurus:
                    vdOlay.Append('/').Append(e.kim).Append('/').Append(e.vurus);
                    vdSonVuran = e.kim; vdSonVurus = e.vurus.ToString(); vdVurus++;
                    if (e.kim == 0) vdOyuncuVurus++;
                    if (e.vurus == Vurus.Servis) vdServis++; else if (e.vurus == Vurus.Globo) vdGlobo++; else if (e.vurus == Vurus.Remate || e.vurus == Vurus.Bajada) vdSmac++;
                    if (Mathf.Abs(e.y) < 3f && e.vurus != Vurus.Servis) vdFileOnu++;
                    break;
                case Ev.Cam: vdCam++; if (Mathf.Abs(e.y) > Kort.YARI_BOY - .3f) vdArkaCam++; break;
                case Ev.Sayi: vdOlay.Append('/').Append(e.kim); vdSayi++; break;
            }
        }

        // Sentetik parmak (video): 0 boşta, 2 kayıyor, 4 kaldır, 3 bitir. Hız 640 px ölçeğinde px/ms; kare 1000/60 ms.
        int pDurum, pKalan, pAnahtar = -1, pServisBekle, pNo; Vector2 pYer; float pHiz, pYan; string pJest = "-";
        void ParmakBasla(Vector2 yer, float hiz, float yan, int kare, string jest)
        {
            pYer = yer; pHiz = hiz; pYan = yan; pKalan = kare; pJest = jest; pDurum = 2; root.TurParmak(pYer, true);
        }
        void ParmakAdim()
        {
            var m = root.Mac;
            if (pDurum == 3) { root.TurParmakBitir(); pDurum = 0; return; }
            if (pDurum == 4) { root.TurParmak(pYer, false); pDurum = 3; return; }
            if (pDurum == 2)
            {
                float d = pHiz * (1000f / VD_FPS) * (Screen.height / 640f);
                pYer.y += d; pYer.x += d * pYan; root.TurParmak(pYer, true);
                if (--pKalan <= 0) pDurum = 4;
                return;
            }
            if (m.faz == Faz.ServisBekle && m.servisci == 0 && m.araT <= 0)
            {
                if (++pServisBekle < VD_FPS / 2) return;   // oyuncu servise yarım sn hazırlanır
                pServisBekle = 0; var sp = root.EkranNokta(Kit.W(m.s[0].x, m.s[0].y, 1f));
                ParmakBasla(new Vector2(sp.x, sp.y), 1.2f, (pNo++ % 2 == 0) ? .15f : -.15f, 9, "servis"); return;
            }
            pServisBekle = 0;
            if (!m.InsanAlici || pAnahtar == m.toplamVurus) return;
            bool ust = m.planZ > Mac.BAS_USTU_Z; int n = pNo; float hiz; string jest;
            if (ust) { hiz = 2.5f; jest = "hizli_ust"; }
            else if (m.filede[1] || n % 3 == 1) { hiz = .6f; jest = "yavas"; }
            else if (n % 3 == 2) { hiz = 2.2f; jest = "hizli"; }
            else { hiz = 1.2f; jest = "orta"; }
            // Komit eşiği 70 px (640 ölçeği): o kadar yolu bu hızla kaç karede alır; o süre oyun saatinde ağır çekim tabanıyla kısalır.
            int komitKare = Mathf.CeilToInt(70f / (hiz * 1000f / VD_FPS)) + 1;
            float hedef = (m.planTamBas + m.planTamSon) * .5f, once = komitKare / (float)VD_FPS * m.PencereTaban();
            if (m.saat < hedef - once) return;
            pAnahtar = m.toplamVurus; pNo++;
            ParmakBasla(root.TopEkran(), hiz, (n % 2 == 0) ? .25f : -.25f, komitKare + 2, jest);
        }

        // Aynı tohumlu bot maçında ilk ralli vuruşlarından sonraki an: adaylar aynı sahneyle kıyaslanır.
        IEnumerator RalliKare(string ad)
        {
            root.YeniMac(new MacAyar { tohum = 20261208, insanBot = true });
            float b = Time.unscaledTime;
            while (Time.unscaledTime - b < 12 && !(root.Mac.faz == Faz.Ralli && root.Mac.ralliVurus >= 3)) yield return null;
            for (int i = 0; i < 6; i++) yield return null;
            yield return Cek(ad);
        }

        static IEnumerator Bekle(int kare) { for (int i = 0; i < kare; i++) yield return null; }
        IEnumerator MenuCek(string ad)
        {
            yield return Cek(ad);
            if (root.Menu != null) tasma += root.Menu.YaziTasma(ad, rap);
        }

        IEnumerator Boyut(int w, int h, string ad)
        {
            Screen.SetResolution(w, h, FullScreenMode.Windowed);
            for (int i = 0; i < 8; i++) yield return null;
            rap.AppendLine(ad + " " + Screen.width + "x" + Screen.height);
            yield return Cek(ad);
        }

        IEnumerator Cek(string ad)
        {
            yield return new WaitForEndOfFrame();
            var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); t.Apply();
            File.WriteAllBytes(Path.Combine(dir, ad + ".png"), t.EncodeToPNG()); Destroy(t);
            rap.AppendLine("kare " + ad);
        }
    }
}
