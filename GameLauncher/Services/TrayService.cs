using WinForms = System.Windows.Forms;

namespace GameLauncher.Services;

/// <summary>Значок в области уведомлений.</summary>
public sealed class TrayService : IDisposable
{
    private readonly WinForms.NotifyIcon _icon;

    public TrayService(Action open, Action findGames, Action exit)
    {
        var menu = new WinForms.ContextMenuStrip();
        menu.Items.Add(Strings.TrayOpen, null, (_, _) => open());
        menu.Items.Add(Strings.FindGames, null, (_, _) => findGames());
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add(Strings.TrayExit, null, (_, _) => exit());

        _icon = new WinForms.NotifyIcon
        {
            Icon = LoadIcon(),
            Text = "OneHub",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == WinForms.MouseButtons.Left) open();
        };
    }

    private static System.Drawing.Icon LoadIcon()
    {
        var resource = System.Windows.Application.GetResourceStream(
            new Uri("pack://application:,,,/Assets/OneHub.ico"))!;
        using var stream = resource.Stream;
        return new System.Drawing.Icon(stream, WinForms.SystemInformation.SmallIconSize);
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}
