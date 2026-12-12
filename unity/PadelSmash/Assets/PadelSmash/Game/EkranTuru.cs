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
using System.Collections;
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
            dir = Dizin(); Directory.CreateDirectory(dir);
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
            { var il2 = Ilerleme.Yukle(TUR_IL); var od = il2.MacBitti(true, 20000); root.TurIlerleme(il2); root.SonucGoster(od); }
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
            for (int t = 0; t < Tema.Sayi; t++) { root.TemaKur(t); yield return RalliKare("30_tema_" + t); rap.AppendLine("tema " + t + " " + Tema.Ad(t)); }
            root.TemaKur(0);
            SporcuView.TemasSifirla();
            yield return GecikmeOlc();
            yield return OgreticiTur();
            rap.AppendLine("temas_mesafe_oyuncu " + SporcuView.TemasTani(true));
            rap.AppendLine("temas_mesafe_yz " + SporcuView.TemasTani(false));
            // Başka oranlar: tablet (3:4) ve küçük telefon (9:16). Kadraj ekran oranına göre yeniden çözülür.
            yield return Boyut(768, 1024, "10_tablet");
            yield return Boyut(320, 568, "11_kucuk_telefon");
            // Küçük telefonda menü (uzun Türkçe satırlar taşmasın): Oyna ve Karakter.
            root.TurIlerleme(Ilerleme.Yukle(TUR_IL)); root.MenuAc(0); yield return Bekle(12); yield return MenuCek("44_menu_kucuk_oyna");
            if (root.Menu != null) { root.Menu.TurSec(Slot.Kiyafet, 3); root.Menu.SayfaAc(1, false); yield return Bekle(12); yield return MenuCek("45_menu_kucuk_karakter"); }
            // 2026-12-11 tablet (768x1024): menü yüksekliğe göre ölçeklenir, içerik ortalı sütunda, sahne kadrajı oranla çözülür.
            Screen.SetResolution(768, 1024, FullScreenMode.Windowed); yield return Bekle(8);
            root.MenuAc(0); yield return Bekle(12); yield return MenuCek("47_menu_tablet");
            rap.AppendLine("menu " + (root.Menu != null ? root.Menu.Tani() : "YOK") + " yazi_tasma " + tasma + " sahne " + root.KameraTani());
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
