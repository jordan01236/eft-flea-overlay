using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace TarkovOverlay
{
    // One panel of the 3D map in a window of its own. The page of the map fills it; this is only the frame
    public sealed class PanelWindow : Window
    {
        private readonly WebView2 _web = new WebView2 { DefaultBackgroundColor = System.Drawing.Color.FromArgb(0x1C, 0x1F, 0x24) };
        private readonly TextBlock _title = new TextBlock { Foreground = Brushes.White, FontSize = 12.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 8, 0) };

        public event Action PutBack; // Closed with its button: the panel goes back into the map
        public event Action<double[]> Moved;

        public PanelWindow(string name, double[] place, Map3DWindow map)
        {
            _title.Text = char.ToUpperInvariant(name[0]) + name.Substring(1);
            Title = "EFT Overlay " + name;
            WindowStyle = WindowStyle.None;
            Background = new SolidColorBrush(Color.FromRgb(0x0B, 0x0D, 0x11));
            MinWidth = 270;
            MinHeight = 220;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = map.Topmost;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Rect all = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
            Rect r = place != null && place.Length == 4 && place[2] > 0 && place[3] > 0 ? new Rect(place[0], place[1], place[2], place[3]) : Rect.Empty;
            Rect seen = r.IsEmpty ? r : Rect.Intersect(all, r);
            if (seen.IsEmpty || seen.Width < 100 || seen.Height < 100 || r.Top < all.Top - 5) r = new Rect(map.Left + 100, map.Top + 60, 380, Math.Max(300, Math.Min(720, map.Height - 80)));
            Left = r.Left;
            Top = r.Top;
            Width = r.Width;
            Height = r.Height;
            WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 0, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(0), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });

            DockPanel root = new DockPanel { Margin = new Thickness(4) }, bar = new DockPanel { Height = 26, Background = Brushes.Transparent };
            bar.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
            Button close = Map3DWindow.MakeButton("✕", delegate { if (PutBack != null) PutBack(); Close(); });
            DockPanel.SetDock(close, Dock.Right);
            bar.Children.Add(close);
            bar.Children.Add(_title);
            DockPanel.SetDock(bar, Dock.Top);
            root.Children.Add(bar);
            root.Children.Add(_web);
            Content = root;
            Map3DWindow.KeepSize(_web);
            Map3DWindow.NeverMaximized(this, null);
            Closing += delegate { SavePlace(); };
            Deactivated += delegate { SavePlace(); };
            IsVisibleChanged += delegate { if (!IsVisible) SavePlace(); };
            Closed += delegate { _web.Dispose(); };
        }

        private void SavePlace()
        {
            if (Moved != null && WindowState == WindowState.Normal && !double.IsNaN(Left) && ActualWidth > 0) Moved(new double[] { Left, Top, ActualWidth, ActualHeight });
        }

        public async Task<CoreWebView2> Load(CoreWebView2Environment env)
        {
            await _web.EnsureCoreWebView2Async(env);
            CoreWebView2 core = _web.CoreWebView2;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.WindowCloseRequested += delegate { Dispatcher.BeginInvoke(new Action(Close)); };
            core.NewWindowRequested += delegate(object s, CoreWebView2NewWindowRequestedEventArgs e) { e.Handled = true; };
            core.NavigationStarting += delegate(object s, CoreWebView2NavigationStartingEventArgs e) { if (e.Uri != "about:blank") e.Cancel = true; };
            return core;
        }
    }
}
