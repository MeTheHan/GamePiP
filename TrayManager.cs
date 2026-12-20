using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GamePiP;

public sealed class TrayManager : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly Icon _trayIcon;
    private readonly ToolStripMenuItem _lockMenuItem;
    private readonly ToolStripMenuItem _visibilityMenuItem;

    public TrayManager(
        Action onShowOrUnlock,
        Action onToggleVisibility,
        Action onToggleLock,
        Action<OverlayCorner> onSnapCorner,
        Action<double, double> onSetSize,
        Action onPlayPause,
        Action onExit)
    {
        _trayIcon = CreateAppIcon();

        var menu = new ContextMenuStrip();

        _visibilityMenuItem = new ToolStripMenuItem("Gizle / Göster (Ctrl+Alt+H)", null, (_, _) => onToggleVisibility());
        _lockMenuItem = new ToolStripMenuItem("Kilitle / Aç (Ctrl+Alt+L)", null, (_, _) => onToggleLock());
        var playPauseItem = new ToolStripMenuItem("Oynat / Duraklat (Ctrl+Alt+Space)", null, (_, _) => onPlayPause());

        var cornerMenu = new ToolStripMenuItem("Köşe Seç");
        cornerMenu.DropDownItems.Add("Sol Üst (Ctrl+Alt+1)", null, (_, _) => onSnapCorner(OverlayCorner.TopLeft));
        cornerMenu.DropDownItems.Add("Sağ Üst (Ctrl+Alt+2)", null, (_, _) => onSnapCorner(OverlayCorner.TopRight));
        cornerMenu.DropDownItems.Add("Sol Alt (Ctrl+Alt+3)", null, (_, _) => onSnapCorner(OverlayCorner.BottomLeft));
        cornerMenu.DropDownItems.Add("Sağ Alt (Ctrl+Alt+4)", null, (_, _) => onSnapCorner(OverlayCorner.BottomRight));

        var sizeMenu = new ToolStripMenuItem("Boyut");
        sizeMenu.DropDownItems.Add("Küçük (320 × 180)", null, (_, _) => onSetSize(320, 180));
        sizeMenu.DropDownItems.Add("Orta (480 × 270)", null, (_, _) => onSetSize(480, 270));
        sizeMenu.DropDownItems.Add("Büyük (640 × 360)", null, (_, _) => onSetSize(640, 360));

        var exitItem = new ToolStripMenuItem("Çıkış", null, (_, _) => onExit());

        menu.Items.Add(_visibilityMenuItem);
        menu.Items.Add(_lockMenuItem);
        menu.Items.Add(playPauseItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(cornerMenu);
        menu.Items.Add(sizeMenu);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);

        _notifyIcon = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = "GamePiP — Kilidi açmak için tek tıkla",
            Visible = true,
            ContextMenuStrip = menu
        };

        // Single left-click immediately shows & unlocks (zero guesswork if hotkeys are forgotten!)
        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                onShowOrUnlock();
        };
    }

    public void UpdateState(bool isVisible, bool isLocked)
    {
        _visibilityMenuItem.Text = isVisible ? "Gizle (Ctrl+Alt+H)" : "Göster (Ctrl+Alt+H)";
        _lockMenuItem.Text = isLocked ? "Kilidi Aç (Ctrl+Alt+L)" : "Kilitle / Oyun Modu (Ctrl+Alt+L)";
        _notifyIcon.Text = isLocked
            ? "GamePiP (Kilitli) — Açmak için tek tıkla"
            : "GamePiP — Oyun İçi YouTube Overlay";
    }

    public static Icon CreateAppIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var bgBrush = new SolidBrush(Color.FromArgb(255, 15, 19, 30));
            using var borderPen = new Pen(Color.FromArgb(255, 225, 29, 72), 2.2f);
            using var path = RoundedRect(new Rectangle(2, 4, 28, 24), 6);
            g.FillPath(bgBrush, path);
            g.DrawPath(borderPen, path);

            using var playBrush = new SolidBrush(Color.FromArgb(255, 244, 63, 94));
            var triangle = new[]
            {
                new PointF(12.5f, 10.5f),
                new PointF(12.5f, 21.5f),
                new PointF(22.5f, 16.0f)
            };
            g.FillPolygon(playBrush, triangle);
        }

        IntPtr hIcon = bmp.GetHicon();
        try
        {
            using var temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(hIcon);
        }
    }

    private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
    {
        int diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _trayIcon.Dispose();
    }
}
