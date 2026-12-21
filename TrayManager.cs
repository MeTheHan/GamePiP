using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GamePiP;

public sealed class TrayManager : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly Icon _trayIcon;
    private readonly ToolStripMenuItem _visibilityMenuItem;
    private readonly ToolStripMenuItem _lockMenuItem;
    private readonly ToolStripMenuItem _changeKeyItem;
    private readonly ToolStripMenuItem _playPauseItem;
    private readonly ToolStripMenuItem _cornerMenu;
    private readonly ToolStripMenuItem _tlItem;
    private readonly ToolStripMenuItem _trItem;
    private readonly ToolStripMenuItem _blItem;
    private readonly ToolStripMenuItem _brItem;
    private readonly ToolStripMenuItem _sizeMenu;
    private readonly ToolStripMenuItem _sizeSItem;
    private readonly ToolStripMenuItem _sizeMItem;
    private readonly ToolStripMenuItem _sizeLItem;
    private readonly ToolStripMenuItem _exitItem;

    private bool _lastVisible = true;
    private bool _lastLocked;
    private string _lockKeyDisplay = "Ctrl + Alt + L";

    public TrayManager(
        Action onToggleVisibility,
        Action onToggleLock,
        Action onChangeLockHotkey,
        Action<OverlayCorner> onSnapCorner,
        Action<double, double> onSetSize,
        Action onPlayPause,
        Action onExit)
    {
        _trayIcon = CreateAppIcon();

        var menu = new ContextMenuStrip();

        _visibilityMenuItem = new ToolStripMenuItem("", null, (_, _) => onToggleVisibility());
        _lockMenuItem = new ToolStripMenuItem("", null, (_, _) => onToggleLock());
        _changeKeyItem = new ToolStripMenuItem("", null, (_, _) => onChangeLockHotkey());
        _playPauseItem = new ToolStripMenuItem("", null, (_, _) => onPlayPause());

        _cornerMenu = new ToolStripMenuItem("");
        _tlItem = new ToolStripMenuItem("", null, (_, _) => onSnapCorner(OverlayCorner.TopLeft));
        _trItem = new ToolStripMenuItem("", null, (_, _) => onSnapCorner(OverlayCorner.TopRight));
        _blItem = new ToolStripMenuItem("", null, (_, _) => onSnapCorner(OverlayCorner.BottomLeft));
        _brItem = new ToolStripMenuItem("", null, (_, _) => onSnapCorner(OverlayCorner.BottomRight));
        _cornerMenu.DropDownItems.AddRange([_tlItem, _trItem, _blItem, _brItem]);

        _sizeMenu = new ToolStripMenuItem("");
        _sizeSItem = new ToolStripMenuItem("", null, (_, _) => onSetSize(360, 202));
        _sizeMItem = new ToolStripMenuItem("", null, (_, _) => onSetSize(480, 270));
        _sizeLItem = new ToolStripMenuItem("", null, (_, _) => onSetSize(640, 360));
        _sizeMenu.DropDownItems.AddRange([_sizeSItem, _sizeMItem, _sizeLItem]);

        _exitItem = new ToolStripMenuItem("", null, (_, _) => onExit());

        menu.Items.Add(_visibilityMenuItem);
        menu.Items.Add(_lockMenuItem);
        menu.Items.Add(_changeKeyItem);
        menu.Items.Add(_playPauseItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_cornerMenu);
        menu.Items.Add(_sizeMenu);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_exitItem);

        _notifyIcon = new NotifyIcon
        {
            Icon = _trayIcon,
            Visible = true,
            ContextMenuStrip = menu
        };

        ApplyLanguage();
    }

    public void SetLockHotkeyText(string keyDisplay)
    {
        _lockKeyDisplay = keyDisplay;
        UpdateState(_lastVisible, _lastLocked);
    }

    public void ApplyLanguage()
    {
        _changeKeyItem.Text = Loc.T("tray.changekey");
        _playPauseItem.Text = Loc.T("tray.playpause");
        _cornerMenu.Text = Loc.T("tray.corners");
        _tlItem.Text = Loc.T("tray.corner.tl");
        _trItem.Text = Loc.T("tray.corner.tr");
        _blItem.Text = Loc.T("tray.corner.bl");
        _brItem.Text = Loc.T("tray.corner.br");
        _sizeMenu.Text = Loc.T("tray.size");
        _sizeSItem.Text = Loc.T("tray.size.s");
        _sizeMItem.Text = Loc.T("tray.size.m");
        _sizeLItem.Text = Loc.T("tray.size.l");
        _exitItem.Text = Loc.T("tray.exit");
        UpdateState(_lastVisible, _lastLocked);
    }

    public void UpdateState(bool isVisible, bool isLocked)
    {
        _lastVisible = isVisible;
        _lastLocked = isLocked;
        _visibilityMenuItem.Text = isVisible ? Loc.T("tray.hide") : Loc.T("tray.show");
        _lockMenuItem.Text = (isLocked ? Loc.T("tray.unlock") : Loc.T("tray.lock")).Replace("{key}", _lockKeyDisplay);

        string tip = (isLocked ? Loc.T("tray.tooltip.locked") : Loc.T("tray.tooltip.unlocked"))
            .Replace("{key}", _lockKeyDisplay);
        // NotifyIcon.Text max length is 63 chars in WinForms
        _notifyIcon.Text = tip.Length > 63 ? tip[..63] : tip;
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
