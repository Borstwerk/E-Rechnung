using System.Windows;

namespace EInvoiceSender.App.Views;

/// <summary>
/// Begrenzt ein Fenster beim Öffnen auf den Platz über der Taskleiste
/// (ER-060-FIX-03).
///
/// Ohne das ragt das Hauptfenster auf einem Full-HD-Laptop mit 150 %
/// Skalierung oben aus dem Bildschirm, und Knöpfe am unteren Rand eines
/// Dialogs liegen hinter der Taskleiste. Der Inhalt rollt ohnehin.
/// </summary>
internal static class WindowFit
{
    /// <summary>Im Konstruktor aufrufen, bevor das Fenster seinen Platz bekommt.</summary>
    public static void ToWorkArea(Window window)
    {
        Rect area = SystemParameters.WorkArea;

        window.MinHeight = Math.Min(window.MinHeight, area.Height);
        window.MinWidth = Math.Min(window.MinWidth, area.Width);
        window.Height = Math.Min(window.Height, area.Height);
        window.Width = Math.Min(window.Width, area.Width);
    }
}
