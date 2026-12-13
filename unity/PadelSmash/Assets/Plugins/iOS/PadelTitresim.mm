// Padel titreşim köprüsü (iOS). C# tarafı Assets/PadelSmash/Game/Titresim.cs. (2026-12-10)
// Stil sırası Game/VurusImza.cs Hap enum'u ile aynı: 1 hafif, 2 orta, 3 ağır, 4 sert (rigid), 5 yumuşak (soft).
// Birdie BirdieYerel.mm kalıbı: üreteçler bir kez ayrılır, hiç bırakılmaz (ARC açık/kapalı derlenir); her darbeden sonra
// prepare, ki ralli boyunca Taptic motoru hazır kalsın. İkinci darbe (smaç çift vuruşu) dispatch_after ile; blok yalnız sayı yakalar.
// iOS 13+ (Unity 6 alt sınırı): impactOccurredWithIntensity ve rigid/soft stilleri var; yine de @available ile korunur.
#import <UIKit/UIKit.h>

static UIImpactFeedbackGenerator *pdHafif = nil, *pdOrta = nil, *pdAgir = nil, *pdSert = nil, *pdYumusak = nil;

static void pdHazirla(void)
{
    if (pdHafif != nil) return;
    pdHafif = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
    pdOrta = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
    pdAgir = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleHeavy];
    if (@available(iOS 13.0, *))
    {
        pdSert = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleRigid];
        pdYumusak = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleSoft];
    }
    else { pdSert = pdAgir; pdYumusak = pdHafif; }
    [pdHafif prepare]; [pdOrta prepare]; [pdAgir prepare]; [pdSert prepare]; [pdYumusak prepare];
}

static UIImpactFeedbackGenerator *pdSec(int stil)
{
    switch (stil)
    {
        case 1: return pdHafif;
        case 2: return pdOrta;
        case 3: return pdAgir;
        case 4: return pdSert;
        case 5: return pdYumusak;
        default: return nil;
    }
}

static void pdDarbe(int stil, float siddet)
{
    pdHazirla();
    UIImpactFeedbackGenerator *g = pdSec(stil);
    if (g == nil) return;
    if (siddet < 0.05f) siddet = 0.05f; if (siddet > 1.0f) siddet = 1.0f;
    if (@available(iOS 13.0, *)) [g impactOccurredWithIntensity:siddet];
    else [g impactOccurred];
    [g prepare];
}

extern "C" void PadelTitresimHazirla(void) { pdHazirla(); }

extern "C" void PadelTitresim(int stil, float siddet, int stil2, int gecikmeMs)
{
    pdDarbe(stil, siddet);
    if (stil2 <= 0) return;
    if (gecikmeMs <= 0) { pdDarbe(stil2, siddet); return; }
    float s2 = siddet;
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)gecikmeMs * NSEC_PER_MSEC), dispatch_get_main_queue(), ^{ pdDarbe(stil2, s2); });
}
