using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace GameLauncher.Services.Input;

/// <summary>Перемещение фокуса и нажатие элементов с джойстика.</summary>
public static class FocusNavigator
{
    public static void Move(FocusNavigationDirection direction)
    {
        if (Keyboard.FocusedElement is UIElement element)
            element.MoveFocus(new TraversalRequest(direction));
    }

    public static void Activate()
    {
        switch (Keyboard.FocusedElement)
        {
            case TextBox:
                OpenOnScreenKeyboard();
                break;
            case RadioButton radio:
                radio.IsChecked = true;
                break;
            case CheckBox check:
                check.IsChecked = check.IsChecked != true;
                break;
            case ButtonBase button:
                button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                break;
        }
    }

    public static void OpenOnScreenKeyboard()
    {
        try
        {
            Process.Start(new ProcessStartInfo("osk.exe") { UseShellExecute = true })?.Dispose();
        }
        catch (System.ComponentModel.Win32Exception e)
        {
            Trace.WriteLine("Экранная клавиатура не открылась: " + e.Message);
        }
    }
}
