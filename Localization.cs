using System;
using System.Collections.Generic;
using System.Globalization;

namespace GamePiP;

internal static class Loc
{
    public static string Current { get; private set; } = DetectSystemLanguage();

    public static bool IsTurkish => Current.Equals("tr", StringComparison.OrdinalIgnoreCase);

    public static string DetectSystemLanguage()
    {
        try
        {
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName
                .Equals("tr", StringComparison.OrdinalIgnoreCase)
                ? "tr"
                : "en";
        }
        catch
        {
            return "en";
        }
    }

    public static void SetLanguage(string? lang)
    {
        if (string.IsNullOrWhiteSpace(lang) || lang.Equals("auto", StringComparison.OrdinalIgnoreCase))
            Current = DetectSystemLanguage();
        else if (lang.Equals("tr", StringComparison.OrdinalIgnoreCase))
            Current = "tr";
        else
            Current = "en";
    }

    public static string T(string key)
    {
        var dict = IsTurkish ? Tr : En;
        if (dict.TryGetValue(key, out var val))
            return val;
        if (En.TryGetValue(key, out var fallback))
            return fallback;
        return key;
    }

    private static readonly Dictionary<string, string> En = new()
    {
        // Window & TopBar
        ["app.title"] = "GamePiP",
        ["app.title.locked"] = "GamePiP — Locked (Click to Unlock)",
        ["topbar.status.tip"] = "Interactive Mode (Drag empty bar to move, double-click to swap top corners)",
        ["topbar.back.tip"] = "Back",
        ["topbar.home.tip"] = "YouTube Home",
        ["topbar.url.placeholder"] = "YouTube, Twitch, Kick link or search...",
        ["topbar.url.tip"] = "Paste a YouTube, Twitch, or Kick URL (or type to search YouTube) and press Enter",
        ["topbar.signin.tip"] = "Easy Google / YouTube Sign-In (Spacious Window)",
        ["topbar.expand.tip"] = "Expand Browse Mode / Return to Corner",
        ["topbar.tl.tip"] = "Top-Left Corner (Ctrl+Alt+1)",
        ["topbar.tr.tip"] = "Top-Right Corner (Ctrl+Alt+2)",
        ["topbar.settings.tip"] = "Settings, Volume, Opacity & Hotkeys",
        ["topbar.lock.tip"] = "Hard Lock: Mouse cannot touch overlay at all. Unlock with your key: {key}",
        ["topbar.hide.tip"] = "Hide (Ctrl+Alt+H or Tray Icon)",
        ["topbar.close.tip"] = "Exit",
        ["loading.youtube"] = "Loading YouTube...",
        ["loading.error"] = "WebView2 failed to initialize:",

        // Hotkey Prompt Modal
        ["hkprompt.title"] = "Set Your Lock / Unlock Hotkey",
        ["hkprompt.desc"] = "When locked, the mouse cannot touch or interact with the overlay at all. Press the key or combo you want to unlock it anytime:",
        ["hkprompt.press"] = "Press any F1–F12 / NumPad key or Ctrl / Alt / Shift combo...",
        ["hkprompt.presets"] = "Quick picks:",
        ["hkprompt.ready"] = "Ready! This shortcut is available.",
        ["hkprompt.conflict"] = "This shortcut is already in use by Windows or another app. Try another key.",
        ["hkprompt.invalid_bare"] = "For a single key use F1–F12 / NumPad / Pause / Insert, or combine with Ctrl / Alt / Shift.",
        ["hkprompt.cancel"] = "Cancel",
        ["hkprompt.save"] = "Save Hotkey",
        ["hkprompt.save_and_lock"] = "Save & Hard Lock",

        // Settings Flyout
        ["settings.tab.general"] = "Settings",
        ["settings.tab.account"] = "Account & Hotkeys",
        ["settings.close.tip"] = "Close",
        ["settings.lockkey.label"] = "Lock / Unlock Key",
        ["settings.lockkey.change"] = "Change",
        ["settings.section.source"] = "Quick Source",
        ["settings.section.corner"] = "Corner Position",
        ["settings.corner.tl"] = "Top-Left",
        ["settings.corner.tr"] = "Top-Right",
        ["settings.corner.bl"] = "Bottom-Left",
        ["settings.corner.br"] = "Bottom-Right",
        ["settings.section.size"] = "Window Size (16:9)",
        ["settings.size.xs"] = "Mini",
        ["settings.size.s"] = "Small",
        ["settings.size.m"] = "Medium",
        ["settings.size.l"] = "Large",
        ["settings.section.margin"] = "Screen Margin",
        ["settings.slider.opacity"] = "Opacity",
        ["settings.slider.volume"] = "Video Vol",
        ["settings.slider.speed"] = "Speed",
        ["settings.toggle.videoonly"] = "Pure Video / Stream Mode (hide chat & UI)",
        ["settings.toggle.autoskip"] = "Auto-Skip YouTube Ads",
        ["settings.toggle.aspect"] = "Lock 16:9 Aspect Ratio on Resize",
        ["settings.toggle.animations"] = "Smooth Glide Animations",
        ["settings.toggle.startup"] = "Start with Windows",
        ["settings.toggle.helpers"] = "Enable Helper Hotkeys (Ctrl+Alt+...)",
        ["settings.update.title"] = "New Version Available ({ver})",
        ["settings.update.btn"] = "Download",
        ["settings.signin.title"] = "Easy YouTube / Google Sign-In",
        ["settings.signin.desc"] = "Sign in comfortably in a full-size window instead of a tiny corner box. Your session syncs instantly.",
        ["settings.signin.btn"] = "Sign In to YouTube Account",
        ["settings.unlock.note"] = "Hard Lock Mode:\nWhile locked, the mouse cannot touch or focus the overlay at all. Press your custom shortcut ({key}) to unlock anytime.",
        ["settings.section.hotkeys"] = "Global In-Game Hotkeys",
        ["hk.lock"] = "Hard Lock / Unlock (Custom Key)",
        ["hk.hide"] = "Hide / Show Overlay",
        ["hk.corners"] = "Top-Left / Top-Right / Bottom-Left / Bottom-Right",
        ["hk.play"] = "Play / Pause Video",
        ["hk.mute"] = "Mute / Unmute Audio",
        ["hk.opacity"] = "Opacity ±10%",
        ["hk.volume"] = "Video Volume ±10%",
        ["hk.seek"] = "Seek Backward / Forward 10s",

        // SignIn Window
        ["signin.window.title"] = "GamePiP — Google / YouTube Sign-In",
        ["signin.banner"] = "Sign in to your Google / YouTube account — your session syncs automatically with the overlay.",
        ["signin.done.btn"] = "Done — Return to Overlay",
        ["signin.success"] = "Signed in! Updating overlay...",
        ["signin.error"] = "Failed to open sign-in window:",

        // Tray Menu
        ["tray.tooltip.unlocked"] = "GamePiP — Click-Through YouTube Overlay",
        ["tray.tooltip.locked"] = "GamePiP (Hard Locked — Press {key} to unlock)",
        ["tray.hide"] = "Hide (Ctrl+Alt+H)",
        ["tray.show"] = "Show (Ctrl+Alt+H)",
        ["tray.lock"] = "Hard Lock ({key})",
        ["tray.unlock"] = "Unlock ({key})",
        ["tray.changekey"] = "Change Lock Hotkey...",
        ["tray.playpause"] = "Play / Pause (Ctrl+Alt+Space)",
        ["tray.corners"] = "Snap to Corner",
        ["tray.corner.tl"] = "Top-Left (Ctrl+Alt+1)",
        ["tray.corner.tr"] = "Top-Right (Ctrl+Alt+2)",
        ["tray.corner.bl"] = "Bottom-Left (Ctrl+Alt+3)",
        ["tray.corner.br"] = "Bottom-Right (Ctrl+Alt+4)",
        ["tray.size"] = "Window Size",
        ["tray.size.s"] = "Small (360 × 202)",
        ["tray.size.m"] = "Medium (480 × 270)",
        ["tray.size.l"] = "Large (640 × 360)",
        ["tray.exit"] = "Exit",

        // Toasts
        ["toast.locked"] = "Hard Locked — Mouse completely disabled. Press [{key}] to unlock",
        ["toast.unlocked"] = "Unlocked — Edit mode",
        ["toast.keyupdated"] = "Lock hotkey updated: [{key}]",
        ["toast.hidden"] = "GamePiP Hidden (Tray icon or Ctrl+Alt+H to show)",
        ["toast.shown"] = "GamePiP Visible",
        ["toast.browse.on"] = "Expanded Browse Mode (Browse YouTube comfortably)",
        ["toast.browse.off"] = "Returned to corner size",
        ["toast.signin.done"] = "Google / YouTube session updated!",
        ["toast.corner.tl"] = "Top-Left Corner",
        ["toast.corner.tr"] = "Top-Right Corner",
        ["toast.corner.bl"] = "Bottom-Left Corner",
        ["toast.corner.br"] = "Bottom-Right Corner",
        ["toast.size"] = "Size",
        ["toast.opacity"] = "Opacity",
        ["toast.volume"] = "Volume",
        ["toast.speed"] = "Speed",
        ["toast.aspect.on"] = "16:9 Aspect Lock On",
        ["toast.aspect.off"] = "Free Resize Mode",
        ["toast.helpers.on"] = "Helper Hotkeys Enabled",
        ["toast.helpers.off"] = "Only Lock Hotkey Active",
        ["toast.update"] = "Update available: {ver} (Open Settings to download)",
        ["toast.videoonly.on"] = "Pure Video / Stream Mode On",
        ["toast.videoonly.off"] = "Standard Browser View",
        ["toast.autoskip.on"] = "Auto-Skip Ads On",
        ["toast.autoskip.off"] = "Auto-Skip Ads Off",
        ["toast.anim.on"] = "Smooth Animations On",
        ["toast.anim.off"] = "Animations Off",
        ["toast.startup.on"] = "Start with Windows enabled",
        ["toast.startup.off"] = "Start with Windows disabled",
        ["toast.playing"] = "Playing",
        ["toast.paused"] = "Paused",
        ["toast.muted"] = "Muted",
        ["toast.unmuted"] = "Unmuted",
        ["toast.lang"] = "Language: English"
    };

    private static readonly Dictionary<string, string> Tr = new()
    {
        // Window & TopBar
        ["app.title"] = "GamePiP",
        ["app.title.locked"] = "GamePiP — Kilitli (Açmak için tıkla)",
        ["topbar.status.tip"] = "Etkileşimli Mod (Sürüklemek için boş alandan tutun, çift tıklayıp köşe değiştirin)",
        ["topbar.back.tip"] = "Geri",
        ["topbar.home.tip"] = "YouTube Ana Sayfa",
        ["topbar.url.placeholder"] = "YouTube, Twitch, Kick linki veya ara...",
        ["topbar.url.tip"] = "YouTube, Twitch veya Kick linki yapıştırın (veya aramak için yazıp Enter'a basın)",
        ["topbar.signin.tip"] = "Google / YouTube Hesabına Kolay Giriş (Geniş Pencere)",
        ["topbar.expand.tip"] = "Geniş Gezinme Modu / Köşeye Küçült",
        ["topbar.tl.tip"] = "Sol Üst Köşe (Ctrl+Alt+1)",
        ["topbar.tr.tip"] = "Sağ Üst Köşe (Ctrl+Alt+2)",
        ["topbar.settings.tip"] = "Ayarlar, Ses, Opaklık ve Kısayollar",
        ["topbar.lock.tip"] = "Tam Kilit: Fare pencereye hiç erişemez. Açma tuşun: {key}",
        ["topbar.hide.tip"] = "Gizle (Ctrl+Alt+H veya Tepsi İkonu)",
        ["topbar.close.tip"] = "Çıkış",
        ["loading.youtube"] = "YouTube yükleniyor...",
        ["loading.error"] = "WebView2 başlatılamadı:",

        // Hotkey Prompt Modal
        ["hkprompt.title"] = "Kilit Açma / Kapama Kısayolunu Seç",
        ["hkprompt.desc"] = "Kilitlendiğinde fare ile pencereye erişmek tamamen imkansız olur. Kilidi açıp kapatmak istediğin kendi tuşuna bas:",
        ["hkprompt.press"] = "Herhangi bir F1–F12 / NumPad tuşuna veya Ctrl / Alt / Shift kombinasyonuna bas...",
        ["hkprompt.presets"] = "Hızlı seçenekler:",
        ["hkprompt.ready"] = "Hazır! Bu kısayol sorunsuz kullanılabilir.",
        ["hkprompt.conflict"] = "Bu tuş Windows veya başka bir uygulama tarafından kullanılıyor. Başka tuş dene.",
        ["hkprompt.invalid_bare"] = "Tek tuş için F1–F12 / NumPad / Pause / Insert seçin veya Ctrl / Alt / Shift ile birleştirin.",
        ["hkprompt.cancel"] = "İptal",
        ["hkprompt.save"] = "Kısayolu Kaydet",
        ["hkprompt.save_and_lock"] = "Kaydet ve Kilitle",

        // Settings Flyout
        ["settings.tab.general"] = "Ayarlar",
        ["settings.tab.account"] = "Hesap & Kısayollar",
        ["settings.close.tip"] = "Kapat",
        ["settings.lockkey.label"] = "Kilit Kısayolun",
        ["settings.lockkey.change"] = "Değiştir",
        ["settings.section.source"] = "Hızlı Platform",
        ["settings.section.corner"] = "Köşe Konumu",
        ["settings.corner.tl"] = "Sol Üst",
        ["settings.corner.tr"] = "Sağ Üst",
        ["settings.corner.bl"] = "Sol Alt",
        ["settings.corner.br"] = "Sağ Alt",
        ["settings.section.size"] = "Pencere Boyutu (16:9)",
        ["settings.size.xs"] = "Mini",
        ["settings.size.s"] = "Küçük",
        ["settings.size.m"] = "Orta",
        ["settings.size.l"] = "Büyük",
        ["settings.section.margin"] = "Köşe Boşluğu",
        ["settings.slider.opacity"] = "Opaklık",
        ["settings.slider.volume"] = "Video Sesi",
        ["settings.slider.speed"] = "Oynatma Hızı",
        ["settings.toggle.videoonly"] = "Sadece Video / Yayın Modu (sohbeti gizle)",
        ["settings.toggle.autoskip"] = "YouTube Reklamlarını Otomatik Atla",
        ["settings.toggle.aspect"] = "Boyutlandırmada 16:9 Oranını Koru",
        ["settings.toggle.animations"] = "Akıcı Köşe & Boyut Animasyonları",
        ["settings.toggle.startup"] = "Windows Başlangıcında Çalıştır",
        ["settings.toggle.helpers"] = "Yardımcı Kısayolları Aç (Ctrl+Alt+...)",
        ["settings.update.title"] = "Yeni Sürüm Mevcut ({ver})",
        ["settings.update.btn"] = "İndir",
        ["settings.signin.title"] = "Kolay YouTube / Google Girişi",
        ["settings.signin.desc"] = "Küçük pencerede uğraşmadan geniş tarayıcı penceresinde giriş yapın; oturumunuz anında paylaşılır.",
        ["settings.signin.btn"] = "YouTube Hesabına Giriş Yap",
        ["settings.unlock.note"] = "Tam Kilit Modu:\nKilitliyken fare pencereye kesinlikle ulaşamaz ve tıklayamaz. Kilidi açmak için kendi belirlediğin [{key}] kısayoluna bas.",
        ["settings.section.hotkeys"] = "Oyun İçi Global Kısayollar",
        ["hk.lock"] = "Tam Kilit / Kilidi Aç (Senin Tuşun)",
        ["hk.hide"] = "Gizle / Göster",
        ["hk.corners"] = "Sol Üst / Sağ Üst / Sol Alt / Sağ Alt",
        ["hk.play"] = "Oynat / Duraklat",
        ["hk.mute"] = "Sesi Kapat / Aç",
        ["hk.opacity"] = "Opaklık ±10%",
        ["hk.volume"] = "Video Sesi ±10%",
        ["hk.seek"] = "10sn Geri / İleri Sar",

        // SignIn Window
        ["signin.window.title"] = "GamePiP — Google / YouTube Hesabına Giriş",
        ["signin.banner"] = "Google / YouTube hesabınıza giriş yapın — oturumunuz otomatik olarak overlay ile senkronlanır.",
        ["signin.done.btn"] = "Giriş Tamamlandı — Overlay'e Dön",
        ["signin.success"] = "Giriş başarılı! Overlay güncelleniyor...",
        ["signin.error"] = "Giriş penceresi başlatılamadı:",

        // Tray Menu
        ["tray.tooltip.unlocked"] = "GamePiP — Oyun İçi YouTube Overlay",
        ["tray.tooltip.locked"] = "GamePiP (Tam Kilitli — Açmak için {key})",
        ["tray.hide"] = "Gizle (Ctrl+Alt+H)",
        ["tray.show"] = "Göster (Ctrl+Alt+H)",
        ["tray.lock"] = "Tam Kilitle ({key})",
        ["tray.unlock"] = "Kilidi Aç ({key})",
        ["tray.changekey"] = "Kilit Kısayolunu Değiştir...",
        ["tray.playpause"] = "Oynat / Duraklat (Ctrl+Alt+Space)",
        ["tray.corners"] = "Köşe Seç",
        ["tray.corner.tl"] = "Sol Üst (Ctrl+Alt+1)",
        ["tray.corner.tr"] = "Sağ Üst (Ctrl+Alt+2)",
        ["tray.corner.bl"] = "Sol Alt (Ctrl+Alt+3)",
        ["tray.corner.br"] = "Sağ Alt (Ctrl+Alt+4)",
        ["tray.size"] = "Boyut",
        ["tray.size.s"] = "Küçük (360 × 202)",
        ["tray.size.m"] = "Orta (480 × 270)",
        ["tray.size.l"] = "Büyük (640 × 360)",
        ["tray.exit"] = "Çıkış",

        // Toasts
        ["toast.locked"] = "Tam Kilitli — Fare erişimi kapalı. Açmak için: [{key}]",
        ["toast.unlocked"] = "Kilit Açıldı — Düzenleme modu",
        ["toast.keyupdated"] = "Kilit kısayolu güncellendi: [{key}]",
        ["toast.hidden"] = "GamePiP Gizlendi (Tepsi veya Ctrl+Alt+H ile aç)",
        ["toast.shown"] = "GamePiP Gösteriliyor",
        ["toast.browse.on"] = "Geniş Gezinme Modu (YouTube'da rahatça ara)",
        ["toast.browse.off"] = "Köşe boyutuna dönüldü",
        ["toast.signin.done"] = "Google / YouTube oturumu güncellendi!",
        ["toast.corner.tl"] = "Sol Üst Köşe",
        ["toast.corner.tr"] = "Sağ Üst Köşe",
        ["toast.corner.bl"] = "Sol Alt Köşe",
        ["toast.corner.br"] = "Sağ Alt Köşe",
        ["toast.size"] = "Boyut",
        ["toast.opacity"] = "Opaklık",
        ["toast.volume"] = "Ses",
        ["toast.speed"] = "Hız",
        ["toast.aspect.on"] = "16:9 Oran Kilidi Açık",
        ["toast.aspect.off"] = "Serbest Boyutlandırma",
        ["toast.helpers.on"] = "Yardımcı Kısayollar Açık",
        ["toast.helpers.off"] = "Sadece Kilit Kısayolu Aktif",
        ["toast.update"] = "Yeni sürüm var: {ver} (İndirmek için Ayarlar'a gir)",
        ["toast.videoonly.on"] = "Sadece Video / Yayın Modu Açık",
        ["toast.videoonly.off"] = "Normal Tarayıcı Görünümü",
        ["toast.autoskip.on"] = "Otomatik Reklam Atlama Açık",
        ["toast.autoskip.off"] = "Otomatik Reklam Atlama Kapalı",
        ["toast.anim.on"] = "Akıcı Animasyonlar Açık",
        ["toast.anim.off"] = "Animasyonlar Kapalı",
        ["toast.startup.on"] = "Windows ile başlatma açık",
        ["toast.startup.off"] = "Windows ile başlatma kapalı",
        ["toast.playing"] = "Oynatılıyor",
        ["toast.paused"] = "Duraklatıldı",
        ["toast.muted"] = "Ses Kapatıldı",
        ["toast.unmuted"] = "Ses Açıldı",
        ["toast.lang"] = "Dil: Türkçe"
    };
}
