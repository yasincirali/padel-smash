// Uygulamalı öğretici (2026-12-11, tur-1 fikir 12 "90 saniyelik uygulamalı öğretici + ilk 10 saniyede vay", fikir 4 "padele özel
// kaydırma-vuruş haritası: çekirdekte var, oyuncuya gösterilmesi ve adlandırılması eksik"; yasin: "swipe'ım oyuncu tarafından
// anında yapılsın, modern ve profesyonel bir oyun").
// İlk "Oyna"da (ps_ogretici_bitti yoksa) kariyer maçından önce gerçek maç sahnesinde çalışır; OgreticiTekrar() her zaman açar.
// Top uydurma yol çizmez: Mac.Besle (ayar.ogretici) rakibin vuruşunu normal çözücüden atar, sonra gerçek fizik, gerçek plan,
// ağır çekim penceresi ve göstergeler (Gosterge halkası ve halesi işaret eder; ok ya da el çizimi yok). Skor gösterilmez.
// Adımlar yalnız çekirdeğin gerçekten yaptığını öğretir (Mac.KaydirmaPlani tablosu, dip ve baş üstü satırları):
//   1) "Topa doğru kaydır": kolay top; hangi vuruş çıkarsa adı büyük yazılır (vay anı). Ağır çekim burada ek olarak %70.
//   2) Yavaş yukarı kaydırma, dipte → Globo (KAYDIR_YAVAS altı).
//   3) Yay çizen kaydırma → kesik (Drive kesik; baş üstünde Víbora da sayılır).
//   4) Baş üstü topa hızlı kaydırma → Remate (KAYDIR_HIZLI üstü, top > BAS_USTU_Z). File önüne konulur, besleme lob.
//   5) Mükemmel vuruş (2026-12-13, yasin: "muhteşem vuruşu nasıl yapacağını bilebilmeli oyuncu"): yerdeki halka limonken ve
//      kaydırma topun üstündeki altın halkanın içinden başlarken Core TamOrta verir. Başarı = isabet TamOrta (tür serbest).
// Her adımda en çok 3 besleme; olmazsa nazik bir satırla geçer, hiç kilitlemez. "Geç" her adımda; sonda "Hazırsın" ve tek birincil
// "Maça başla". Besleme sayıları tool/core_test/OgreticiTest.cs BESLE ile aynıdır (o test öğretilen vuruşun çıktığını ölçer).
// Arayüz: menünün UIDocument kökünde (padel_menu.uss bağlı) kardeş katman; menü maçta gizli olduğu için ayrı kök gerekir. Cam
// paneller ve .pk-ogr- kuralları; yazı boyu MenuKok ile aynı K çarpanıyla. Yerleşim (46° taban kadraj): kortun uzak duvarının
// üstü (ekranın üst ~%13'ü) boş gökyüzü/çevredir; talimat paneli oraya, skor şeridinin yerine (skor öğreticide çizilmez). Oyuncu ve
// topun iniş yeri ekranın alt yarısında kalır; vuruş adı uzak yarının üstünde (%24) bir an görünür.
using UnityEngine;
using UnityEngine.UIElements;
using PadelSmash.Core;
using HapT = PadelSmash.Game.Hap;   // GameRoot.Hap (IMGUI hapı) yöntemiyle ad çakışmasın

namespace PadelSmash.Game
{
    public partial class GameRoot
    {
        const string OGR_KAYIT = "ps_ogretici_bitti";
        public const int OGR_ADIM = 5, OGR_BESLEME = 3;
        // ox, oy, bx, by, bz, tür, tx, ty, güç (OgreticiTest.BESLE ile aynı)
        static readonly float[][] OGR_BESLE =
        {
            new[] { 1.2f, -8.2f, -.4f, 8.6f, 1.0f, (float)Vurus.Drive, 1.3f, -6.4f, .62f },
            new[] { 1.2f, -8.2f, -.4f, 8.6f, 1.0f, (float)Vurus.Drive, 1.3f, -6.4f, .62f },
            new[] { 1.2f, -8.2f, -.4f, 8.6f, 1.0f, (float)Vurus.Drive, 1.3f, -6.4f, .62f },
            new[] { .8f, -3.2f, -.4f, 8.6f, 1.0f, (float)Vurus.Globo, .8f, -5.5f, 1f },
            new[] { 1.2f, -8.2f, -.4f, 8.6f, 1.0f, (float)Vurus.Drive, 1.3f, -6.4f, .62f },
        };
        static readonly string[] OGR_TALIMAT = { "Topa doğru kaydır", "Lob için yavaşça yukarı kaydır", "Kesik için kaydırırken yay çiz", "Smaç için yüksek topa hızlı kaydır", "Mükemmel vuruş: halka limonken altın halkadan kaydır" };
        static readonly string[] OGR_HEDEF = { "", "Globo", "Kesik", "Smaç", "Mükemmel vuruş" };

        public enum OgrDurum { Kapali, Bekle, Ucus, Sonuc, Bitis }
        public OgrDurum OgreticiDurum { get; private set; }
        public bool OgreticiAcik { get { return OgreticiDurum != OgrDurum.Kapali; } }
        public int OgrAdim { get; private set; }
        public int OgrSonAdim { get; private set; } = -1;   // ekran turu: son biten adım ve başarısı
        public bool OgrSonBasari { get; private set; }
        public bool OgrVurdu { get { return ogrVurdu; } }
        int ogrBesleme; float ogrT; bool ogrVurdu, ogrKesik, ogrBasari; Vurus ogrTur; Isabet ogrIsabet;
        // Ağır çekim (yalnız 1. adımda, top gelirken): pencerenin üstüne ek; vuruştan sonra gerçek hız.
        float OgrZaman { get { return OgreticiDurum == OgrDurum.Ucus && OgrAdim == 0 && !ogrVurdu ? .7f : 1f; } }

        public static bool OgreticiBitti { get { return PlayerPrefs.GetInt(OGR_KAYIT, 0) == 1; } }

        // Ayar menüsü yok (2026-12-11): yeniden oynatmak için çağrılır.
        public void OgreticiTekrar()
        {
            int k = Ilerleme.BasamakKort(ilerleme.basamak); if (k % Tema.Sayi != Tema.No || kortKok == null) TemaKur(k);
            YeniMac(new MacAyar { tohum = 11, yardim = Yardim.Yardimli, ogretici = true });
            OgrAdim = 0; ogrBesleme = 0; OgrSonAdim = -1; OgrSonBasari = false;
            OgrDurumGec(OgrDurum.Bekle, 1f);
            OgrArayuz(); OgrTalimat(OGR_TALIMAT[0]); OgrAdYaz(null);
        }
        // "Geç" ve "Maça başla": öğretici biter (tur PlayerPrefs'e yazmaz), normal kariyer maçı başlar.
        public void OgreticiBitir()
        {
            if (!Tur) { PlayerPrefs.SetInt(OGR_KAYIT, 1); PlayerPrefs.Save(); }
            OgrKapat(); Oyna();
        }
        void OgrKapat()
        {
            OgreticiDurum = OgrDurum.Kapali;
            if (ogrKok != null) ogrKok.style.display = DisplayStyle.None;
        }
        void OgrDurumGec(OgrDurum d, float t) { OgreticiDurum = d; ogrT = t; }

        // Olaylar → oyuncunun vuruşu (His/Sfx/titreşim zaten çalıştı): adı anında büyük yazılır.
        void OgrVurus(in Olgu e)
        {
            if (OgreticiDurum != OgrDurum.Ucus || ogrVurdu || e.kim != 0 || e.vurus == Vurus.Servis) return;
            ogrVurdu = true; ogrTur = e.vurus; ogrKesik = e.kesik; ogrIsabet = e.isabet; ogrT = 0;
            ogrBasari = OgrAdim == 0 || (OgrAdim == 1 && e.vurus == Vurus.Globo) || (OgrAdim == 2 && (e.kesik || e.vurus == Vurus.Vibora)) || (OgrAdim == 3 && e.vurus == Vurus.Remate) || (OgrAdim == 4 && e.isabet == Isabet.TamOrta);
            OgrAdYaz(OgrAdim == 4 ? (e.isabet == Isabet.TamOrta ? "Tam zamanında" : VurusAdi(e.vurus, e.kesik)) : VurusAdi(e.vurus, e.kesik));
            if (ogrBasari) Titresim.Cal(HapT.Orta, .5f, HapT.Hafif, 90);   // başarı imzası vuruşun titreşiminden sonra, kısa ikinci tık
        }

        void OgreticiGuncelle(float dt)
        {
            if (!OgreticiAcik) return;
            OgrYerlesim();
            if (Input.GetKeyDown(KeyCode.Escape)) { OgreticiBitir(); return; }   // Android geri = Geç
            switch (OgreticiDurum)
            {
                case OgrDurum.Bekle:
                    ogrT -= dt; if (ogrT > 0) break;
                    var b = OGR_BESLE[OgrAdim];
                    ogrVurdu = false; ogrBasari = false; ogrBesleme++;
                    if (!mac.Besle(b[0], b[1], b[2], b[3], b[4], (Vurus)(int)b[5], b[6], b[7], b[8])) { OgrAdimBitti(false); break; }   // olmamalı: kilitlenme yok
                    OgrDurumGec(OgrDurum.Ucus, 0); OgrAdYaz(null);
                    break;
                case OgrDurum.Ucus:
                    ogrT += dt;
                    // Vurduysa top uçarken 1,2 sn izlenir (rakip dönmez, sayı kendiliğinden biter); vurmadıysa top ölünce. 9 sn güvenlik.
                    bool bitti = ogrVurdu ? (ogrT > 1.2f || mac.faz != Faz.Ralli) : (mac.faz != Faz.Ralli || ogrT > 9f);
                    if (!bitti) break;
                    if (ogrBasari) { OgrTalimat(OgrAdim == 0 ? "Harika. Sıradaki: vuruş haritası" : "Oldu: " + OGR_HEDEF[OgrAdim]); OgrDurumGec(OgrDurum.Sonuc, 1.1f); }
                    else if (ogrBesleme >= OGR_BESLEME) { OgrTalimat("Sorun değil, maçta da denersin"); OgrDurumGec(OgrDurum.Sonuc, 1.4f); }
                    else { OgrTalimat(OgrIpucu()); OgrDurumGec(OgrDurum.Bekle, 1.3f); }
                    break;
                case OgrDurum.Sonuc:
                    ogrT -= dt; if (ogrT <= 0) OgrAdimBitti(ogrBasari);
                    break;
            }
        }
        void OgrAdimBitti(bool basari)
        {
            OgrSonAdim = OgrAdim; OgrSonBasari = basari; OgrAdim++; ogrBesleme = 0; OgrAdYaz(null);
            if (OgrAdim >= OGR_ADIM) { OgrDurumGec(OgrDurum.Bitis, 0); OgrBitisGoster(); return; }
            OgrTalimat(OGR_TALIMAT[OgrAdim]); OgrDurumGec(OgrDurum.Bekle, .8f);
        }
        // Olmayan denemeye nazik, somut ipucu: ne çıktığını söyler (ad zaten büyük yazıldı) ve tek düzeltme önerir.
        string OgrIpucu()
        {
            if (!ogrVurdu) return OgrAdim == 3 ? "Halka topa oturunca kaydır" : "Halka topa oturunca kaydır, tekrar geliyor";
            switch (OgrAdim)
            {
                case 1: return ogrTur == Vurus.Chiquita ? "Yukarı doğru, daha yavaş kaydır" : "Daha yavaş kaydır";
                case 2: return "Yayı daha belirgin çiz";
                case 4: return ogrIsabet == Isabet.Kotu ? "Kaydırmaya topun üstündeki altın halkadan başla" : "Yerdeki halka limon olunca kaydır";
                default: return ogrTur == Vurus.Bandeja || ogrTur == Vurus.Vibora ? "Daha hızlı kaydır" : "Top başının üstündeyken kaydır";
            }
        }

        public static string VurusAdi(Vurus v, bool kesik)
        {
            switch (v)
            {
                case Vurus.Drive: return kesik ? "Kesik drive" : "Drive";
                case Vurus.Volea: return kesik ? "Kesik vole" : "Vole";
                case Vurus.Sert: return "Sert vuruş";
                case Vurus.Chiquita: return "Chiquita";
                case Vurus.Globo: return "Globo";
                case Vurus.Dejada: return "Dejada";
                case Vurus.Bandeja: return "Bandeja";
                case Vurus.Vibora: return "Víbora";
                case Vurus.Remate: return "Smaç";
                case Vurus.Bajada: return "Bajada";
                case Vurus.Blok: return "Blok";
                default: return "Vuruş";
            }
        }

        // ---- Arayüz ----
        VisualElement ogrKok, ogrUst, ogrAdKutu, ogrBitis, ogrGec, ogrDugme; Label ogrAdimYazi, ogrTalimatYazi, ogrAdYazi;
        float ogrK = 1, ogrPw = -1, ogrPh = -1, ogrSafeUst, ogrSafeAlt; Rect ogrSafe; bool ogrAzalt;
        static float OgrBoy(float px, float k) { return Mathf.Max(11f, Mathf.Round(px * (px >= 28 ? Mathf.Min(k, 1.3f) : k))); }   // MenuKok.Boy ile aynı

        void OgrArayuz()
        {
            var kokMenu = menu != null ? menu.KokEleman : null; var r = kokMenu != null ? kokMenu.parent : null;
            if (r == null) { Debug.LogWarning("Öğretici: menü kökü yok, arayüzsüz sürüyor"); return; }
            if (ogrKok == null)
            {
                ogrKok = new VisualElement(); ogrKok.name = "padel_ogretici"; ogrKok.AddToClassList("pk-ogr-kok"); ogrKok.pickingMode = PickingMode.Ignore;
                r.Add(ogrKok);
            }
            ogrKok.style.display = DisplayStyle.Flex; ogrPw = -1;   // ölçek ve ağaç bir sonraki karede kurulur (OgrYerlesim)
        }
        // Panel boyu, güvenli alan ya da Hareketi azalt değişince ölçek yenilenir ve ağaç yeniden kurulur (kare başı ayırma yok).
        void OgrYerlesim()
        {
            if (ogrKok == null || ogrKok.parent == null) return;
            var r = ogrKok.parent; float pw = r.layout.width, ph = r.layout.height;
            if (float.IsNaN(pw) || pw <= 0 || float.IsNaN(ph) || ph <= 0 || Screen.width <= 0) return;
            bool az = MenuKok.HareketAzalt;
            if (Mathf.Abs(pw - ogrPw) < .5f && Mathf.Abs(ph - ogrPh) < .5f && Screen.safeArea == ogrSafe && az == ogrAzalt) return;
            ogrPw = pw; ogrPh = ph; ogrSafe = Screen.safeArea; ogrAzalt = az;
            float s = pw / Screen.width; var sa = Screen.safeArea;
            ogrSafeUst = Mathf.Max(0, Screen.height - sa.yMax) * s; ogrSafeAlt = Mathf.Max(0, sa.yMin) * s;
            ogrKok.style.paddingLeft = Mathf.Max(0, sa.xMin) * s; ogrKok.style.paddingRight = Mathf.Max(0, Screen.width - sa.xMax) * s;
            ogrK = Ayar.YaziOlcek;   // telefonun yazı boyu, MenuKok.F ile aynı
            ogrKok.EnableInClassList("az-hareket", az);
            OgrKur();
        }
        void OgrKur()
        {
            string talimat = ogrTalimatYazi != null ? ogrTalimatYazi.text : OGR_TALIMAT[Mathf.Min(OgrAdim, OGR_ADIM - 1)];
            string ad = ogrAdYazi != null && ogrAdKutu.ClassListContains("pk-ogr-ad--acik") ? ogrAdYazi.text : null;
            ogrKok.Clear();
            // üst: cam panel, solda adım + talimat, sağda "Geç" (yazı düğmesi, 48 birim)
            ogrUst = OgrY("pk-ogr-ust", ogrKok); ogrUst.style.top = ogrSafeUst + 8;
            var panel = OgrY("pk-cam", ogrUst); panel.AddToClassList("pk-ogr-panel"); panel.AddToClassList("pk-sutun");
            var sol = OgrY("pk-esnek", panel);
            ogrAdimYazi = OgrYazi("", 13, sol, "pk-soluk"); ogrTalimatYazi = OgrYazi(talimat, 17, sol, "pk-kalin");
            ogrGec = OgrY("pk-ogr-gec", panel); ogrGec.name = "ogretici_gec"; ogrGec.pickingMode = PickingMode.Position;
            OgrYazi("Geç", 15, ogrGec, "pk-kalin", "pk-orta");
            ogrGec.AddManipulator(new Clickable(() => { MenuSes.Cal(MenuSes.Tur.Tik); Titresim.Cal(HapT.Hafif, .35f); OgreticiBitir(); }));
            // vuruş adı: uzak yarının üstünde, ortada (oyuncunun ve iniş yerinin uzağında)
            ogrAdKutu = OgrY("pk-ogr-ad", ogrKok); ogrAdKutu.AddToClassList("pk-ogr-gecis");
            var hap = OgrY("pk-cam", ogrAdKutu); hap.AddToClassList("pk-ogr-ad-hap");
            ogrAdYazi = OgrYazi("", 28, hap, "pk-kalin", "pk-orta");
            // bitiş: alt sayfa, harita özeti + tek birincil eylem
            ogrBitis = OgrY("pk-ogr-bitis", ogrKok); ogrBitis.AddToClassList("pk-ogr-gecis");
            var sheet = OgrY("pk-sheet", ogrBitis); sheet.AddToClassList("pk-sutun"); sheet.style.paddingBottom = Mathf.Max(12f, ogrSafeAlt + 8);
            OgrYazi("Hazırsın", 28, sheet, "pk-kalin");
            OgrYazi("Kaydırman vuruşu seçer:", 15, sheet, "pk-soluk").style.marginBottom = 8;
            OgrSatir(sheet, "Orta hızda yukarı", "Drive"); OgrSatir(sheet, "Yavaşça yukarı", "Globo");
            OgrSatir(sheet, "Yay çizerek", "Kesik"); OgrSatir(sheet, "Yüksek topa hızlı", "Smaç");
            OgrSatir(sheet, "Halka limonken, altın halkadan", "Mükemmel");
            OgrYazi("Bütün vuruşlar: menüde Vuruşlar, maçta Duraklat", 13, sheet, "pk-soluk").style.marginTop = 8;
            ogrDugme = new VisualElement(); ogrDugme.AddToClassList("pk-dugme"); ogrDugme.AddToClassList("pk-dugme--birincil"); ogrDugme.AddToClassList("pk-ogr-basla");
            ogrDugme.name = "ogretici_basla"; ogrDugme.pickingMode = PickingMode.Position; sheet.Add(ogrDugme);
            OgrYazi("Maça başla", 17, ogrDugme, "pk-kalin", "pk-orta");
            ogrDugme.AddManipulator(new Clickable(() => { MenuSes.Cal(MenuSes.Tur.Bas); Titresim.Cal(HapT.Orta, .6f); OgreticiBitir(); }));
            OgrAdimGoster(); OgrAdYaz(ad);
            bool bitis = OgreticiDurum == OgrDurum.Bitis;
            ogrUst.style.display = bitis ? DisplayStyle.None : DisplayStyle.Flex;
            ogrBitis.EnableInClassList("pk-ogr-gizli", !bitis); ogrBitis.style.display = bitis ? DisplayStyle.Flex : DisplayStyle.None;
        }
        void OgrSatir(VisualElement ebeveyn, string jest, string vurus)
        {
            var s = OgrY("pk-ogr-satir", ebeveyn);
            var j = OgrYazi(jest, 15, s, "pk-soluk"); j.AddToClassList("pk-esnek");
            OgrYazi(vurus, 15, s, "pk-kalin", "pk-sag").style.marginLeft = 12;
        }
        static VisualElement OgrY(string cls, VisualElement ebeveyn) { var v = new VisualElement(); v.AddToClassList(cls); v.pickingMode = PickingMode.Ignore; ebeveyn.Add(v); return v; }
        Label OgrYazi(string t, float px, VisualElement ebeveyn, string cls = null, string cls2 = null)
        {
            var l = new Label(t); l.AddToClassList("pk-yazi"); if (cls != null) l.AddToClassList(cls); if (cls2 != null) l.AddToClassList(cls2);
            l.style.fontSize = OgrBoy(px, ogrK); l.pickingMode = PickingMode.Ignore; ebeveyn.Add(l); return l;
        }

        static readonly string[] OGR_ADIM_YAZI = { "Adım 1 / 5", "Adım 2 / 5", "Adım 3 / 5", "Adım 4 / 5", "Adım 5 / 5" };
        void OgrAdimGoster() { if (ogrAdimYazi != null) ogrAdimYazi.text = OGR_ADIM_YAZI[Mathf.Clamp(OgrAdim, 0, OGR_ADIM - 1)]; }
        void OgrTalimat(string t) { OgrAdimGoster(); if (ogrTalimatYazi != null) ogrTalimatYazi.text = t; }
        void OgrAdYaz(string t)
        {
            if (ogrAdKutu == null) return;
            bool acik = !string.IsNullOrEmpty(t); if (acik) ogrAdYazi.text = t;
            ogrAdKutu.EnableInClassList("pk-ogr-ad--acik", acik);   // opaklık geçişi; Hareketi azalt'ta anında
        }
        void OgrBitisGoster()
        {
            if (ogrBitis == null) return;
            ogrUst.style.display = DisplayStyle.None; ogrBitis.style.display = DisplayStyle.Flex;
            if (MenuKok.HareketAzalt) ogrBitis.RemoveFromClassList("pk-ogr-gizli");
            else { ogrBitis.AddToClassList("pk-ogr-gizli"); ogrBitis.schedule.Execute(() => ogrBitis.RemoveFromClassList("pk-ogr-gizli")).StartingIn(16); }
        }

        // Girdi kapısı: "Geç" düğmesinin üstünde başlayan dokunuş ve bitiş ekranındaki her dokunuş vuruş sayılmaz (UI Toolkit
        // tıkı ile eski Input aynı dokunuşu görür). Ekran px (alt-sol köken) → panel birimi.
        bool OgrEngel(Vector2 ekran)
        {
            if (!OgreticiAcik) return false;
            if (OgreticiDurum == OgrDurum.Bitis) return true;
            if (ogrGec == null || ogrGec.panel == null || ogrPw <= 0) return false;
            float s = ogrPw / Mathf.Max(1, Screen.width); var p = new Vector2(ekran.x * s, (Screen.height - ekran.y) * s);
            var b = ogrGec.worldBound; b.xMin -= 6; b.xMax += 6; b.yMin -= 6; b.yMax += 6;
            return b.Contains(p);
        }

        // Ekran turu: öğretici katmanında kesik/taşan yazı sayısı (MenuKok.YaziTasma'nın sade karşılığı).
        public int OgrYaziTasma(string kare, System.Text.StringBuilder log)
        {
            if (ogrKok == null || ogrKok.panel == null || !OgreticiAcik) return 0;
            int n = 0; float pw = ogrPw;
            ogrKok.Query<Label>().ForEach(te =>
            {
                if (string.IsNullOrEmpty(te.text)) return;
                for (VisualElement e = te; e != null; e = e.parent) if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.opacity < .01f) return;
                var cr = te.contentRect; if (float.IsNaN(cr.width) || cr.width <= 0) return;
                var o = te.MeasureTextSize(te.text, cr.width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined);
                var wb = te.worldBound;
                if (o.y <= cr.height + 1.5f && wb.xMin >= -1 && wb.xMax <= pw + 1) return;
                n++; if (log != null && n <= 8) log.AppendLine("yazi_tasma " + kare + " ogretici \"" + te.text + "\"");
            });
            return n;
        }
    }
}
