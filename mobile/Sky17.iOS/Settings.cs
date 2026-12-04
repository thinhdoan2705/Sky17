namespace Sky17.Mobile;

/// <summary>Server address: baked in at build time (Sky17BaseUrl) and changeable inside the app.</summary>
internal static class Settings
{
    private const string KeyBaseUrl = "base_url";

    public static string? BaseUrl
    {
        get
        {
            var saved = NSUserDefaults.StandardUserDefaults.StringForKey(KeyBaseUrl);
            if (IsValidBaseUrl(saved)) return saved!.TrimEnd('/');
            return IsValidBaseUrl(AppConfig.DefaultBaseUrl) ? AppConfig.DefaultBaseUrl.TrimEnd('/') : null;
        }
        set
        {
            if (value is null) NSUserDefaults.StandardUserDefaults.RemoveObject(KeyBaseUrl);
            else NSUserDefaults.StandardUserDefaults.SetString(value.TrimEnd('/'), KeyBaseUrl);
        }
    }

    public static string StartUrl => (BaseUrl ?? "") + AppConfig.StartPath;

    public static bool IsValidBaseUrl(string? value) =>
        !string.IsNullOrWhiteSpace(value) && Uri.TryCreate(value, UriKind.Absolute, out var u) && (u.Scheme == "https" || u.Scheme == "http") && u.Host.Length > 0;

    /// <summary>True for pages of the configured server (they stay inside the app; everything else opens outside).</summary>
    public static bool IsOwnSite(NSUrl? url)
    {
        if (url?.AbsoluteString is not { } s || BaseUrl is null) return false;
        if (!Uri.TryCreate(s, UriKind.Absolute, out var u) || !Uri.TryCreate(BaseUrl, UriKind.Absolute, out var b)) return false;
        return string.Equals(u.Host, b.Host, StringComparison.OrdinalIgnoreCase) && u.Port == b.Port;
    }

    /// <summary>Driver and store must hear new jobs/orders: keep the screen on while the app is open.</summary>
    public static bool AlwaysOn => NeedsAlwaysOn(AppConfig.Flavor);
    private static bool NeedsAlwaysOn(string flavor) => flavor is "driver" or "seller";
}

/// <summary>Shown when the server cannot be reached.</summary>
internal static class Offline
{
    public static string Html(string server, string? detail) => $$$"""
        <!doctype html><html lang="vi"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover">
        <style>
          :root{color-scheme:light dark}
          body{margin:0;font-family:-apple-system,system-ui,sans-serif;background:#f2f2f7;color:#1c1c1e;display:flex;min-height:100vh;align-items:center;justify-content:center}
          .card{background:#fff;border-radius:22px;padding:28px 22px;margin:16px;max-width:380px;text-align:center}
          .icon{width:64px;height:64px;margin:0 auto 6px;border-radius:50%;background:rgba(118,118,128,.12);display:grid;place-items:center}
          h1{font-size:20px;margin:10px 0} p{color:#6c6c70;line-height:1.5;font-size:15px;word-break:break-word}
          button{display:block;width:100%;border:0;border-radius:14px;min-height:50px;font-size:17px;font-weight:600;margin-top:10px;font-family:inherit}
          .primary{background:#d1470f;color:#fff} .ghost{background:rgba(118,118,128,.12);color:#1c1c1e}
          @media (prefers-color-scheme:dark){body{background:#000;color:#f2f2f7}.card{background:#1c1c1e}.ghost{color:#f2f2f7}p{color:#aeaeb2}}
        </style></head><body><div class="card">
          <div class="icon"><svg width="30" height="30" viewBox="0 0 24 24" fill="none" stroke="#8e8e93" stroke-width="1.8" stroke-linecap="round"><path d="M2 8.5a15 15 0 0 1 20 0M5 12a10 10 0 0 1 14 0M8.5 15.5a5 5 0 0 1 7 0M12 19h.01"/></svg></div>
          <h1>Không kết nối được máy chủ</h1>
          <p>Kiểm tra kết nối mạng rồi thử lại.<br><small>{{{Escape(server)}}}{{{(string.IsNullOrEmpty(detail) ? "" : " · " + Escape(detail))}}}</small></p>
          <button class="primary" onclick="Sky17Native.retry()">Thử lại</button>
          <button class="ghost" onclick="Sky17Native.openSettings()">Đổi địa chỉ máy chủ</button>
        </div></body></html>
        """;

    private static string Escape(string s) => System.Net.WebUtility.HtmlEncode(s);
}
