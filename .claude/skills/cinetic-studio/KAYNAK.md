# Cinetic Studio: kaynak ve kullanım

Kaynak: https://github.com/Leonxlnx/cinetic (MIT, `LICENSE.txt` bu klasörde), sürüm 3.0.0,
commit `3f7836b6b7b49f09c4b9768d8930b1ca8004164b` (2026-12-19). `skills/cinetic-studio` klasörünün birebir kopyası;
yalnız bu dosya eklendi. İstek: yasin 2026-12-24, "tüm repolara ve uygulamalara bunu ekleyelim".

**Ne:** kodla video yapma ve biten videoyu denetleme yöntemi (Python + ffmpeg). Oyunun ya da uygulamanın içinde
çalışan bir animasyon kütüphanesi değildir; uygulama derlemesine girmez.

**Alınmayan:** depodaki `skills/cinetic` (4,7 MB, eski Remotion kiti). npm kurulumu, Chromium indirmesi ve üçüncü taraf
marka logoları getiriyor; yazarın kendisi de yeni filmler için Studio'yu öneriyor.

**Okuma notu (2026-12-24):** betikler yalnız `ffmpeg` ve `ffprobe` çağırıyor, ağ çağrısı yok, yazdıkları yer verilen çıktı yolu.
Betik eklenir ya da sürüm değişirse yeniden okunur.

**Gerekenler:** denetim (`scripts/review.py`) yalnız Python 3.10+ ve ffmpeg ister. Üretim için ayrı bir sanal ortama
numpy, scipy, skia-python, uharfbuzz, opencv-python-headless kurulur; uygulamanın bağımlılıklarına eklenmez.

**Müzik ve ses:** `references/catalog.json` yalnız bağlantı listesidir, kayıtların lisansı ayrı ayrıdır. Kullanılan her parçanın
lisansı videonun yanındaki nota yazılır.

## Bu repoda

- Uygun: fragman, sosyal medya videosu, mağaza önizlemesinin geçiş ve yazı katmanları, biten videonun denetimi
  (donuk saniye, ani parlama, kare atlaması, ses düzeyi).
- Uygun değil: oyuncu, raket ve top hareketi. Klipler Blender ve Unity hattında kalır (`tool/karakter`, `docs/vurus-ve-animasyon.md`).
  Cinetic'ten yalnız zamanlama yargısı alınır (hazırlık, en hızlı an, oturma); gerçek padel ölçüleri kazanır.
- Oyun görüntüsü çizilmez, oyunun kendi kaydı kullanılır. Bu repoda henüz video çekim modu yok; önce o gerekir (tenisteki `VideoTuru.cs` örnek alınabilir).
- App Store önizlemesinde Apple 2.3.4 uygulamanın kendi kaydını ister.
- **Çakışmada `CLAUDE.md` ve oyunun kendi renkleri, yazı tipi kazanır.** Üretilen videolar repoya girmez.
