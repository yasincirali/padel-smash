// Ayak kayması ölçümü (2026-12-10; yasin ilk TestFlight: "Hareketler zemine göre değil, kayıyor zeminde").
// Core bot maçı (dört YZ, 60 Hz) oynatılır; her karede her sporcu için SporcuView'un klip seçimi taklit edilir ve yerdeki ayağın
// dünyadaki hızı tahmin edilir: ayak işi klibinde "kökün gerçek hızı − klibin o fazda ayağı geriye taşıdığı hız" (gövde/bacak
// çerçevesinde), yerinde klipte (hazırlık, vuruş, split, servis, bekleyiş) kökün hızının tamamı. Ayak kilidi (IK) sayılmaz:
// sayı kilidin karşılaması gereken HAM kaymadır. İki kural yan yana: ESKİ (2026-12-09 SporcuView, BUYUT düzeltmesi dahil) ve
// YENİ (2026-12-10 AyakIsi). Yeni kural SporcuView.AyakIsi'nin kopyasıdır; orası değişirse burası da (Birdie GecisOlc kalıbı).
// Eksen ve döngü boyu: karakter.py eksenleri + json adim × 1,75 × 1,3 (Unity'de FBX'ten ölçülür; aynı olmalı).
// Kullanım: dotnet run --project tool/ayak_olc [-- <maç sayısı>]
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using PadelSmash.Core;

namespace PadelSmash.AyakOlc
{
    class Klip { public int first, last, poses, hitK; public float adim; }

    static class Program
    {
        const float OLCEK = 1.75f, BUYUT = 1.3f, FPS = 30f, TUR_MAX = 4.2f;
        static readonly Dictionary<string, Klip> K = new Dictionary<string, Klip>();
        public static float Uzunluk(string k) { Klip c; return K.TryGetValue(k, out c) ? (c.last - c.first) / FPS : .7f; }
        public static float TemasT(string k) { Klip c; if (!K.TryGetValue(k, out c) || c.poses < 2) return .3f; return (c.last - c.first) / FPS * c.hitK / (c.poses - 1f); }
        public static bool Var(string k) { return K.ContainsKey(k); }
        public static float Boy(string k) { Klip c; return K.TryGetValue(k, out c) && c.adim > 0 ? c.adim * OLCEK * BUYUT : 1.3f; }
        public static void Eksen(string c, out float yan, out float ileri)
        {
            yan = ileri = 0;
            if (c == "chasse_r" || c == "kros_r" || c == "geri_r") yan = 1; else if (c == "chasse_l" || c == "kros_l" || c == "geri_l") yan = -1;
            else if (c == "fwd" || c == "run") ileri = 1; else ileri = -1;
        }
        public static string VurusKlibi(Vurus v, bool ters, bool duvar)
        {
            switch (v)
            {
                case Vurus.Servis: return "p_servis";
                case Vurus.Drive: case Vurus.Sert: return duvar ? (ters ? "p_salida_bh" : "p_salida") : ters ? "bh_drive" : "drive";
                case Vurus.Globo: return duvar ? (ters ? "p_salida_bh" : "p_salida") : ters ? "p_globo_bh" : "p_globo";
                case Vurus.Volea: case Vurus.Blok: return ters ? "p_volea_bh" : "p_volea";
                case Vurus.Bandeja: return ters ? "bh_over" : "p_bandeja";
                default: return ters ? "bh_drive" : "drive";
            }
        }

        // Kategoriler: 0 ayak işi, 1 hazırlık, 2 vuruş, 3 split, 4 servis duruşu, 5 bekleyiş
        static readonly string[] KAT = { "ayak işi", "hazırlık", "vuruş", "split", "servis", "bekleyiş" };
        class Sayac
        {
            public double sure, hareketSure, kayYol, kayHizli, cokTur, ayakSure; public readonly double[] katYol = new double[6], katSure = new double[6];
            public void Yaz(string ad)
            {
                Console.WriteLine("  " + ad + ": hareketli karede ort. ham kayma " + (kayYol / Math.Max(1e-9, hareketSure)).ToString("0.00") + " m/s, > 0,3 m/s karelerin %"
                    + (100 * kayHizli / Math.Max(1e-9, hareketSure)).ToString("0") + ", ayak işinde > " + TUR_MAX + " döngü/sn %" + (100 * cokTur / Math.Max(1e-9, ayakSure)).ToString("0"));
                string s = "    kayma yolunun dağılımı:"; for (int i = 0; i < 6; i++) s += " " + KAT[i] + " %" + (100 * katYol[i] / Math.Max(1e-9, kayYol)).ToString("0") + " (" + (katSure[i] / 60).ToString("0.0") + " dk)";
                Console.WriteLine(s);
            }
        }

        static int Main(string[] a)
        {
            string kok = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
            string js = Path.Combine(kok, "unity/PadelSmash/Assets/PadelSmash/Resources/karakter/oyuncak_clips.json");
            if (!File.Exists(js)) js = Path.Combine(Directory.GetCurrentDirectory(), "unity/PadelSmash/Assets/PadelSmash/Resources/karakter/oyuncak_clips.json");
            using (var d = JsonDocument.Parse(File.ReadAllText(js)))
                foreach (var c in d.RootElement.GetProperty("clips").EnumerateArray())
                {
                    var k = new Klip { first = c.GetProperty("first").GetInt32(), last = c.GetProperty("last").GetInt32(), poses = c.GetProperty("poses").GetInt32() };
                    JsonElement e; if (c.TryGetProperty("hitK", out e) && e.ValueKind == JsonValueKind.Number) k.hitK = e.GetInt32();
                    if (c.TryGetProperty("adim", out e) && e.ValueKind == JsonValueKind.Number) k.adim = e.GetSingle();
                    K[c.GetProperty("name").GetString()] = k;
                }
            int n = a.Length > 0 ? int.Parse(a[0]) : 12;
            var eski = new Sayac(); var yeni = new Sayac();
            for (int m = 0; m < n; m++)
            {
                var mac = new Mac(new MacAyar { tohum = 300u + (uint)m, insanBot = true, kolay = true, ortakBeceri = .6f, rakipBeceri = .6f, insanBeceri = .6f, ilkServis = m % 2 });
                var ys = new Yeni[4]; var px = new float[4]; var py = new float[4];
                for (int i = 0; i < 4; i++) { ys[i] = new Yeni { sag = mac.s[i].taraf == 0 ? 1 : -1 }; px[i] = mac.s[i].x; py[i] = mac.s[i].y; }
                const float dt = 1f / 60f;
                for (int kare = 0; kare < 60 * 60 * 30 && mac.faz != Faz.Bitti; kare++)
                {
                    mac.Guncelle(dt); mac.OlaylariBosalt();
                    for (int i = 0; i < 4; i++)
                    {
                        var s = mac.s[i]; float rx = (s.x - px[i]) / dt, ry = (s.y - py[i]) / dt; px[i] = s.x; py[i] = s.y;
                        bool isin = rx * rx + ry * ry > 144; if (isin) rx = ry = 0;
                        float v = MathF.Sqrt(rx * rx + ry * ry); int sag = mac.s[i].taraf == 0 ? 1 : -1;
                        float kalan = s.hazirT > 0 ? s.hazirT - mac.saat : -1; bool hazirlik = kalan > 0 && mac.alan == i && mac.faz == Faz.Ralli;
                        float tt = hazirlik ? TemasT(VurusKlibi(s.hazir == Vurus.Bandeja ? Vurus.Bandeja : s.hazir == Vurus.Volea ? Vurus.Volea : Vurus.Drive, (mac.planX - s.x) * sag < 0, mac.planDuvar)) : 0;
                        bool hz = hazirlik && kalan <= tt, ustten = mac.alan == i && (s.hazir == Vurus.Bandeja || s.hazir == Vurus.Vibora || s.hazir == Vurus.Remate);
                        // ---- ESKİ ----
                        {
                            float hiz = MathF.Sqrt(s.vx * s.vx + s.vy * s.vy); int kat; float kay;
                            if (s.sw > 0) kat = 2; else if (hz) kat = 1; else if (mac.faz == Faz.ServisBekle && i == mac.servisci) kat = 4;
                            else if (s.split > .05f && hiz < 1.2f) kat = 3; else if (hiz > .45f) kat = 0; else kat = 5;
                            if (kat == 0)
                            {
                                float yx = s.vx * sag, yy = s.vy * sag; string geri = !ustten ? "p_geri_" : "back_";
                                string ad = MathF.Abs(yx) > MathF.Abs(yy) * 1.2f ? (yx > 0 ? "chasse_r" : "chasse_l") : yy > 0 ? "run" : geri + (yx > 0 ? "r" : "l");
                                float ex, ez; Eksen(ad, out ex, out ez);
                                float fx = rx * sag - ex * hiz, fz = ry * sag - ez * hiz; kay = MathF.Sqrt(fx * fx + fz * fz);
                                eski.ayakSure += dt; if (hiz / Boy(ad) > TUR_MAX) eski.cokTur += dt;
                            }
                            else kay = v;
                            Say(eski, kat, kay, v, dt);
                        }
                        // ---- YENİ ----
                        {
                            var y = ys[i]; float k = s.sw > 0 ? 0 : hazirlik ? Smooth((kalan - .2f) / (.45f - .2f)) : 1;
                            y.Adim(rx, ry, isin, dt, k, ustten);
                            int kat; bool altIzin = false;
                            if (s.sw > 0) { kat = 2; altIzin = s.vurus != Vurus.Servis; }
                            else if (hz) { kat = 1; altIzin = true; }
                            else if (mac.faz == Faz.ServisBekle && i == mac.servisci && !y.yuru) kat = 4;
                            else if (s.split > .05f && y.vAn < .7f) kat = 3;
                            else if (y.yuru && y.ayakKlip != null) kat = 0;
                            else kat = 5;
                            float hedefAlt = (altIzin || kat == 0) && y.yuru && y.ayakKlip != null ? Smooth((y.vAn - .3f) / (.9f - .3f)) : 0;
                            y.altW += (hedefAlt - y.altW) * (1 - MathF.Exp(-dt * 14)); if (y.altW < .01f && hedefAlt == 0) y.altW = 0;
                            float loco = y.KlipKayma(rx, ry), kay = kat == 0 ? loco : y.altW * loco + (1 - y.altW) * v;
                            if (kat == 0) { yeni.ayakSure += dt; if (y.tur > TUR_MAX - 1e-3f) yeni.cokTur += dt; }
                            Say(yeni, kat, kay, v, dt);
                        }
                    }
                }
            }
            Console.WriteLine("Ayak kayması (kilit öncesi, " + n + " bot maçı, 4 sporcu, 60 Hz):");
            eski.Yaz("ESKİ"); yeni.Yaz("YENİ");
            return 0;
        }
        static void Say(Sayac c, int kat, float kay, float v, float dt)
        {
            c.sure += dt; c.katSure[kat] += dt;
            if (v < .05f) return;
            c.hareketSure += dt; c.kayYol += kay * dt; c.katYol[kat] += kay * dt; if (kay > .3f) c.kayHizli += dt;
        }
        public static float Smooth(float u) { u = Math.Max(0, Math.Min(1, u)); return u * u * (3 - 2 * u); }
    }

    // SporcuView.AyakIsi kopyası (2026-12-10): sabitler ve dallar birebir.
    class Yeni
    {
        const float YURU_GIR = .45f, YURU_CIK = .25f, YURU_BEKLE = .12f, KOSU_GIR = 3.0f, KOSU_CIK = 2.5f, KROS_GIR = 2.6f, KROS_CIK = 2.1f, GERI_GIR = .42f, GERI_CIK = .26f, TUR_MAX = 4.2f;
        const float DON_ON = 60, DON_PAY = 8, DON_ARKA = 35, DON_V0 = .9f, DON_V1 = 1.8f, DON_HIZ = 18, DON_AZAMI = 900, DON_KALCA = 60, TERS_V = 1.5f, AYAK_KALIS = .05f;
        public int sag; public float svx, svy, vAn, yuruAltT, ayakSure, adayT, donus, donusAyak, altW, faz, tur; public bool yuru; int donSektor; public string ayakKlip, adayAd;
        static string Aile(string c) { return c == "run" ? "fwd" : c == "kros_r" || c == "geri_r" ? "chasse_r" : c == "kros_l" || c == "geri_l" ? "chasse_l" : c == "p_geri_r" ? "back_r" : c == "p_geri_l" ? "back_l" : c; }
        static string YonKlibi(float gy, float gi) { return Math.Abs(gy) > Math.Abs(gi) * 1.15f ? (gy > 0 ? "chasse_r" : "chasse_l") : gi > 0 ? "fwd" : (gy >= 0 ? "back_r" : "back_l"); }
        static void GovdeCerceve(float yan, float ileri, float don, out float gy, out float gi) { float r = don * MathF.PI / 180, c = MathF.Cos(r), sn = MathF.Sin(r); gy = yan * c - ileri * sn; gi = yan * sn + ileri * c; }
        float DonusHedef(float th)
        {
            float a = Math.Abs(th); int sk = donSektor, yn = th > 0 ? 1 : -1;
            if (sk == 0) { if (a > DON_ON + DON_PAY) sk = yn; } else if (a < DON_ON - DON_PAY) sk = 0; else if (a < 180 - DON_ARKA) sk = yn;
            donSektor = sk; if (sk == 0) return th;
            float h = sk > 0 ? th - 90 : th + 90; if (h > 180) h -= 360; else if (h < -180) h += 360; return Math.Max(-90, Math.Min(90, h));
        }
        static float Cl(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
        public void Adim(float rx, float ry, bool isin, float dt, float k, bool ustten)
        {
            tur = 0;
            if (isin) { svx = svy = vAn = 0; yuru = false; ayakKlip = null; faz = 0; donus = donusAyak = 0; donSektor = 0; return; }
            float a = 1 - MathF.Exp(-dt / .12f); svx += (rx - svx) * a; svy += (ry - svy) * a;
            vAn = MathF.Sqrt(rx * rx + ry * ry); float sp = MathF.Sqrt(svx * svx + svy * svy);
            if (yuru && vAn <= YURU_CIK) yuruAltT += dt; else yuruAltT = 0;
            yuru = yuru ? yuruAltT < YURU_BEKLE : vAn > YURU_GIR;
            float yan = rx * sag, ileri = ry * sag, syan = svx * sag, sileri = svy * sag, hedef = 0;
            if (yuru && sp > .05f) hedef = DonusHedef(MathF.Atan2(syan, sileri) * 180 / MathF.PI) * Program.Smooth((vAn - DON_V0) / (DON_V1 - DON_V0));
            else if (!yuru) donSektor = 0;
            float e = 1 - MathF.Exp(-dt * DON_HIZ), dm = DON_AZAMI * dt;
            donus += Cl((hedef * k - donus) * e, -dm, dm); donusAyak += Cl((hedef - donusAyak) * e, -dm, dm); donusAyak = Cl(donusAyak, donus - DON_KALCA, donus + DON_KALCA);
            bool donuyor = Math.Abs(hedef - donusAyak) > 10;
            if (!yuru) { ayakKlip = null; faz = 0; ayakSure = 0; adayT = 0; return; }
            float gy, gi, sy, si, ex, ez; GovdeCerceve(yan, ileri, donusAyak, out gy, out gi); GovdeCerceve(syan, sileri, donusAyak, out sy, out si);
            float yol = vAn; if (ayakKlip != null) { Program.Eksen(ayakKlip, out ex, out ez); yol = gy * ex + gi * ez; }
            string aday = YonKlibi(sy, si);
            bool ters = ayakKlip != null && yol < -.3f * vAn && vAn > TERS_V; if (ters) aday = YonKlibi(gy, gi);
            bool kosu = ayakKlip == "run", kros = ayakKlip == "kros_r" || ayakKlip == "kros_l", geri = ayakKlip == "geri_r" || ayakKlip == "geri_l";
            bool geriYon = donSektor != 0 && sileri < -(geri ? GERI_CIK : GERI_GIR) * sp && vAn > DON_V0;
            if (aday == "chasse_r" || aday == "chasse_l")
            {
                if (geriYon && Program.Var("geri_r")) aday = aday == "chasse_r" ? "geri_r" : "geri_l";
                else if (vAn > (kros ? KROS_CIK : KROS_GIR) && Program.Var("kros_r")) aday = aday == "chasse_r" ? "kros_r" : "kros_l";
            }
            else if (aday == "fwd") { if (vAn > (kosu ? KOSU_CIK : KOSU_GIR) || !Program.Var("fwd")) aday = "run"; }
            else if (!ustten && Program.Var("p_geri_r")) aday = aday == "back_r" ? "p_geri_r" : "p_geri_l";
            if (ayakKlip == null) ayakKlip = aday;
            ayakSure += dt;
            if (aday != ayakKlip && (Aile(aday) == Aile(ayakKlip) || (ters || donuyor) && ayakSure >= AYAK_KALIS)) { ayakKlip = aday; adayT = 0; ayakSure = 0; }
            if (aday != ayakKlip) { adayT = (adayAd == aday ? adayT : 0) + dt; adayAd = aday; if (adayT > .18f) { ayakKlip = aday; adayT = 0; ayakSure = 0; } } else adayT = 0;
            Program.Eksen(ayakKlip, out ex, out ez); yol = gy * ex + gi * ez; float boy = Program.Boy(ayakKlip);
            tur = Cl(yol / boy, -TUR_MAX, TUR_MAX); faz += tur * dt; faz -= MathF.Floor(faz); tur = Math.Abs(tur);
        }
        // Bacak çerçevesinde: kökün hızı − klibin ayağı geriye taşıdığı hız (eksen × tur × boy).
        public float KlipKayma(float rx, float ry)
        {
            if (!yuru || ayakKlip == null) return MathF.Sqrt(rx * rx + ry * ry);
            float gy, gi, ex, ez; GovdeCerceve(rx * sag, ry * sag, donusAyak, out gy, out gi); Program.Eksen(ayakKlip, out ex, out ez);
            float yol = gy * ex + gi * ez, boy = Program.Boy(ayakKlip), t = Cl(yol / boy, -TUR_MAX, TUR_MAX) * boy;
            float fx = gy - ex * t, fz = gi - ez * t; return MathF.Sqrt(fx * fx + fz * fz);
        }
    }
}
