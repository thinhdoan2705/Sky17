using UserNotifications;

namespace Sky17.Mobile;

public static class Program
{
    private static void Main(string[] args) => UIApplication.Main(args, null, typeof(AppDelegate));
}

[Register("AppDelegate")]
public sealed class AppDelegate : UIApplicationDelegate
{
    public override bool FinishedLaunching(UIApplication application, NSDictionary? launchOptions)
    {
        // Show the "new trip / new order" banner with sound also while the app is open.
        UNUserNotificationCenter.Current.Delegate = new ForegroundNotifications();
        UNUserNotificationCenter.Current.RequestAuthorization(
            UNAuthorizationOptions.Alert | UNAuthorizationOptions.Sound | UNAuthorizationOptions.Badge, (_, _) => { });
        return true;
    }

    public override UISceneConfiguration GetConfiguration(UIApplication application, UISceneSession connectingSceneSession, UISceneConnectionOptions options) =>
        new("Default Configuration", connectingSceneSession.Role);
}

[Register("SceneDelegate")]
public sealed class SceneDelegate : UIResponder, IUIWindowSceneDelegate
{
    [Export("window")]
    public UIWindow? Window { get; set; }

    [Export("scene:willConnectToSession:options:")]
    public void WillConnect(UIScene scene, UISceneSession session, UISceneConnectionOptions connectionOptions)
    {
        if (scene is not UIWindowScene windowScene) return;
        Window = new UIWindow(windowScene) { RootViewController = new WebViewController() };
        Window.MakeKeyAndVisible();
    }

    [Export("sceneDidBecomeActive:")]
    public void DidBecomeActive(UIScene scene)
    {
        // Driver and store keep the screen on while the app is open, so a new job/order is never missed.
        UIApplication.SharedApplication.IdleTimerDisabled = WebViewController.KeepsScreenOn;
        if (OperatingSystem.IsIOSVersionAtLeast(16)) UserNotifications.UNUserNotificationCenter.Current.SetBadgeCount(0, null);
    }

    [Export("sceneWillResignActive:")]
    public void WillResignActive(UIScene scene) => UIApplication.SharedApplication.IdleTimerDisabled = false;
}

/// <summary>Lets local notifications appear as a banner with sound even when the app is in the foreground.</summary>
internal sealed class ForegroundNotifications : UNUserNotificationCenterDelegate
{
    public override void WillPresentNotification(UNUserNotificationCenter center, UNNotification notification, Action<UNNotificationPresentationOptions> completionHandler) =>
        completionHandler(UNNotificationPresentationOptions.Banner | UNNotificationPresentationOptions.List | UNNotificationPresentationOptions.Sound);

    public override void DidReceiveNotificationResponse(UNUserNotificationCenter center, UNNotificationResponse response, Action completionHandler) =>
        completionHandler();
}
