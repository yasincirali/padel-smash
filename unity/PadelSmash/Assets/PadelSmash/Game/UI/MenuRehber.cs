// Vuruş rehberi (2026-12-13, yasin: "tek elle oynanabilirlik, tüm vuruş tiplerini bir şekilde yapabilmek ve bunu tutarlı şekilde
// yapmak, muhteşem vuruşu nasıl yapacağını bilebilmeli oyuncu"). Oyna sayfasındaki "Vuruşlar" kartından (katman 3) ve maçta
// duraklatma katmanından açılır; ikisi de aynı içeriği RehberIcerik ile kurar.
//  - Altı hareket: her jest sınıfı adıyla, nasıl yapıldığıyla ve maçtaki parmak izi rengiyle (renk tek başına anlam taşımaz:
//    her satırda adı ve tarifi yazılı).
//  - Bölge tablosu: jest × (file önü, dip, baş üstü) → vuruş adı. Hücreler elle yazılmaz, Core'un Mac.TabloTuru'ndan gelir:
//    gerçek vuruşla aynı tek kaynak (core_test KaydirmaTest.Tablo onu sınar), tablo değişirse rehber de değişir.
//  - Mükemmel vuruş: Core'un tam orta kuralı (topun altın iç halkasından başlayan kaydırma) ve Gosterge'nin vuruş halkası
//    (halka limonken = tam orta aralığı), zincir (Mac.ZINCIR_GUC) ve güç vuruşu.
//  - Yardım seçimi ve koç ipuçlarını sıfırlama.
using UnityEngine;
using UnityEngine.UIElements;
using PadelSmash.Core;

namespace PadelSmash.Game
{
    public partial class MenuKok
    {
        static readonly Jest[] REH_JEST = { Jest.Dokunus, Jest.Orta, Jest.Hizli, Jest.Yavas, Jest.Asagi, Jest.Kavis };
        static readonly string[] REH_AD = { "Dokun", "Kaydır", "Hızlı fiske", "Yavaş kaydır", "Aşağı çek", "Yay çiz" };
        static readonly string[] REH_TARIF = {
            "Ekrana kısa dokun. Güvenli, kontrollü vuruş.",
            "Gitmesini istediğin yöne normal hızda kaydır.",
            "Kısa ve hızlı kaydır. Sert vuruş, yüksek topta smaç.",
            "Yavaşça yukarı kaydır. Yüksek ve derin top.",
            "Parmağını kendine doğru çek. Kısa top.",
            "Kaydırırken yön değiştir. Kesik vuruş." };
        static readonly string[] REH_BOLGE = { "File önü", "Dip", "Baş üstü" };
        static readonly string[] YARDIM_AD = { "Yardımlı", "Yarı yardımlı", "Pro" };
        static readonly string[] YARDIM_TARIF = {
            "Geniş erişim ve geniş altın halka. Kötü vuruş olmaz.",
            "Daha az yardım. Halkadan uzak başlayan kaydırma kötü vuruş olur.",
            "Dar altın halka, en az yardım." };

        void RehberKur()
        {
            KatmanBaslik("Vuruşlar", null);
            RehberIcerik(KatmanKaydirma().contentContainer, false);
            KatmanOyna();
        }

        // Oyna sayfasındaki giriş kartı (Bugün kartının altında).
        void RehberKart(VisualElement alt, bool yarim = false)
        {
            var kart = Y("pk-cam", alt); kart.AddToClassList("pk-kart"); if (yarim) kart.AddToClassList("pk-kart--yarim"); kart.name = "Vuruşlar";
            kart.style.paddingTop = 8; kart.style.paddingBottom = 8;
            var sol = Sabit("pk-esnek", kart);
            sol.Add(Yazi("Vuruşlar", 17, "pk-kalin"));
            var l = Yazi(yarim ? "Altı hareket" : "Altı hareket ve mükemmel vuruş", Ara, "pk-soluk"); l.style.flexShrink = 1; sol.Add(l);
            var renk = Satir(kart); renk.style.flexShrink = 0; if (yarim) renk.style.display = DisplayStyle.None;
            for (int i = 0; i < REH_JEST.Length; i++) { var n = JestNokta(REH_JEST[i], 9); n.style.marginLeft = 4; renk.Add(n); }
            var ok = OkSekil(true); ok.style.marginLeft = 12; ok.style.marginRight = 8; kart.Add(ok);
            Bagla(kart, () => { Titresim.Cal(Hap.Hafif, .3f); KatmanTurAc(3, true); });
        }

        VisualElement JestNokta(Jest j, float boy)
        {
            var n = Sabit(null, null); float b = Mathf.Round(boy * K);
            n.style.width = b; n.style.height = b; n.style.flexShrink = 0; Yuvarla(n, b / 2); n.style.backgroundColor = Gosterge.JestRenk(j);
            return n;
        }

        void RehberIcerik(VisualElement ic, bool macta)
        {
            // 1. Altı hareket
            ic.Add(Yazi("Tek parmak, altı hareket", 17, "pk-kalin"));
            var not = Yazi("Her hareket bulunduğun yere göre başka bir vuruş olur. Maçta parmağının izi hareketin renginde çizilir, vuruşun adı oyuncunun ayaklarının altında yazar.", 15, "pk-soluk");
            not.style.whiteSpace = WhiteSpace.Normal; not.style.marginTop = 4; ic.Add(not);
            for (int i = 0; i < REH_JEST.Length; i++)
            {
                var r = Y("pk-cam", ic); r.style.flexDirection = FlexDirection.Row; r.style.alignItems = Align.Center; r.style.marginTop = 8;
                r.style.paddingLeft = 12; r.style.paddingRight = 12; r.style.paddingTop = 8; r.style.paddingBottom = 8; r.pickingMode = PickingMode.Ignore;
                var nk = JestNokta(REH_JEST[i], 14); nk.style.marginRight = 12; r.Add(nk);
                var m = Sabit("pk-esnek", r);
                m.Add(Yazi(REH_AD[i], 17, "pk-kalin"));
                var t = Yazi(REH_TARIF[i], 15, "pk-soluk"); t.style.whiteSpace = WhiteSpace.Normal; m.Add(t);
            }

            // 2. Bölge tablosu (Core'dan)
            Bosluk(ic, 16);
            ic.Add(Yazi("Nerede, hangi vuruş", 17, "pk-kalin"));
            var tn = Yazi("Top nerede vurulursa tablo o sütundan okunur. Baş üstü: omuz yüksekliğinin üstündeki top.", 15, "pk-soluk");
            tn.style.whiteSpace = WhiteSpace.Normal; tn.style.marginTop = 4; ic.Add(tn);
            var tablo = Y("pk-cam", ic); tablo.pickingMode = PickingMode.Ignore; tablo.style.marginTop = 8; tablo.style.paddingTop = 8; tablo.style.paddingBottom = 8;
            var bas = Satir(tablo); bas.style.paddingLeft = 12; bas.style.paddingRight = 8; bas.style.minHeight = 30;
            var bos = Sabit(null, bas); bos.style.width = Mathf.Round(92 * K); bos.style.flexShrink = 0;
            for (int b = 0; b < 3; b++) { var h = Yazi(REH_BOLGE[b], 13, "pk-soluk", "pk-orta"); h.style.flexGrow = 1; h.style.flexBasis = 0; bas.Add(h); }
            for (int i = 0; i < REH_JEST.Length; i++)
            {
                var sat = Satir(tablo); sat.style.paddingLeft = 12; sat.style.paddingRight = 8; sat.style.minHeight = 32;
                sat.style.borderTopWidth = 1; sat.style.borderTopColor = new Color(1, 1, 1, .08f);
                var ad = Sabit(null, sat); ad.style.width = Mathf.Round(92 * K); ad.style.flexShrink = 0; ad.style.flexDirection = FlexDirection.Row; ad.style.alignItems = Align.Center;
                var nk = JestNokta(REH_JEST[i], 9); nk.style.marginRight = 8; ad.Add(nk);
                var al = Yazi(REH_AD[i], 13, "pk-kalin"); al.style.flexShrink = 1; al.style.whiteSpace = WhiteSpace.Normal; ad.Add(al);
                for (int b = 0; b < 3; b++)
                {
                    bool kesik; var v = Mac.TabloTuru(REH_JEST[i], (Mac.VurusBolge)BolgeSira(b), false, false, out kesik);
                    var h = Yazi(GameRoot.VurusAdi(v, kesik), 13, "pk-orta"); h.style.flexGrow = 1; h.style.flexBasis = 0; h.style.whiteSpace = WhiteSpace.Normal; sat.Add(h);
                }
            }
            bool k1; var globo = Mac.TabloTuru(Jest.Dokunus, Mac.VurusBolge.Dip, false, true, out k1);
            bool k2; var cam = Mac.TabloTuru(Jest.Hizli, Mac.VurusBolge.BasUstu, true, false, out k2);
            var en = Yazi("Rakipler filedeyken dipten dokunuş " + GameRoot.VurusAdi(globo, k1) + " olur. Camdan dönen yüksek topa hızlı fiske " + GameRoot.VurusAdi(cam, k2) + " olur.", 15, "pk-soluk");
            en.style.whiteSpace = WhiteSpace.Normal; en.style.marginTop = 8; ic.Add(en);

            // 3. Mükemmel vuruş
            Bosluk(ic, 16);
            ic.Add(Yazi("Mükemmel vuruş", 17, "pk-kalin"));
            var mk = Y("pk-cam", ic); mk.pickingMode = PickingMode.Ignore; mk.style.marginTop = 8; mk.style.paddingLeft = 12; mk.style.paddingRight = 12; mk.style.paddingTop = 12; mk.style.paddingBottom = 12;
            MaddeYaz(mk, "1", "Zamanlama", "Yerdeki halka hedef halkaya oturup limon rengine dönünce kaydır. Erken kaydırma iyi olur, mükemmel olmaz.");
            MaddeYaz(mk, "2", "Başlangıç", "Kaydırmaya topun üstündeki altın iç halkanın içinden başla.");
            MaddeYaz(mk, "3", "Seri", Mac.ZINCIR_GUC + " mükemmel vuruş üst üste: Güç hazır. Sıradaki vuruş daha hızlı ve çizgiye yakın gider. Rakip sayı alırsa seri sıfırlanır.");
            MaddeYaz(mk, "4", "Yön", "Top parmağının gittiği yöne gider. Forehand ya da backhand kendiliğinden seçilir.");
            var sn = Yazi("Dokunuş hep güvenli bir vuruştur, mükemmel sayılmaz.", 15, "pk-soluk"); sn.style.whiteSpace = WhiteSpace.Normal; sn.style.marginTop = 8; ic.Add(sn);

            // 4. Yardım
            Bosluk(ic, 16);
            ic.Add(Yazi("Yardım", 17, "pk-kalin"));
            var yv = Sabit(null, ic); yv.style.marginTop = 8;
            YardimSecici(yv, macta);

            // 5. Koç ipuçları
            Bosluk(ic, 12);
            var kd = Y("pk-dugme", null); kd.AddToClassList("pk-dugme--ikincil"); kd.name = "Koç ipuçları";
            var kl = Yazi("Koç ipuçlarını yeniden göster", 17, "pk-kalin", "pk-orta"); kl.style.flexShrink = 1; kd.Add(kl);
            ic.Add(kd);
            Bagla(kd, () =>
            {
                GameRoot.KocSifirla(); Titresim.Cal(Hap.Hafif, .35f);
                kd.Clear(); var ok = Yazi("İpuçları maçta yeniden çıkacak", 17, "pk-kalin", "pk-orta"); ok.style.flexShrink = 1; kd.Add(ok);
            });
            Bosluk(ic, 8);
        }

        // Tablo sütun sırası (file önü, dip, baş üstü) → Mac.VurusBolge
        static int BolgeSira(int b) { return b == 0 ? (int)Mac.VurusBolge.FileOnu : b == 1 ? (int)Mac.VurusBolge.Dip : (int)Mac.VurusBolge.BasUstu; }

        void MaddeYaz(VisualElement ebeveyn, string no, string bas, string tarif)
        {
            var r = Satir(ebeveyn); r.style.alignItems = Align.FlexStart; r.style.marginTop = 4; r.style.marginBottom = 4;
            var n = Sabit("pk-hap", r); n.style.marginLeft = 0; n.style.minHeight = Mathf.Round(26 * K); n.style.width = Mathf.Round(26 * K); n.style.paddingLeft = 0; n.style.paddingRight = 0;
            n.style.justifyContent = Justify.Center; n.style.backgroundColor = new Color(.843f, .949f, .235f);
            var nl = Yazi(no, 13, "pk-kalin", "pk-orta"); nl.style.color = new Color(.043f, .086f, .188f); n.Add(nl);
            var m = Sabit("pk-esnek", r); m.style.marginLeft = 12;
            m.Add(Yazi(bas, 15, "pk-kalin"));
            var t = Yazi(tarif, 15, "pk-soluk"); t.style.whiteSpace = WhiteSpace.Normal; m.Add(t);
        }

        void YardimSecici(VisualElement kap, bool macta)
        {
            kap.Clear();
            int sec = (int)GameRoot.YardimSecimi;
            var seg = Sabit("pk-segmentler", kap); seg.AddToClassList("pk-sutun");
            for (int i = 0; i < 3; i++)
            {
                int n = i; var s = Y("pk-segment", seg); s.AddToClassList("pk-segment--esit"); s.name = "Yardım: " + YARDIM_AD[i];
                if (i == sec) s.AddToClassList("pk-segment--secili");
                if (i == 2) s.style.marginRight = 0;
                s.Add(Yazi(YARDIM_AD[i], 15, i == sec ? "pk-kalin" : null, "pk-orta"));
                Bagla(s, () => { if (n == (int)GameRoot.YardimSecimi) return; GameRoot.YardimSecimi = (Yardim)n; Titresim.Cal(Hap.Hafif, .3f); YardimSecici(kap, macta); }, MenuSes.Tur.Tik);
            }
            var t = Yazi(YARDIM_TARIF[Mathf.Clamp(sec, 0, 2)] + (macta ? " Sonraki maçta geçerli." : ""), 15, "pk-soluk"); t.style.whiteSpace = WhiteSpace.Normal; kap.Add(t);
        }
    }
}
