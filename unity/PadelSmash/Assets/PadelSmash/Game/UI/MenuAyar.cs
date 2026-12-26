// Ayarlar (2026-12-26, tasarım şartnamesi; rehber E6 "ses düzeyi, titreşim ve hareket yoğunluğu ayarlarda"). Üst şeritteki dişliden
// (katman 4) ve maçta duraklatma katmanından açılır; ikisi de aynı içeriği AyarIcerik ile kurar.
//  - Ses: üç seçenek (Kapalı, Kısık, Tam); seçince örnek ses çalar.
//  - Titreşim ve Hareketi azalt: anahtar. Durum yalnız renkle değil: topuzun yeri ve "Açık / Kapalı" yazısı.
//  - Hareketi azalt telefonda açıksa anahtar açık görünür ve basılmaz; nedeni altında yazar.
//  - Yazı boyu telefondan gelir; burada ayrı bir ayar yok, satır bunu söyler.
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace PadelSmash.Game
{
    public partial class MenuKok
    {
        static readonly string[] SES_AD = { "Kapalı", "Kısık", "Tam" };

        void AyarKur()
        {
            KatmanBaslik("Ayarlar", null);
            AyarIcerik(KatmanKaydirma().contentContainer, false);
        }

        void AyarIcerik(VisualElement ic, bool macta)
        {
            ic.Clear();
            ic.Add(Yazi("Ses", 17, "pk-kalin"));
            var seg = Sabit("pk-segmentler", ic); seg.style.marginTop = 8;
            for (int i = 0; i < SES_AD.Length; i++)
            {
                int n = i; bool sec = i == Ayar.Ses;
                var s = Y("pk-segment", seg); s.AddToClassList("pk-segment--esit"); s.name = "Ses: " + SES_AD[i]; if (sec) s.AddToClassList("pk-segment--secili");
                if (i == SES_AD.Length - 1) s.style.marginRight = 0;
                s.Add(Yazi(SES_AD[i], 15, sec ? "pk-kalin" : null, "pk-orta"));
                Bagla(s, () => { if (n == Ayar.Ses) return; Ayar.SesSec(n); MenuSes.Cal(MenuSes.Tur.Bas); Titresim.Cal(Hap.Hafif, .3f); AyarIcerik(ic, macta); });
            }

            Sabit("pk-cizgi", ic).style.marginTop = 16;
            AnahtarSatiri(ic, "Titreşim", "Vuruşlarda ve menüde hafif titreşim.", Titresim.Acik, true, v => { Ayar.TitresimSec(v); if (v) Titresim.Cal(Hap.Orta, .6f); AyarIcerik(ic, macta); });
            bool sistem = Ayar.SistemAzalt;
            AnahtarSatiri(ic, "Hareketi azalt", sistem ? "Telefonunda Hareketi Azalt açık, oyun da uyuyor." : "Ağır çekim, kamera sarsıntısı ve menü geçişleri kapanır. Ses ve titreşim kalır.",
                Ayar.HareketAzalt, !sistem, v => { Ayar.HareketSec(v); root.AyarDegisti(); AyarIcerik(ic, macta); });

            var not = Yazi("Yazı boyu telefonunun ayarını izler.", 15, "pk-soluk"); not.style.whiteSpace = WhiteSpace.Normal; not.style.marginTop = 16; ic.Add(not);
            if (macta) return;
            var rh = Ikincil("Vuruş rehberi ve yardım", () => KatmanTurAc(3, false)); rh.style.marginTop = 24; ic.Add(rh);
        }

        // Ad ve açıklama solda, anahtar sağda; bütün satır basılır (en az 56 pt).
        void AnahtarSatiri(VisualElement ic, string ad, string tarif, bool acik, bool etkin, Action<bool> sec)
        {
            var r = Y("pk-ayar", ic); r.name = ad; if (acik) r.AddToClassList("pk-acik");
            r.AddToClassList("pk-anahtar-satir");
            var sol = Sabit("pk-esnek", r);
            sol.Add(Yazi(ad, 17, "pk-kalin"));
            var t = Yazi(tarif, 15, "pk-soluk"); t.style.whiteSpace = WhiteSpace.Normal; t.style.marginTop = 4; sol.Add(t);
            var sag = Sabit(null, r); sag.style.marginLeft = 16; sag.style.flexShrink = 0; sag.style.alignItems = Align.Center;
            var iz = Sabit("pk-anahtar", sag); if (acik) iz.AddToClassList("pk-anahtar--acik"); if (!etkin) iz.AddToClassList("pk-anahtar--kapali");
            Sabit("pk-topuz", iz);
            var d = Yazi(acik ? "Açık" : "Kapalı", 13, "pk-orta"); d.style.marginTop = 4; sag.Add(d);
            if (etkin) Bagla(r, () => sec(!acik)); else { r.pickingMode = PickingMode.Ignore; r.AddToClassList("pk-basilmaz"); }
        }

        // Üst şeritteki dişli: 44 pt daire. Dişli kodda çizilir (rehber G13): halka, ortada nokta, sekiz diş.
        VisualElement AyarDugme()
        {
            var d = Y("pk-dugme", null); d.AddToClassList("pk-dugme--ikon"); d.name = "Ayarlar"; d.style.marginLeft = 8; d.style.flexShrink = 0;
            var g = Sabit(null, d); g.style.width = 20; g.style.height = 20; g.style.alignItems = Align.Center; g.style.justifyContent = Justify.Center;
            for (int i = 0; i < 4; i++)
            {
                var c = Sabit("pk-disli-dis", g); c.style.rotate = new Rotate(new Angle(45f * i, AngleUnit.Degree));
            }
            Sabit("pk-disli-govde", g);
            Bagla(d, () => { Titresim.Cal(Hap.Hafif, .3f); KatmanTurAc(4, true); });
            return d;
        }
    }
}
