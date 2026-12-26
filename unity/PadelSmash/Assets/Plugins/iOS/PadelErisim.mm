// Padel erişilebilirlik köprüsü (iOS). C# tarafı Assets/PadelSmash/Game/Ayar.cs. (2026-12-26)
//  - PadelHareketAzalt: telefonun "Hareketi Azalt" ayarı (1 açık).
//  - PadelEkranPt: oyun penceresinin genişliği, pt. Menü panelinde 1 birim = 1 pt olsun diye.
// Dönen değerler ilkel: P/Invoke'ta dize ya da dizi yok.
#import <UIKit/UIKit.h>

extern "C" UIWindow *UnityGetMainWindow(void);   // UnityInterface.h

extern "C" int PadelHareketAzalt(void)
{
    return UIAccessibilityIsReduceMotionEnabled() ? 1 : 0;
}

extern "C" float PadelEkranPt(void)
{
    UIWindow *w = UnityGetMainWindow();
    CGFloat g = w != nil ? w.bounds.size.width : 0;
    if (g <= 0) g = UIScreen.mainScreen.bounds.size.width;
    return (float)g;
}
