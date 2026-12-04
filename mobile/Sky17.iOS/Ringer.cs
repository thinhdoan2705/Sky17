using AudioToolbox;
using AVFoundation;
using UserNotifications;

namespace Sky17.Mobile;

/// <summary>
/// The "new trip / new order" alert inside the iPhone app: a looping two-tone ring that plays even with the
/// mute switch on, vibration, and a banner notification. Called from wwwroot/js/ringer.js via window.Sky17Native.
/// iOS suspends apps in the background, so ringing there needs push notifications (APNs) — see mobile/README.md.
/// </summary>
internal static class Ringer
{
    private const string NotificationId = "sky17_incoming";
    private static AVAudioPlayer? player;
    private static NSTimer? vibration;
    private static NSData? tone;

    public static bool IsRinging { get; private set; }

    public static void Start(string title, string body)
    {
        Stop();
        IsRinging = true;
        try
        {
            var session = AVAudioSession.SharedInstance();
            session.SetCategory(AVAudioSessionCategory.Playback, AVAudioSessionCategoryOptions.DuckOthers, out _);
            session.SetActive(true, out _);
            tone ??= NSData.FromArray(Tone.DingDongWav());
            player = AVAudioPlayer.FromData(tone, out _);
            if (player is not null) { player.NumberOfLoops = -1; player.Volume = 1; player.Play(); }
        }
        catch { /* sound is best effort; the banner and vibration still alert */ }

        SystemSound.Vibrate.PlaySystemSound();
        vibration = NSTimer.CreateRepeatingScheduledTimer(1.6, _ => SystemSound.Vibrate.PlaySystemSound());
        Notify(title, body, NotificationId);
    }

    public static void Stop()
    {
        IsRinging = false;
        vibration?.Invalidate();
        vibration = null;
        player?.Stop();
        player = null;
        try { AVAudioSession.SharedInstance().SetActive(false, AVAudioSessionSetActiveOptions.NotifyOthersOnDeactivation, out _); } catch { }
        UNUserNotificationCenter.Current.RemoveDeliveredNotifications([NotificationId]);
        UNUserNotificationCenter.Current.RemovePendingNotificationRequests([NotificationId]);
    }

    /// <summary>Local banner notification (replaces an earlier one with the same id).</summary>
    public static void Notify(string title, string body, string? id = null)
    {
        var content = new UNMutableNotificationContent
        {
            Title = string.IsNullOrWhiteSpace(title) ? AppConfig.Title : title,
            Body = body ?? "",
            Sound = UNNotificationSound.Default,
            InterruptionLevel = UNNotificationInterruptionLevel.TimeSensitive2,
        };
        var request = UNNotificationRequest.FromIdentifier(id ?? Guid.NewGuid().ToString("N"), content, null);
        UNUserNotificationCenter.Current.AddNotificationRequest(request, _ => { });
    }
}

/// <summary>Synthesises the ring (16-bit mono PCM WAV): "ding-dong" then a pause, ~1.6 s, looped by the player.</summary>
internal static class Tone
{
    public static byte[] DingDongWav()
    {
        const int rate = 22050;
        var samples = new short[(int)(rate * 1.6)];
        void Note(double freq, double start, double length)
        {
            int s0 = (int)(start * rate), n = (int)(length * rate);
            for (var i = 0; i < n && s0 + i < samples.Length; i++)
            {
                var t = (double)i / rate;
                var env = Math.Min(1, t / 0.01) * Math.Exp(-4.5 * t / length); // quick attack, bell-like decay
                var v = Math.Sin(2 * Math.PI * freq * t) * 0.65 + Math.Sin(4 * Math.PI * freq * t) * 0.15;
                samples[s0 + i] = (short)Math.Clamp(samples[s0 + i] + v * env * 30000, short.MinValue, short.MaxValue);
            }
        }
        Note(880, 0.00, 0.45);
        Note(660, 0.30, 0.60);

        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        var dataBytes = samples.Length * 2;
        w.Write("RIFF"u8); w.Write(36 + dataBytes); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8); w.Write(dataBytes);
        foreach (var s in samples) w.Write(s);
        w.Flush();
        return ms.ToArray();
    }
}
