// Planet Defender: small iOS calls used by NativeBridge.cs (tracking permission, iCloud key-value store, share, review).
#import <UIKit/UIKit.h>
#import <StoreKit/StoreKit.h>
#import <AppTrackingTransparency/AppTrackingTransparency.h>

extern UIViewController *UnityGetGLViewController();

static char *PDCopy(NSString *s)
{
    if (s == nil) return NULL;
    const char *utf8 = [s UTF8String];
    char *out = (char *)malloc(strlen(utf8) + 1);
    strcpy(out, utf8);
    return out;
}

extern "C" {

// 0 not determined, 1 restricted, 2 denied, 3 authorized; 3 on systems without ATT.
int _PDTrackingStatus()
{
    if (@available(iOS 14, *)) return (int)[ATTrackingManager trackingAuthorizationStatus];
    return 3;
}

void _PDRequestTracking()
{
    if (@available(iOS 14, *)) {
        dispatch_async(dispatch_get_main_queue(), ^{
            [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus status) {}];
        });
    }
}

char *_PDCloudGet(const char *key)
{
    NSUbiquitousKeyValueStore *store = [NSUbiquitousKeyValueStore defaultStore];
    [store synchronize];
    return PDCopy([store stringForKey:[NSString stringWithUTF8String:key]]);
}

void _PDCloudSet(const char *key, const char *value)
{
    NSUbiquitousKeyValueStore *store = [NSUbiquitousKeyValueStore defaultStore];
    [store setString:[NSString stringWithUTF8String:value] forKey:[NSString stringWithUTF8String:key]];
    [store synchronize];
}

void _PDShare(const char *text, const char *imagePath)
{
    NSMutableArray *items = [NSMutableArray array];
    if (text) [items addObject:[NSString stringWithUTF8String:text]];
    if (imagePath) {
        UIImage *image = [UIImage imageWithContentsOfFile:[NSString stringWithUTF8String:imagePath]];
        if (image) [items addObject:image];
    }
    dispatch_async(dispatch_get_main_queue(), ^{
        UIViewController *root = UnityGetGLViewController();
        UIActivityViewController *sheet = [[UIActivityViewController alloc] initWithActivityItems:items applicationActivities:nil];
        sheet.popoverPresentationController.sourceView = root.view;
        sheet.popoverPresentationController.sourceRect = CGRectMake(root.view.bounds.size.width / 2, root.view.bounds.size.height / 2, 1, 1);
        [root presentViewController:sheet animated:YES completion:nil];
    });
}

void _PDRequestReview()
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (@available(iOS 14, *)) {
            UIWindowScene *scene = UnityGetGLViewController().view.window.windowScene;
            if (scene) [SKStoreReviewController requestReviewInScene:scene];
        } else {
            [SKStoreReviewController requestReview];
        }
    });
}

}
