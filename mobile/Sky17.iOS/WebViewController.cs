using WebKit;

namespace Sky17.Mobile;

/// <summary>
/// Full-screen WKWebView showing the hosted site. Pages of the configured server stay in the app; phone, mail, maps
/// and other sites open outside. window.Sky17Native has the same API as the Android app (ring, stopRing,
/// isRinging, notify, info, retry, openSettings), so wwwroot/js/ringer.js works unchanged.
/// </summary>
public sealed class WebViewController : UIViewController
{
    public static bool KeepsScreenOn => Settings.AlwaysOn;

    private WKWebView web = null!;
    private bool showingOffline;

    public override void ViewDidLoad()
    {
        base.ViewDidLoad();
        View!.BackgroundColor = UIColor.SystemGroupedBackground;

        var content = new WKUserContentController();
        content.AddScriptMessageHandler(new BridgeHandler(this), "sky17");
        var bridge = BridgeScript.Replace("__APP__", AppConfig.Flavor).Replace("__VER__", AppConfig.Version)
            .Replace("__ON__", Settings.AlwaysOn ? "true" : "false");
        content.AddUserScript(new WKUserScript(new NSString(bridge), WKUserScriptInjectionTime.AtDocumentStart, false));

        var config = new WKWebViewConfiguration
        {
            UserContentController = content,
            WebsiteDataStore = WKWebsiteDataStore.DefaultDataStore, // keeps the sign-in cookie between launches
            AllowsInlineMediaPlayback = true,
            MediaTypesRequiringUserActionForPlayback = WKAudiovisualMediaTypes.None,
            // The site recognises the app ("Sky17App/<app>/<version>"): e.g. no links to the other portals' logins.
            ApplicationNameForUserAgent = $"Sky17App/{AppConfig.Flavor}/{AppConfig.Version}",
        };

        web = new WKWebView(View.Bounds, config)
        {
            AutoresizingMask = UIViewAutoresizing.FlexibleDimensions,
            NavigationDelegate = new NavigationHandler(this),
            UIDelegate = new UiHandler(this),
            AllowsBackForwardNavigationGestures = true,
            Opaque = false,
            BackgroundColor = UIColor.SystemGroupedBackground,
        };
        // The site draws under the status bar / home indicator itself (viewport-fit=cover + env(safe-area-inset-*)).
        web.ScrollView.ContentInsetAdjustmentBehavior = UIScrollViewContentInsetAdjustmentBehavior.Never;
        if (OperatingSystem.IsIOSVersionAtLeast(16, 4)) web.Inspectable = AppConfig.WebDebug;

        var refresh = new UIRefreshControl();
        refresh.ValueChanged += (_, _) => { Retry(); refresh.EndRefreshing(); };
        web.ScrollView.RefreshControl = refresh;

        View.AddSubview(web);
    }

    public override void ViewDidAppear(bool animated)
    {
        base.ViewDidAppear(animated);
        if (web.Url is not null || showingOffline) return;
        if (Settings.BaseUrl is null) ShowServerDialog(firstRun: true);
        else LoadStart();
    }

    public override UIStatusBarStyle PreferredStatusBarStyle() => UIStatusBarStyle.Default;

    private void LoadStart()
    {
        showingOffline = false;
        web.LoadRequest(new NSUrlRequest(new NSUrl(Settings.StartUrl)));
    }

    public void Retry()
    {
        if (Settings.BaseUrl is null) { ShowServerDialog(firstRun: true); return; }
        if (showingOffline || web.Url is null) LoadStart(); else web.Reload();
    }

    private void ShowOffline(string? detail)
    {
        showingOffline = true;
        web.LoadHtmlString(Offline.Html(Settings.BaseUrl ?? "(chưa cấu hình)", detail), null!);
    }

    public void ShowServerDialog(bool firstRun = false)
    {
        var alert = UIAlertController.Create(firstRun ? "Địa chỉ máy chủ" : "Đổi địa chỉ máy chủ",
            "Nhập địa chỉ trang web Express Sky17 (ví dụ https://sky17.ten-mien.vn).", UIAlertControllerStyle.Alert);
        alert.AddTextField(t =>
        {
            t.Text = Settings.BaseUrl ?? (string.IsNullOrEmpty(AppConfig.DefaultBaseUrl) ? "https://" : AppConfig.DefaultBaseUrl);
            t.KeyboardType = UIKeyboardType.Url;
            t.AutocapitalizationType = UITextAutocapitalizationType.None;
            t.AutocorrectionType = UITextAutocorrectionType.No;
            t.ClearButtonMode = UITextFieldViewMode.WhileEditing;
        });
        if (!firstRun) alert.AddAction(UIAlertAction.Create("Huỷ", UIAlertActionStyle.Cancel, null));
        alert.AddAction(UIAlertAction.Create("Lưu", UIAlertActionStyle.Default, _ =>
        {
            var value = alert.TextFields?[0].Text?.Trim();
            if (!Settings.IsValidBaseUrl(value)) { ShowServerDialog(firstRun); return; }
            Settings.BaseUrl = value;
            LoadStart();
        }));
        PresentViewController(alert, true, null);
    }

    /// <summary>Opens a link outside the app (phone dialer, mail, Maps, Safari).</summary>
    private static void OpenOutside(NSUrl url) =>
        UIApplication.SharedApplication.OpenUrl(url, new UIApplicationOpenUrlOptions(), null);

    // ------------------------------------------------------------------ bridge

    private const string BridgeScript = """
        (function () {
          if (window.Sky17Native) return;
          var ringing = false;
          function post(m) { try { window.webkit.messageHandlers.sky17.postMessage(m); } catch (e) { } }
          window.Sky17Native = {
            info: function () { return JSON.stringify({ app: '__APP__', version: '__VER__', platform: 'ios', alwaysOn: __ON__ }); },
            ring: function (t, b) { ringing = true; post({ cmd: 'ring', title: String(t || ''), body: String(b || '') }); },
            stopRing: function () { ringing = false; post({ cmd: 'stopRing' }); },
            isRinging: function () { return ringing; },
            notify: function (t, b) { post({ cmd: 'notify', title: String(t || ''), body: String(b || '') }); },
            retry: function () { post({ cmd: 'retry' }); },
            openSettings: function () { post({ cmd: 'openSettings' }); }
          };
        })();
        """;

    private static string Str(NSDictionary d, string key) => d.ObjectForKey(new NSString(key))?.ToString() ?? "";

    private sealed class BridgeHandler(WebViewController owner) : NSObject, IWKScriptMessageHandler
    {
        public void DidReceiveScriptMessage(WKUserContentController userContentController, WKScriptMessage message)
        {
            if (message.Body is not NSDictionary d) return;
            switch (Str(d, "cmd"))
            {
                case "ring": Ringer.Start(Str(d, "title"), Str(d, "body")); break;
                case "stopRing": Ringer.Stop(); break;
                case "notify": Ringer.Notify(Str(d, "title"), Str(d, "body")); break;
                case "retry": owner.Retry(); break;
                case "openSettings": owner.ShowServerDialog(); break;
            }
        }
    }

    // ------------------------------------------------------------------ navigation

    private sealed class NavigationHandler(WebViewController owner) : WKNavigationDelegate
    {
        public override void DecidePolicy(WKWebView webView, WKNavigationAction navigationAction, Action<WKNavigationActionPolicy> decisionHandler)
        {
            var url = navigationAction.Request.Url;
            var scheme = url?.Scheme?.ToLowerInvariant();
            if (url is null || scheme is "about" or "data" or "blob") { decisionHandler(WKNavigationActionPolicy.Allow); return; }
            if (scheme is not ("http" or "https")) { OpenOutside(url); decisionHandler(WKNavigationActionPolicy.Cancel); return; } // tel:, mailto:, maps:
            var mainFrame = navigationAction.TargetFrame?.MainFrame ?? true;
            if (mainFrame && !Settings.IsOwnSite(url)) { OpenOutside(url); decisionHandler(WKNavigationActionPolicy.Cancel); return; }
            decisionHandler(WKNavigationActionPolicy.Allow);
        }

        public override void DidFinishNavigation(WKWebView webView, WKNavigation navigation)
        {
            if (webView.Url?.Scheme is "http" or "https") owner.showingOffline = false;
        }

        public override void DidFailProvisionalNavigation(WKWebView webView, WKNavigation navigation, NSError error) => Failed(error);
        public override void DidFailNavigation(WKWebView webView, WKNavigation navigation, NSError error) => Failed(error);

        public override void ContentProcessDidTerminate(WKWebView webView) => owner.Retry();

        private void Failed(NSError error)
        {
            // -999 = cancelled (a newer navigation replaced it); 102 = frame load interrupted (e.g. tel: link).
            if (error.Code is -999 or 102) return;
            owner.ShowOffline(error.LocalizedDescription);
        }
    }

    private sealed class UiHandler(WebViewController owner) : WKUIDelegate
    {
        /// <summary>target="_blank": own pages in the app, other sites in Safari.</summary>
        public override WKWebView? CreateWebView(WKWebView webView, WKWebViewConfiguration configuration, WKNavigationAction navigationAction, WKWindowFeatures windowFeatures)
        {
            var url = navigationAction.Request.Url;
            if (url is not null)
            {
                if (Settings.IsOwnSite(url)) webView.LoadRequest(navigationAction.Request);
                else OpenOutside(url);
            }
            return null;
        }

        public override void RunJavaScriptAlertPanel(WKWebView webView, string message, WKFrameInfo frame, Action completionHandler)
        {
            var a = UIAlertController.Create(null, message, UIAlertControllerStyle.Alert);
            a.AddAction(UIAlertAction.Create("OK", UIAlertActionStyle.Default, _ => completionHandler()));
            owner.PresentViewController(a, true, null);
        }

        public override void RunJavaScriptConfirmPanel(WKWebView webView, string message, WKFrameInfo frame, Action<bool> completionHandler)
        {
            var a = UIAlertController.Create(null, message, UIAlertControllerStyle.Alert);
            a.AddAction(UIAlertAction.Create("Huỷ", UIAlertActionStyle.Cancel, _ => completionHandler(false)));
            a.AddAction(UIAlertAction.Create("OK", UIAlertActionStyle.Default, _ => completionHandler(true)));
            owner.PresentViewController(a, true, null);
        }

        /// <summary>Camera/microphone asked by the page: allowed for our own site (iOS still asks the user once).</summary>
        public override void RequestMediaCapturePermission(WKWebView webView, WKSecurityOrigin origin, WKFrameInfo frame, WKMediaCaptureType type, Action<WKPermissionDecision> decisionHandler) =>
            decisionHandler(Settings.IsOwnSite(frame.Request.Url) ? WKPermissionDecision.Prompt : WKPermissionDecision.Deny);
    }
}
