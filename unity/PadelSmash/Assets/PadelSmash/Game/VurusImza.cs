// Vuruş imzası tablosu (2026-12-10, yasin TestFlight 1 sonrası: "Vuruş hissi çok önemli; kesme, backhand, drop, slice, smash
// vuruşları ayırt edebilmeliyiz", "Arcade olabilmeli"). Her vuruş türü + el (forehand / ters el) için TEK satır: ses tınısı,
// titreşim deseni, vuruş duraklaması (hit-stop) ve görsel (halka, parlama, iz). Üç kanal aynı satırdan okunur ki bir vuruşun
// sesi "kesik" derken izi "sert" demesin. Sfx sesi bu satırdan sentezler, His titreşim/duraklama/görseli buradan alır.
// Ses ilkesi: padel raketi telli değil, delikli dolu (EVA/köpük) yüzdür: tel "ping"i yok, kuru "pop/toc" var. Gövde rezonansı
// 300–650 Hz kısa sönümlü sinüs + yüzey tıkı (bant gürültü) + kesik vuruşlarda yüzeyi sıyıran "fırça" gürültüsü + smaçta alttan
// gümbürtü ve üstten çatlama. Ters el aynı ailenin biraz daha boğuk ve pes hâli (aşağıda TERS_* çarpanları).
// Duraklama ms'leri insan vuruşu içindir; rakip/ortak vuruşunda His RAKIP_DURAK ile kısaltır, hareketi azaltta hiç yoktur.
using UnityEngine;
using VT = PadelSmash.Core.Vurus;

namespace PadelSmash.Game
{
    // Titreşim üreteci türleri (iOS UIImpactFeedbackGenerator stilleri; Titresim.cs ve PadelTitresim.mm ile aynı sıra).
    public enum Hap { Yok = 0, Hafif = 1, Orta = 2, Agir = 3, Sert = 4, Yumusak = 5 }

    public struct VurusImza
    {
        // ---- ses (Sfx.ImzaSesi) ----
        public float govdeHz, govdeSonum;   // raket gövdesi rezonansı (Hz) ve üstel sönüm (1/sn); büyük sönüm = kısa, kuru
        public float kismiOran, kismiKazanc; // ikinci kısmi: oran 1,5 civarı "oyuk" (lob), 2,4+ "dolu" (drive)
        public float tikHz, tikKazanc, tikSonum; // yüz tıkı: bant gürültü merkezi, kazanç, sönüm
        public float firca, fircaHz0, fircaHz1, fircaSonum; // kesik vuruşun sıyırması: kazanç, merkez frekans süpürmesi, sönüm
        public float gum, catla;            // smaç katmanları: alt gümbürtü (110 → 48 Hz) ve tiz çatlama
        public float sure, ses;             // klip süresi (sn) ve çalma kazancı (0..1)
        // ---- titreşim ----
        public Hap hap; public float hapSiddet; public Hap hap2; public int hap2Ms;   // hap2: smaçta ikinci darbe (çift vuruş)
        // ---- duraklama ve kamera ----
        public int durakMs; public float sarsinti;   // sarsıntı: kamera genliği (m)
        // ---- görsel ----
        public float halka; public Color renk; public bool cift;   // halka çapı (m), renk, çift halka (smaç)
        public float izGenislik, izSure;                           // top izi genişliği (m) ve ömrü (sn)
    }

    public static class Imza
    {
        // Ters el (2026-12-10): aynı aile, gövde %9 pes, tık %15 boğuk, çatlama %30 az, ses %8 kısık; titreşim bir tık hafif.
        // Fark bilerek küçük: oyuncu ayrı vuruş değil, aynı vuruşun "öbür eli" olduğunu duymalı.
        const float TERS_GOVDE = .91f, TERS_TIK = .85f, TERS_CATLA = .7f, TERS_SES = .92f, TERS_HAP = .88f, TERS_HALKA = .95f;

        static readonly VurusImza[] T = Kur();
        public static int Sayi { get { return T.Length; } }
        public static int Indeks(VT v, bool ters) { int i = (int)v; if (i <= 0 || i >= 13) i = (int)VT.Drive; return i * 2 + (ters ? 1 : 0); }
        public static VurusImza Al(VT v, bool ters) { return T[Indeks(v, ters)]; }
        public static VurusImza AlIndeks(int i) { return T[i]; }

        static VurusImza[] Kur()
        {
            var on = new VurusImza[13];
            Color sicak = Kit.Hex("#fff4c2"), turuncu = Kit.Hex("#ffb347"), kesik = Kit.Hex("#7fe3ff"), vibora = Kit.Hex("#a6b8ff"),
                  smac = Kit.Hex("#ff5a36"), lob = Kit.Hex("#e6efff"), drop = Kit.Hex("#a8e8ff"), bajada = Kit.Hex("#ff8a3d"), blok = Kit.Hex("#d8f6ff");
            // Servis: hafif kesik (spin −60), orta dolu pop.
            on[(int)VT.Servis] = S(520, 55, 2.4f, .25f, 2600, .5f, 400, .15f, 3000, 1800, 60, 0, 0, .16f, .8f, Hap.Orta, .7f, 0, 0, sicak, .5f, .05f, .14f);
            // Drive: referans "pop": dolu gövde, net tık, fırça yok.
            on[(int)VT.Drive] = S(480, 50, 2.3f, .3f, 2400, .6f, 380, 0, 0, 0, 0, 0, 0, .17f, .85f, Hap.Orta, .8f, 0, 0, sicak, .55f, .055f, .15f);
            // Sert (düz sert): daha parlak tık, biraz gümbürtü ve çatlama, kısa duraklama; iz sıcak turuncu.
            on[(int)VT.Sert] = S(450, 45, 2.2f, .35f, 3000, .85f, 300, 0, 0, 0, 0, .35f, .25f, .2f, 1f, Hap.Agir, .8f, 28, 0, turuncu, .75f, .07f, .2f);
            // Chiquita: yumuşak, kısa, alçak; ayağa düşen top.
            on[(int)VT.Chiquita] = S(560, 70, 2.5f, .2f, 2200, .35f, 500, .1f, 2500, 1500, 90, 0, 0, .12f, .6f, Hap.Hafif, .6f, 0, 0, sicak, .35f, .04f, .1f);
            // Globo (lob): oyuk ve yumuşak: düşük gövde, uzun sönüm, kısmi 1,5 (kutu gibi oyuk), cılız tık; iz uzun ve soluk.
            on[(int)VT.Globo] = S(360, 30, 1.5f, .35f, 1500, .25f, 350, 0, 0, 0, 0, 0, 0, .22f, .65f, Hap.Yumusak, .6f, 0, 0, lob, .4f, .045f, .22f);
            // Volea: sıkı tık: yüksek gövde, çok hızlı sönüm, keskin yüz tıkı, az fırça (kesik vole).
            on[(int)VT.Volea] = S(640, 90, 2.6f, .2f, 3400, .9f, 700, .12f, 4000, 2500, 120, 0, 0, .1f, .8f, Hap.Sert, .75f, 0, 0, Kit.Hex("#bff3ff"), .45f, .045f, .12f);
            // Dejada (drop): yumuşak, pes, kısa; tık neredeyse yok, kısa sıyırma. Duraklama yok (yumuşak vuruş).
            on[(int)VT.Dejada] = S(300, 85, 2f, .15f, 1300, .15f, 600, .25f, 1800, 900, 70, 0, 0, .1f, .45f, Hap.Yumusak, .45f, 0, 0, drop, .25f, .03f, .1f);
            // Bandeja: fırçalı, kısa: belirgin sıyırma 4,2 → 1,6 kHz; iz ince ve soğuk mavi.
            on[(int)VT.Bandeja] = S(430, 75, 2.3f, .2f, 2200, .4f, 550, .7f, 4200, 1600, 32, 0, 0, .17f, .78f, Hap.Orta, .7f, 22, 0, kesik, .55f, .035f, .2f);
            // Víbora: bandejadan sert ve "kamçılı": daha geniş sıyırma süpürmesi, biraz gümbürtü; iz mor-mavi ve uzun (yan dönüş).
            on[(int)VT.Vibora] = S(470, 70, 2.4f, .25f, 2800, .6f, 450, .85f, 5200, 1400, 26, .15f, 0, .19f, .9f, Hap.Sert, .9f, 34, 0, vibora, .65f, .04f, .24f);
            // Remate (smaç): en gür: dolu gövde + alt gümbürtü + tiz çatlama; çift titreşim, en uzun duraklama, kamera sarsıntısı, çift halka.
            on[(int)VT.Remate] = S(400, 40, 2.2f, .4f, 3600, 1f, 260, 0, 0, 0, 0, 1f, .9f, .28f, 1f, Hap.Agir, 1f, 72, .07f, smac, 1.1f, .1f, .3f);
            on[(int)VT.Remate].hap2 = Hap.Sert; on[(int)VT.Remate].hap2Ms = 55; on[(int)VT.Remate].cift = true;
            // Bajada: camdan dönen topa inen sert vuruş; smaçın küçük kardeşi.
            on[(int)VT.Bajada] = S(430, 45, 2.2f, .35f, 3200, .8f, 300, .2f, 3500, 2000, 50, .5f, .45f, .22f, .95f, Hap.Agir, .85f, 40, .03f, bajada, .8f, .08f, .24f);
            // Blok: fileye yakın kısa itiş: çok kısa, sıkı, orta tık.
            on[(int)VT.Blok] = S(540, 95, 2.5f, .2f, 2600, .5f, 650, .05f, 3000, 2000, 120, 0, 0, .09f, .6f, Hap.Sert, .55f, 0, 0, blok, .35f, .035f, .1f);
            on[0] = on[(int)VT.Drive];

            var t = new VurusImza[26];
            for (int i = 0; i < 13; i++)
            {
                t[i * 2] = on[i];
                var b = on[i];
                b.govdeHz *= TERS_GOVDE; b.tikHz *= TERS_TIK; b.catla *= TERS_CATLA; b.ses *= TERS_SES; b.hapSiddet *= TERS_HAP; b.halka *= TERS_HALKA;
                b.fircaHz0 *= TERS_TIK; b.fircaHz1 *= TERS_TIK;
                t[i * 2 + 1] = b;
            }
            return t;
        }

        static VurusImza S(float govdeHz, float govdeSonum, float kismiOran, float kismiKazanc, float tikHz, float tikKazanc, float tikSonum,
            float firca, float fircaHz0, float fircaHz1, float fircaSonum, float gum, float catla, float sure, float ses,
            Hap hap, float hapSiddet, int durakMs, float sarsinti, Color renk, float halka, float izGenislik, float izSure)
        {
            return new VurusImza
            {
                govdeHz = govdeHz, govdeSonum = govdeSonum, kismiOran = kismiOran, kismiKazanc = kismiKazanc, tikHz = tikHz, tikKazanc = tikKazanc,
                tikSonum = tikSonum, firca = firca, fircaHz0 = fircaHz0, fircaHz1 = fircaHz1, fircaSonum = fircaSonum, gum = gum, catla = catla,
                sure = sure, ses = ses, hap = hap, hapSiddet = hapSiddet, durakMs = durakMs, sarsinti = sarsinti, renk = renk, halka = halka,
                izGenislik = izGenislik, izSure = izSure
            };
        }
    }
}
