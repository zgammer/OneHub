using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace GameLauncher.Views;

/// <summary>
/// Всплывающая панель внутри главного окна. Не отдельные окна Windows,
/// чтобы всеми диалогами можно было управлять с джойстика.
/// </summary>
public sealed class OverlayHost(FrameworkElement root, TextBlock title, ContentControl content)
{
    private Action? _onCancel;

    public bool IsOpen => root.Visibility == Visibility.Visible;
    public event Action? Closed;

    /// <summary>Закрывать ли панель щелчком по затемнённому фону. Сбрасывается при каждом открытии.</summary>
    public bool ClosesOnOutsideClick { get; set; }

    public void Open(string heading, FrameworkElement body, Action? onCancel = null)
    {
        var previous = _onCancel;
        _onCancel = null;
        previous?.Invoke();

        _onCancel = onCancel;
        ClosesOnOutsideClick = false;
        title.Text = heading;
        content.Content = body;
        root.Visibility = Visibility.Visible;
        body.Dispatcher.BeginInvoke(DispatcherPriority.Input,
            () => body.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)));
    }

    /// <summary>Закрыть после выбора пользователя.</summary>
    public void Close()
    {
        _onCancel = null;
        root.Visibility = Visibility.Collapsed;
        content.Content = null;
        Closed?.Invoke();
    }

    /// <summary>Закрыть по Esc или кнопке B.</summary>
    public void Cancel()
    {
        var onCancel = _onCancel;
        Close();
        onCancel?.Invoke();
    }
}
