// Planet Defender: Taptic Engine feedback for iOS (called from HapticsService.cs).
#import <UIKit/UIKit.h>

extern "C" {

// style: 0 light, 1 medium, 2 heavy
void _PDHapticImpact(int style)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        UIImpactFeedbackStyle s = style >= 2 ? UIImpactFeedbackStyleHeavy : style == 1 ? UIImpactFeedbackStyleMedium : UIImpactFeedbackStyleLight;
        UIImpactFeedbackGenerator *generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:s];
        [generator prepare];
        [generator impactOccurred];
    });
}

void _PDHapticSuccess()
{
    dispatch_async(dispatch_get_main_queue(), ^{
        UINotificationFeedbackGenerator *generator = [[UINotificationFeedbackGenerator alloc] init];
        [generator prepare];
        [generator notificationOccurred:UINotificationFeedbackTypeSuccess];
    });
}

}
