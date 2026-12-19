// Ekrandaki raketin temas noktası, vuruş klibi başına (2026-12-12, tur-2 B1/B2; yasin "vuruşlar gerçekçi, raket topa değsin").
// Ölçüm (tur-2-olcum.md §2): yer vuruşları top ~0,70 m'deyken vuruluyor, drive klibinin raketi ise ekranda ~1,5 m'de; vole 1,15 m
// / 1,85 m. Figür ×1,3 çizildiği için (SporcuView BUYUT) fark ekranda daha da büyür. Bu tablo iki yerde aynı kaynaktır:
//  - Görünüm (SporcuView): vuruş/hazırlık klibini topun gerçek yüksekliğine göre seçer, iki klibi yükseklikle harmanlar
//    (alçak top: diz bükülmüş chiquita pozu, yüksek: drive/vole pozu; tek uzuv pozu yok, bütün gövde harmanlanır) ve kalan
//    yatay farkı kök kaydırmasıyla (sınırlı) kapatır.
//  - Core (Mac.Planla, Mac.TemasYakin): planlayıcı ailenin gerçekten ulaştığı yüksekliği yeğler, duruşun yan/ileri mesafesi
//    sabit 0,45/0,25 m yerine klipten gelir, temas beklemesi topu raketin yanında bırakır.
// Sayılar tool/karakter/raket_temas.py çıktısıdır (Resources/karakter/oyuncak_temas.json; FBX'in temas karesi, ekrandaki padel
// raketinin kafa merkezi, model kökünden, ekran metresi). Elle yazılmaz: core_test "dinamik" json ile karşılaştırır, klip
// değişince betik yeniden koşulur ve bu tablo güncellenir. UnityEngine yok; tahsisat yok (tablo statik).
using System;

namespace PadelSmash.Core
{
    public static class KlipTemas
    {
        public struct Klip { public string ad; public float z, yan, ileri; public Klip(string a, float z_, float y_, float i_) { ad = a; z = z_; yan = y_; ileri = i_; } }

        // yan: + gövdenin sağı (forehand), − solu; ileri: + gövdenin önü. Kök (ayak tabanı) z = 0.
        public static readonly Klip[] T =
        {
            new Klip("drive", 1.659f, 0.684f, 1.168f),
            new Klip("bh_drive", 1.33f, -0.979f, 0.825f),
            new Klip("p_chiquita", 0.49f, 0.592f, 1.257f),
            new Klip("p_chiquita_bh", 0.568f, -0.872f, 0.822f),
            new Klip("p_globo", 0.487f, 0.881f, 0.971f),
            new Klip("p_globo_bh", 0.656f, -0.835f, 0.691f),
            new Klip("p_salida", 0.688f, 1.117f, 0.611f),
            new Klip("p_salida_bh", 0.78f, -1.014f, 0.506f),
            new Klip("p_volea", 1.844f, 0.839f, 1.002f),
            new Klip("p_volea_bh", 1.83f, -0.593f, 0.622f),
            new Klip("p_dejada", 1.725f, 0.679f, 1.083f),
            new Klip("p_dejada_bh", 1.686f, -0.678f, 0.768f),
            new Klip("p_bandeja", 2.342f, 0.662f, 0.736f),
            new Klip("p_vibora", 2.213f, 0.951f, 0.654f),
            new Klip("p_remate", 2.306f, 0.455f, 1.055f),
            new Klip("p_bajada", 2.22f, 0.796f, 0.727f),
            new Klip("p_alto_bh", 2.337f, -0.722f, 0.431f),
            new Klip("p_servis", 0.533f, 0.695f, 0.989f),
        };
        const int DRIVE = 0, BH_DRIVE = 1, CHIQ = 2, CHIQ_BH = 3, GLOBO = 4, GLOBO_BH = 5, SALIDA = 6, SALIDA_BH = 7, VOLEA = 8, VOLEA_BH = 9,
                  DEJADA = 10, DEJADA_BH = 11, BANDEJA = 12, VIBORA = 13, REMATE = 14, BAJADA = 15, ALTO_BH = 16, SERVIS = 17;

        // Yer vuruşu bu yükseklikten (sekmiş top) yukarıda baş üstü inen vuruşla alınır (bajada klibi): drive klibinin raketi 1,66 m'de.
        public const float YER_UST = 1.9f;
        // Duvar çıkışı (salida) klibi bu yükseklikten yukarıda bajada'ya geçer.
        public const float SALIDA_UST = 1.7f;

        // Seçim: vuruş türü, el (ters = backhand), cam sonrası mı ve topun temas yüksekliği → iki klip (alt, üst) ve harman payı w
        // (0 = yalnız alt, 1 = yalnız üst). Tek klipli ailede alt == üst. Görünüm ve core_test aynı fonksiyonu kullanır.
        public static void Sec(Vurus v, bool ters, bool duvar, float z, out int alt, out int ust, out float w)
        {
            w = 0; alt = ust = -1;
            switch (v)
            {
                case Vurus.Servis: alt = ust = SERVIS; return;
                case Vurus.Bandeja: alt = ust = ters ? ALTO_BH : BANDEJA; return;
                case Vurus.Vibora: alt = ust = ters ? ALTO_BH : VIBORA; return;
                case Vurus.Remate: alt = ust = ters ? ALTO_BH : REMATE; return;
                case Vurus.Bajada: alt = ust = ters ? ALTO_BH : BAJADA; return;
                case Vurus.Volea: case Vurus.Blok: alt = ters ? CHIQ_BH : CHIQ; ust = ters ? VOLEA_BH : VOLEA; break;
                case Vurus.Dejada: alt = ters ? CHIQ_BH : CHIQ; ust = ters ? DEJADA_BH : DEJADA; break;
                default:   // Drive, Sert, Globo, Chiquita
                    if (duvar && (v == Vurus.Drive || v == Vurus.Sert || v == Vurus.Globo))
                    { if (z > SALIDA_UST) alt = ust = ters ? ALTO_BH : BAJADA; else alt = ust = ters ? SALIDA_BH : SALIDA; return; }
                    if (z > YER_UST) { alt = ust = ters ? ALTO_BH : BAJADA; return; }
                    alt = v == Vurus.Globo ? (ters ? GLOBO_BH : GLOBO) : (ters ? CHIQ_BH : CHIQ);
                    ust = ters ? BH_DRIVE : DRIVE; break;
            }
            float a = T[alt].z, b = T[ust].z;
            w = b - a > .05f ? Clamp01((z - a) / (b - a)) : 1;
        }

        // Harmanlanmış raket teması (gövde çerçevesi): yükseklik, yan, ileri. Harman doğrusal kabul edilir (iki pozun ara pozu);
        // gerçek raketin yeri ekran turunda ölçülür (EkranTuru "temas_mesafe").
        public static void Nokta(int alt, int ust, float w, out float z, out float yan, out float ileri)
        {
            var A = T[alt]; var B = T[ust];
            z = A.z + (B.z - A.z) * w; yan = A.yan + (B.yan - A.yan) * w; ileri = A.ileri + (B.ileri - A.ileri) * w;
        }

        public static void Nokta(Vurus v, bool ters, bool duvar, float z, out float kz, out float yan, out float ileri)
        {
            int a, b; float w; Sec(v, ters, duvar, z, out a, out b, out w); Nokta(a, b, w, out kz, out yan, out ileri);
        }

        // Ailenin raketinin ulaşabildiği yükseklik aralığı (planlayıcı için): topun bu aralığın dışında kalan payı (m).
        public static float AralikDisi(Vurus v, bool ters, bool duvar, float z)
        {
            int a, b; float w; Sec(v, ters, duvar, z, out a, out b, out w);
            float lo = Math.Min(T[a].z, T[b].z), hi = Math.Max(T[a].z, T[b].z);
            return z < lo ? lo - z : z > hi ? z - hi : 0;
        }

        // Görünümün kök kaydırması (SporcuView.Kaydirma): klip harmanından kalan farkı gövdeyi kaydırarak kapatır. Sınırlar: yatayda
        // en çok KAYMA_AZAMI (ayak kilidi bunu adımla taşır; daha fazlası "kayan figür" okunur), baş üstü vuruşta en çok SICRA_AZAMI
        // yukarı (sıçrayarak smaç; Erisim zaten 2,9 m'ye kadar "sıçrayarak" alır). Alçak topa kök indirilmez (diz pozu harmandan gelir).
        // Değerler tahmin [T], cihazda bakılacak; core_test aynı sınırlarla "kök kaydırmalı" raket–top uzaklığını ölçer.
        public const float KAYMA_AZAMI = .45f, SICRA_AZAMI = .35f;
        public static bool SicrarMi(Vurus v, float z) { return z > YER_UST - .1f && (v == Vurus.Bandeja || v == Vurus.Vibora || v == Vurus.Remate || v == Vurus.Bajada || v == Vurus.Drive || v == Vurus.Sert || v == Vurus.Globo); }

        static float Clamp01(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    }
}
