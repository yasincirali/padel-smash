// PADEL NOTU (2026-12-08, yasin: "kutularla değil, free karakterlerle ilerleyelim"): bu dosya ve Resources/karakter/oyuncak.*
// Birdie Smash'ten kopyadır (kendi üretimimiz; taban ağ MakeHuman CC0, pozlar tool/karakter ile bizim). Forma desen UV'si
// alınmadı (padelde forma şimdilik düz renk). Aşağıdaki yorumlar Birdie'nin karar kaydıdır, içe aktarma ayarları aynıdır.
// Karakter FBX içe aktarımı (Resources/karakter/<model>.fbx: oyuncak = KayKit Rogue, rocketbox = Sports_Male_04):
// Legacy animasyon, anahtar azaltma (aşağıda 2026-11-12). Yeniden örnekleme AÇIK (2026-10-26, Unity ekran turu r8): kapalıyken Unity
// FBX'in Euler eğrilerini bileşen bileşen ara-değerliyor; Rocketbox (Biped) köprücük/kol açıları ±180° sınırında
// olduğundan anahtarlar arasında kollar başın arkasına savruluyordu (Blender'da aynı karede eller göğüs hizasında).
// Örnekleme her kareyi FBX SDK ile doğru sırada çözüp kuaterniyona çevirir; anahtar karelerde değer aynı kalır.
// Klipler tool/karakter/unity_fbx.py'nin yazdığı <model>_clips.json'daki kare aralıklarından bölünür.
// Malzeme içe alınır (gömülü doku, InPrefab): deri modellerin yüz/saç dokusu modelin kendisinden gelir; PlayerView
// yalnız forma/çerçeve parçalarını boyar. Eski tek renkli prototipte (oyuncu.fbx) malzeme kapalıydı, gerek kalmadı.
// 2026-11-12 (model thread, bellek): animasyon sıkıştırması Off → KeyframeReduction, hata payları 0.2 (Unity varsayılanı 0.5).
// Off'ta yeniden örneklenmiş 33 klip × 933 kare × 53 kemik × 10 kanal (konum/dönüş/ölçek) sabit olsa bile her karede saklanıyordu:
// model başına ~8 MB eğri; maçta 4 figür farklı tip FBX'i yükleyebildiği için ~30 MB. Kemiklerin çoğunda konum ve ölçek sabit,
// azaltma onları iki anahtara indirir; dönüşte 0.2° sınırı kol zincirinde raket ucunda ~1–2 cm eder (erişim IK p90 0.15 m'nin altında).
// Örnekleme açık kalır (Euler sınırı sorunu yukarıda); azaltma örneklenmiş kuaterniyon eğrisine uygulanır.
// 2026-11-21 (boyut, yasin: "oyun boyutunun makul düzeyde tutulması, küçültülmesi"): _clips.json'da klipKaynak başka bir modeli
// gösteriyorsa (maskotlar → tuycuk) bu FBX'in animasyonu içe aktarılmaz; PlayerView.KlipleriBagla kaynağın kliplerini ekler.
// Altı maskot × ~3,3 MB eğri build'den çıkar. Ağ sıkıştırması Low: yalnız paket boyutunu küçültür (çalışma belleği aynı),
// Low köşe konumunu en az nicemler; el ve yüz ayrıntısında görünür kayma beklenmez (ekran turu Dolap/Yüz karesi kontrol).
// GetVersion: ayar değişince Unity (CI Library önbelleği dahil) FBX'leri yeniden içe aktarsın.
// Klip bölme OnPreprocessAnimation'da: defaultClipAnimations (take adı) OnPreprocessModel'de henüz dolu olmayabilir.
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PadelSmash.EditorTools
{
    public class KarakterImport : AssetPostprocessor
    {
        [System.Serializable] class Clip { public string name; public int first, last; public bool loop; }
        [System.Serializable] class Meta { public int fps; public float scale; public Clip[] clips; public string klipKaynak; }

        // 4 (2026-11-21 akşam): maskotların klip paylaşımı geri alındı (ekran turu r227: kedi klip şeritlerinde altı karenin altısı
        // aynı pozdaydı, paylaşılan klipler örneklenmiyordu). _clips.json'dan klipKaynak kalktı; sürüm artışı CI Library
        // önbelleğinde animasyonsuz içe aktarılmış maskot FBX'lerini yeniden içe aktartır.
        // 5: animasyon sıkıştırması KeyframeReduction → Optimal.
        // 6: forma ağına desen UV'si (OnPostprocessModel). 7–8: ön yönü düzeltmesi (8: kemik ölçütü).
        // 9 (2026-11-29, yasin: "boyutu küçültebiliyor muyuz"): paylaşım geri açıldı; donmanın nedeni kök nesne adıydı (PlayerView.KlipleriBagla).
        public override uint GetVersion() { return 9; }

        bool Karakter() { var p = assetPath.Replace('\\', '/'); return p.Contains("Resources/karakter/") && p.EndsWith(".fbx"); }

        // Resources/karakter dokuları: *_n = normal haritası (aksi hâlde sRGB renk sayılır, normaller bozuk çıkar).
        // *_mg = doğrusal, alfa smoothness'tır, saydamlık değil. En çok 1024 px (mobil bellek; 4 figür aynı dokuyu paylaşır).
        void OnPreprocessTexture()
        {
            var p = assetPath.Replace('\\', '/'); if (!p.Contains("Resources/karakter/")) return;
            var ti = (TextureImporter)assetImporter; string ad = Path.GetFileNameWithoutExtension(p);
            ti.maxTextureSize = 1024; ti.mipmapEnabled = true;
            if (ad.EndsWith("_n")) { ti.textureType = TextureImporterType.NormalMap; ti.sRGBTexture = false; }
            else if (ad.EndsWith("_mg")) { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = false; ti.maxTextureSize = 512; }
        }

        void OnPreprocessModel()
        {
            if (!Karakter()) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Legacy;
            mi.importAnimation = true; mi.resampleCurves = true; mi.animationCompression = ModelImporterAnimationCompression.Optimal;   // 2026-11-21 boyut: iOS raporunda Animations 36,6 MB; Optimal eğri başına yoğun/seyrek saklamayı seçer, hata payları aynı (.2)
            mi.animationRotationError = .2f; mi.animationPositionError = .2f; mi.animationScaleError = .2f;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.useFileScale = true; mi.globalScale = 1;
            mi.importBlendShapes = false; mi.importCameras = false; mi.importLights = false;
            mi.meshCompression = ModelImporterMeshCompression.Low;
            var meta = MetaOku(); if (meta != null && PaylasilanKlip(meta)) mi.importAnimation = false;
        }

        Meta MetaOku()
        {
            string json = Path.Combine(Path.GetDirectoryName(assetPath), Path.GetFileNameWithoutExtension(assetPath) + "_clips.json");
            return File.Exists(json) ? JsonUtility.FromJson<Meta>(File.ReadAllText(json)) : null;
        }
        bool PaylasilanKlip(Meta m) { return !string.IsNullOrEmpty(m.klipKaynak) && m.klipKaynak != Path.GetFileNameWithoutExtension(assetPath); }

        void OnPreprocessAnimation()
        {
            if (!Karakter()) return;
            var mi = (ModelImporter)assetImporter;
            string json = Path.Combine(Path.GetDirectoryName(assetPath), Path.GetFileNameWithoutExtension(assetPath) + "_clips.json");
            if (!File.Exists(json)) { Debug.LogWarning("Padel: " + json + " yok, klipler bölünmedi"); return; }
            var meta = JsonUtility.FromJson<Meta>(File.ReadAllText(json)); if (meta == null || PaylasilanKlip(meta)) return;
            var def = mi.defaultClipAnimations; string take = def.Length > 0 ? def[0].takeName : null;
            var arr = new ModelImporterClipAnimation[meta.clips.Length];
            for (int i = 0; i < arr.Length; i++)
            {
                var c = meta.clips[i];
                arr[i] = new ModelImporterClipAnimation { name = c.name, takeName = take ?? c.name, firstFrame = c.first, lastFrame = c.last, loopTime = c.loop, wrapMode = c.loop ? WrapMode.Loop : WrapMode.ClampForever };
            }
            mi.clipAnimations = arr;
        }
    }
}
