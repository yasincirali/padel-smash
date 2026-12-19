// Kort temaları (yasin 2026-12-10: "Farklı zemin kortlar bulunsun"). Yalnız GÖRÜNÜM: fizik, ölçü ve Core'a dokunmaz.
// Tek tablo: KortView, CevreView ve His (toz/sekme izi) her rengi buradan okur, ışık değerlerini GameRoot uygular.
// Tema 0 "Gece mavi" bugüne kadarki görünümün birebir değerleridir (varsayılan; değiştirme). Kural: top (#d7f23c) ve
// iki takımın kıyafeti (kırık beyaz #f2f4f7 / mercan #e4572e) her zeminde okunur kalmalı, çizgi zeminden ayrışmalı:
// bu yüzden toprak ve sahil zemini "gerçek" rengin bir tık koyusuna çekildi (açık kum topla aynı parlaklığa düşüyordu).
// 2026-12-11: bizim takım konsept kıyafetine geçti (lacivert forma + saha mavisi panel + limon şerit/bant, SporcuView); koyu
// zeminlerde (Gece mavi) okunurluğu ekran turunda bakılmalı: limon şerit ve bant taşıyor, lacivert gövde zemine yakın.
// Tema seçimi kurulumda bir kez: Sec → eski kök Destroy → KortView/CevreView.Build. Karede iş yok.
using UnityEngine;

namespace PadelSmash.Game
{
    public enum CevreTuru { Cam, Palmiye, Tribun }

    public sealed class TemaVeri
    {
        public string Ad;
        // Zemin ve çizgiler.
        public Color Zemin, Cizgi, Cam, Tel, Direk;
        public float ZeminPurus = .05f, DipAlfa = .3f;
        // Zemin dokusu genlikleri (gri tonlu doku; ortalama alınıp malzeme rengine bölünür, renk ailesi bozulmaz).
        public float DokuTaban = .9f, DokuDalga = .06f, DokuLif = .035f, DokuTane = .07f, DokuParlak = .07f;
        // Zemin tozu ve sekme izi (His.cs).
        public Color Toz, Iz;
        // Işık (GameRoot uygular).
        public Color IsikRenk, Ortam, Arkaplan; public float IsikSiddet, GolgeGuc; public Vector3 IsikEuler;
        // Çevre.
        public CevreTuru Tur;
        public Color Cim, Tas, TasAcik, Govde, Yaprak, Yaprak2, Cit, Metal, Ahsap, Lamba;
        public Color Hale, Sicak, Soguk;           // alfa 0 → o parça hiç kurulmaz (gündüz temalarında projektör haleleri yok)
        public bool Deniz; public Color DenizRenk, Kopuk;
        public Color Tribun1, Tribun2, Tribun3, Reklam;   // yalnız Tribun türü
    }

    public static class Tema
    {
        static readonly TemaVeri[] liste = Kur();
        public static int No { get; private set; }
        public static TemaVeri Aktif { get { return liste[No]; } }
        public static int Sayi { get { return liste.Length; } }
        public static string Ad(int i) { return liste[Mathf.Clamp(i, 0, liste.Length - 1)].Ad; }
        public static void Sec(int i) { No = Mathf.Clamp(i, 0, liste.Length - 1); }

        static Color H(string s) { return Kit.Hex(s); }
        static Color A(string s, float a) { var c = Kit.Hex(s); c.a = a; return c; }
        static readonly Color YOK = new Color(0, 0, 0, 0);

        static TemaVeri[] Kur()
        {
            return new[]
            {
                // 0 Gece mavi: bugünkü görünüm (değerler eski KortView/CevreView/GameRoot/His sabitleriyle aynı).
                new TemaVeri {
                    Ad = "Gece mavi", Zemin = H("#1a5fc4"), Cizgi = new Color(.94f, .96f, .97f), Cam = new Color(.75f, .9f, 1f, .13f),
                    Tel = new Color(.85f, .9f, .95f, .55f), Direk = H("#1b2430"),
                    Toz = new Color(.85f, .79f, .63f), Iz = new Color(.02f, .05f, .12f),
                    IsikRenk = H("#eaf1ff"), IsikSiddet = 1.05f, IsikEuler = new Vector3(62, -24, 0), GolgeGuc = .5f, Ortam = H("#3b4a6b"), Arkaplan = H("#050c1c"),
                    Tur = CevreTuru.Cam, Cim = H("#0a1f15"), Tas = H("#171e2e"), TasAcik = H("#222b3f"), Govde = H("#3a2a20"), Yaprak = H("#143823"), Yaprak2 = H("#1a4429"),
                    Cit = H("#0f2a1a"), Metal = H("#1b2430"), Ahsap = H("#6b4a2e"), Lamba = H("#fff1c9"),
                    Hale = new Color(1f, .86f, .55f, .8f), Sicak = new Color(1f, .72f, .32f, .30f), Soguk = new Color(.75f, .88f, 1f, .10f) },
                // 1 Yeşil kulüp: klasik yeşil suni çim, ikindi güneşi (sıcak, alçak ışık), projektör yok.
                new TemaVeri {
                    Ad = "Yeşil kulüp", Zemin = H("#237a45"), Cizgi = H("#f4f1e6"), Cam = new Color(.8f, .95f, .85f, .12f),
                    Tel = new Color(.88f, .92f, .88f, .55f), Direk = H("#26302c"), DokuTane = .075f,
                    Toz = new Color(.78f, .74f, .6f), Iz = new Color(.03f, .12f, .06f),
                    IsikRenk = H("#ffe2b8"), IsikSiddet = 1.15f, IsikEuler = new Vector3(48, -38, 0), GolgeGuc = .55f, Ortam = H("#6b7a66"), Arkaplan = H("#86a9bd"),
                    Tur = CevreTuru.Cam, Cim = H("#2f5f2c"), Tas = H("#7d7567"), TasAcik = H("#9a917f"), Govde = H("#5a4030"), Yaprak = H("#2d6a35"), Yaprak2 = H("#3a7a3f"),
                    Cit = H("#24492c"), Metal = H("#3a4440"), Ahsap = H("#8a6238"), Lamba = H("#f4e9cf"), Hale = YOK, Sicak = YOK, Soguk = YOK },
                // 2 Toprak rengi: kırmızı-kahve suni çim, gün batımı (mercan forma karşı zemin koyu tutuldu).
                new TemaVeri {
                    Ad = "Toprak rengi", Zemin = H("#8f4128"), Cizgi = H("#f1e8dc"), Cam = new Color(1f, .88f, .8f, .12f),
                    Tel = new Color(.92f, .86f, .82f, .55f), Direk = H("#2a1f1c"), DokuTane = .085f, DokuLif = .02f, DokuParlak = .09f,
                    Toz = new Color(.8f, .5f, .35f), Iz = new Color(.2f, .07f, .04f),
                    IsikRenk = H("#ffc79a"), IsikSiddet = 1.1f, IsikEuler = new Vector3(35, -30, 0), GolgeGuc = .6f, Ortam = H("#7a5a58"), Arkaplan = H("#b86447"),
                    Tur = CevreTuru.Cam, Cim = H("#6e4a36"), Tas = H("#a8836a"), TasAcik = H("#bd9a80"), Govde = H("#4a3426"), Yaprak = H("#5a6a30"), Yaprak2 = H("#6b7a38"),
                    Cit = H("#3b2a22"), Metal = H("#2a1f1c"), Ahsap = H("#7a5230"), Lamba = H("#f6dcc0"), Hale = YOK, Sicak = YOK, Soguk = YOK },
                // r16 karesi: sarı top #b88650 kumda zor seçiliyordu; kum bir kademe koyulaştırıldı (#a06f3c), top ve çizgi ayrışsın.
                // 3 Sahil: kum rengi kort, gündüz, palmiye, ufukta deniz bandı, hafif turkuaz cam.
                new TemaVeri {
                    Ad = "Sahil", Zemin = H("#a06f3c"), Cizgi = H("#fffaf0"), Cam = new Color(.7f, .95f, .95f, .16f),
                    Tel = new Color(.95f, .95f, .95f, .5f), Direk = H("#6b7480"), DokuTane = .1f, DokuLif = .01f, DokuParlak = .1f, DipAlfa = .18f,
                    Toz = new Color(.95f, .88f, .7f), Iz = new Color(.3f, .18f, .08f),
                    // İlk render (ekran-sonuc r15): 1.2 ışık + açık ortam kumu beyaza yaktı (zemin soluk sarı, ufuk bembeyaz); ışık ve ortam indirildi.
                    IsikRenk = H("#fff4dc"), IsikSiddet = .8f, IsikEuler = new Vector3(70, -20, 0), GolgeGuc = .5f, Ortam = H("#5d6a78"), Arkaplan = H("#6ec1ea"),
                    Tur = CevreTuru.Palmiye, Cim = H("#c9b384"), Tas = H("#9c7a52"), TasAcik = H("#b99468"), Govde = H("#8a6a4a"), Yaprak = H("#2f8f4a"), Yaprak2 = H("#3da45a"),
                    Cit = H("#c9b48a"), Metal = H("#6b7480"), Ahsap = H("#d8c39a"), Lamba = H("#e8e8e8"), Hale = YOK, Sicak = YOK, Soguk = YOK,
                    Deniz = true, DenizRenk = H("#1fa3c9"), Kopuk = H("#e8f6f8") },
                // 4 Salon: kapalı arena, koyu füme-mor zemin, güçlü spot ışığı, ağaç yerine koyu tribün.
                new TemaVeri {
                    Ad = "Salon", Zemin = H("#3d3550"), Cizgi = H("#f2f0f8"), Cam = new Color(.8f, .8f, 1f, .10f),
                    Tel = new Color(.85f, .85f, .95f, .5f), Direk = H("#14111c"), DokuTane = .05f, DokuDalga = .04f, DokuLif = .02f, DokuParlak = .05f, ZeminPurus = .12f,
                    Toz = new Color(.6f, .58f, .7f), Iz = new Color(.03f, .02f, .08f),
                    IsikRenk = H("#fff4ee"), IsikSiddet = 1.25f, IsikEuler = new Vector3(75, -10, 0), GolgeGuc = .7f, Ortam = H("#2a2640"), Arkaplan = H("#07060d"),
                    Tur = CevreTuru.Tribun, Cim = H("#0d0b14"), Tas = H("#161320"), TasAcik = H("#221d33"), Govde = H("#14111c"), Yaprak = H("#1a1626"), Yaprak2 = H("#241e36"),
                    Cit = H("#1c1830"), Metal = H("#14111c"), Ahsap = H("#3a3150"), Lamba = H("#ffffff"),
                    Hale = new Color(.9f, .92f, 1f, .7f), Sicak = YOK, Soguk = new Color(.85f, .9f, 1f, .14f),
                    Tribun1 = H("#1a1626"), Tribun2 = H("#241e36"), Tribun3 = H("#2e2644"), Reklam = H("#7f5cff") },
            };
        }
    }
}
