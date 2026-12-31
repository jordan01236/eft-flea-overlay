using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace TarkovOverlay
{
    // The 3D maps. With the files in the folder 3d-maps beside the program this is the main window: the map with all our
    // panels around it (bridge3d.js), without internet. Without that folder the free page tarkovmapss.com/eft is shown over the flat map
    public sealed class Map3DWindow : Window
    {
        private const string Site = "https://tarkovmapss.com/eft/";

        private static readonly Dictionary<string, string> Pages = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "customs", "customs" }, { "streets-of-tarkov", "streets" }, { "ground-zero", "ground-zero" }, { "factory", "factory" }, { "woods", "woods" },
            { "interchange", "interchange" }, { "shoreline", "shoreline" }, { "reserve", "reserve" }, { "lighthouse", "lighthouse" }, { "the-lab", "the-lab" }
        };

        private const string LocalHost = "maps3d.example", IconHost = "icons3d.example"; // Only exist inside this window

        // Where each map is in his files. The last three do not exist yet, so the names are guesses
        private static readonly Dictionary<string, string[]> Folders = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "customs", new string[] { "Tarkov-Customs-Map", "eft/customs" } }, { "streets-of-tarkov", new string[] { "eft/streets" } }, { "ground-zero", new string[] { "eft/groundzero" } },
            { "factory", new string[] { "eft/factory" } }, { "woods", new string[] { "eft/woods" } }, { "interchange", new string[] { "eft/interchange" } }, { "shoreline", new string[] { "eft/shoreline" } },
            { "reserve", new string[] { "eft/reserve" } }, { "lighthouse", new string[] { "eft/lighthouse" } }, { "the-lab", new string[] { "eft/labs" } },
            { "the-labyrinth", new string[] { "eft/labyrinth", "eft/the-labyrinth" } }, { "icebreaker", new string[] { "eft/icebreaker" } }, { "terminal", new string[] { "eft/terminal" } }
        };

        private readonly WebView2 _web = new WebView2();
        private readonly TextBlock _title = new TextBlock(), _message = new TextBlock();
        private readonly Button _browser;
        private string _page;
        private bool _ready, _pageReady;
        private readonly Dictionary<string, string> _sent = new Dictionary<string, string>();
        private readonly bool _main;
        private Rect _before; // Its place before it filled the screen

        public event Action<string, JsonElement> Asked; // What was clicked in the page
        public bool Full { get; private set; }
        public Dictionary<string, double[]> PanelPlaces;
        public event Action PanelMoved;
        private readonly Dictionary<string, PanelWindow> _panels = new Dictionary<string, PanelWindow>();
        private CoreWebView2Environment _env;

        public static bool Has(string map)
        {
            return map != null && (LocalFolder(map) != null || (!HasFolder && Pages.ContainsKey(map)));
        }

        public static string Root
        {
            get { return Path.Combine(Path.GetDirectoryName(Environment.ProcessPath), "3d-maps"); }
        }

        public static bool HasFolder
        {
            get { return Directory.Exists(Root); }
        }

        private static string LocalFolder(string map)
        {
            string[] names;
            if (!Folders.TryGetValue(map, out names)) return null;
            foreach (string n in names) if (File.Exists(Path.Combine(Root, n, "index.html"))) return n;
            return null;
        }

        // His page with our part added at the end of its script. His own file stays as it is, so a newer one can simply be put in its place
        private static void WritePage(string folder)
        {
            string dir = Path.Combine(Root, folder), page = File.ReadAllText(Path.Combine(dir, "index.html"));
            // Customs, Streets and Woods come without floors. His view of one floor of a building works there too once these exist
            if (!page.Contains("const FLOORS=")) page = page.Replace("<script type=\"module\">", "<script>window.FLOORS=[{name:''}];window.__FCUT={flat:{value:1e9},on:{value:0}};</script>\n<script type=\"module\">");
            int start = page.IndexOf("<script type=\"module\">", StringComparison.OrdinalIgnoreCase);
            int end = start < 0 ? -1 : page.IndexOf("</script>", start, StringComparison.OrdinalIgnoreCase);
            // His whole script is one { } block, and only code inside it can use his functions
            if (end > 0) end = page.LastIndexOf('}', end);
            if (end < start) throw new InvalidDataException("The files of this map are not as expected.");
            string up = folder.Contains("/") ? "../../" : "../";
            StringBuilder fonts = new StringBuilder("<style>");
            foreach (string[] f in new string[][] { new string[] { "500", "pb0EPO" }, new string[] { "600", "pbYF_O" }, new string[] { "700", "pa8FvO" } })
                fonts.Append("@font-face{font-family:Rajdhani;font-weight:" + f[0] + ";src:url(" + up + "fonts/woff2/LDI2apCSOBg7S-QT7" + f[1] + "reec.woff2) format('woff2')}");
            page = page.Substring(0, end) + Encoding.UTF8.GetString(LocalData.Read("bridge3d.js")) + page.Substring(end);
            page = page.Replace("<link href=\"" + up + "fonts/fonts.css\" rel=\"stylesheet\">", fonts + "</style>"); // That file points to a website
            string pictures = Path.Combine(Root, "overlay-pictures");
            Directory.CreateDirectory(pictures);
            foreach (string map in Folders.Keys)
            {
                byte[] picture = LocalData.Read(map + ".jpg");
                string file = Path.Combine(pictures, map + ".jpg");
                if (picture != null && (!File.Exists(file) || new FileInfo(file).Length != picture.Length)) File.WriteAllBytes(file, picture);
            }
            string to = Path.Combine(dir, "overlay.html");
            if (!File.Exists(to) || File.ReadAllText(to) != page) File.WriteAllText(to, page);
        }

        public Map3DWindow(bool main)
        {
            _main = main;
            Title = main ? "EFT Overlay" : "3D map";
            WindowStyle = WindowStyle.None;
            Background = new SolidColorBrush(Color.FromRgb(0x0B, 0x0D, 0x11));
            MinWidth = 480;
            MinHeight = 320;
            ShowInTaskbar = main;
            ShowActivated = false; // Coming up in a raid must not take you out of the game
            WindowStartupLocation = WindowStartupLocation.Manual;
            WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 0, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(0), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });

            DockPanel root = new DockPanel { Margin = new Thickness(main ? 3 : 5) };
            DockPanel bar = new DockPanel { Height = main ? 26 : 30, Background = Brushes.Transparent };
            bar.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (e.ClickCount == 2 && _main) ToggleFull(); else if (e.ButtonState == MouseButtonState.Pressed && !Full) DragMove(); };
            StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal };
            DockPanel.SetDock(buttons, Dock.Right);
            _browser = MakeButton("Open in browser", delegate { OpenInBrowser(_page == null ? Site : Site + "#" + _page); });
            if (main)
            {
                buttons.Children.Add(MakeButton("—", delegate { WindowState = WindowState.Minimized; }));
                buttons.Children.Add(MakeButton("☐", ToggleFull));
                buttons.Children.Add(MakeButton("✕", Close));
            }
            else
            {
                buttons.Children.Add(_browser);
                buttons.Children.Add(MakeButton("Back to the map  ×", Close));
            }
            bar.Children.Add(buttons);
            _title.Foreground = Brushes.White;
            _title.FontSize = 12.5;
            _title.FontWeight = FontWeights.SemiBold;
            _title.VerticalAlignment = VerticalAlignment.Center;
            _title.Margin = new Thickness(8, 0, 8, 0);
            _title.TextTrimming = TextTrimming.CharacterEllipsis;
            bar.Children.Add(_title);
            DockPanel.SetDock(bar, Dock.Top);
            root.Children.Add(bar);

            _message.Foreground = Brushes.White;
            _message.FontSize = 13;
            _message.TextWrapping = TextWrapping.Wrap;
            _message.TextAlignment = TextAlignment.Center;
            _message.VerticalAlignment = VerticalAlignment.Center;
            _message.Margin = new Thickness(40);
            Grid body = new Grid();
            body.Children.Add(_message);
            body.Children.Add(_web);
            root.Children.Add(body);
            Content = root;
            Closed += delegate { _web.Dispose(); };
            KeepSize(_web);
            NeverMaximized(this, delegate { if (_main && !Full) ToggleFull(); });
            // The panels in their own window come and go with the map
            IsVisibleChanged += delegate
            {
                foreach (PanelWindow p in _panels.Values)
                {
                    if (!IsVisible) { p.Hide(); continue; }
                    if (p.WindowState == WindowState.Maximized && !p.IsVisible) p.WindowState = WindowState.Normal;
                    p.Show();
                }
            };
        }

        // Dragging a window to the top of the screen or Win+Up maximizes it. Windows cannot show such a window again without taking you out of
        // the game, so it becomes a normal one at once, and the map fills the screen in its own way
        internal static void NeverMaximized(Window w, Action instead)
        {
            w.StateChanged += delegate
            {
                if (w.WindowState == WindowState.Maximized) w.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Send, new Action(delegate
                {
                    if (w.WindowState != WindowState.Maximized) return;
                    w.WindowState = WindowState.Normal;
                    if (instead != null) instead();
                }));
            };
        }

        // The browser only takes over its size when that changes while it can be seen; without this it stays 0 x 0 after the start
        internal static void KeepSize(WebView2 web)
        {
            web.IsVisibleChanged += delegate
            {
                if (!web.IsVisible) return;
                web.Margin = new Thickness(0, 0, 0, 1);
                web.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(delegate { web.Margin = new Thickness(0); }));
            };
        }

        // The page opens an empty window for a panel and fills it itself, so everything in it keeps working
        private async void OpenPanel(string name, CoreWebView2NewWindowRequestedEventArgs e)
        {
            using (e.GetDeferral())
            {
                e.Handled = true;
                PanelWindow panel = null;
                try
                {
                    PanelWindow old;
                    if (_panels.TryGetValue(name, out old)) old.Close();
                    double[] place;
                    if (PanelPlaces == null || !PanelPlaces.TryGetValue(name, out place)) place = null;
                    panel = _panels[name] = new PanelWindow(name, place, this);
                    panel.PutBack += delegate { Send("popclosed", name, true); };
                    panel.Closed += delegate { PanelWindow now; if (_panels.TryGetValue(name, out now) && now == panel) _panels.Remove(name); };
                    panel.Moved += delegate(double[] at)
                    {
                        if (PanelPlaces != null) PanelPlaces[name] = at;
                        if (PanelMoved != null) PanelMoved();
                    };
                    panel.Show();
                    if (!IsVisible) panel.Hide();
                    CoreWebView2 core = await panel.Load(_env);
                    MapHosts(core);
                    e.NewWindow = core;
                }
                catch (Exception)
                {
                    if (panel != null) panel.Close();
                    Send("popclosed", name, true);
                }
            }
        }

        private static void MapHosts(CoreWebView2 core)
        {
            string icons = Path.Combine(StateStore.GetFolder(), "icons");
            Directory.CreateDirectory(icons);
            core.SetVirtualHostNameToFolderMapping(LocalHost, Root, CoreWebView2HostResourceAccessKind.Allow);
            core.SetVirtualHostNameToFolderMapping(IconHost, icons, CoreWebView2HostResourceAccessKind.Allow);
        }

        internal static Button MakeButton(string text, Action click)
        {
            Button b = new Button { Content = text, Foreground = Brushes.White, Background = new SolidColorBrush(Color.FromRgb(0x1D, 0x21, 0x28)), BorderThickness = new Thickness(0), Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(6, 3, 0, 3), Focusable = false, Cursor = Cursors.Hand };
            b.Click += delegate { click(); };
            return b;
        }

        // Not the usual maximizing, which covers the taskbar with a window without a frame
        public void ToggleFull()
        {
            Full = !Full;
            if (!Full)
            {
                Left = _before.Left; Top = _before.Top; Width = _before.Width; Height = _before.Height;
                return;
            }
            _before = new Rect(Left, Top, Width, Height);
            System.Drawing.Rectangle area = System.Windows.Forms.Screen.FromHandle(new System.Windows.Interop.WindowInteropHelper(this).EnsureHandle()).WorkingArea;
            Matrix m = PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
            Left = area.Left * m.M11; Top = area.Top * m.M22; Width = area.Width * m.M11; Height = area.Height * m.M22;
        }

        public Rect NormalPlace
        {
            get { return Full ? _before : new Rect(Left, Top, Width, Height); }
        }

        public void ShowMap(TarkovMapData map)
        {
            string page = LocalFolder(map.NormalizedName);
            _browser.Visibility = HasFolder ? Visibility.Collapsed : Visibility.Visible;
            if (page != null) page = "https://" + LocalHost + "/" + page + "/overlay.html";
            else if (HasFolder || !Pages.TryGetValue(map.NormalizedName, out page))
            {
                _page = null;
                _title.Text = map.Name + " · no 3D map yet";
                Say("There is no 3D map of " + map.Name + " yet." + (HasFolder ? "\nWhen a new map is made, put its new files in the folder 3d-maps." : ""));
                return;
            }
            _title.Text = map.Name + (_main ? " · TarkovOverlay" : " in 3D · TarkovOverlay");
            if (page == _page) return;
            _page = page;
            _pageReady = false;
            Go();
        }

        private void Say(string text)
        {
            _message.Text = text;
            _web.Visibility = Visibility.Hidden;
        }

        private async void Go()
        {
            try
            {
                if (!_ready)
                {
                    Say("Loading the 3D map...");
                    CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(StateStore.GetFolder(), "web3d"));
                    await _web.EnsureCoreWebView2Async(env);
                    if (_ready) return; // Another map was chosen meanwhile and got here first
                    _ready = true;
                    CoreWebView2 core = _web.CoreWebView2;
                    _env = env;
                    if (HasFolder) MapHosts(core);
                    core.WebMessageReceived += OnMessage;
                    // Dark at first, like the overlay; his own button changes it
                    await core.AddScriptToExecuteOnDocumentCreatedAsync("if(location.host==='" + LocalHost + "'&&localStorage.getItem('eft3dDark')===null)localStorage.setItem('eft3dDark','1')");
                    core.Settings.AreDevToolsEnabled = false;
                    core.Settings.AreBrowserAcceleratorKeysEnabled = !_main; // F5 and the like would only get in the way
                    core.Settings.AreDefaultContextMenusEnabled = !_main;
                    core.Settings.IsStatusBarEnabled = false;
                    core.Settings.IsPasswordAutosaveEnabled = false;
                    core.Settings.IsGeneralAutofillEnabled = false;
                    core.PermissionRequested += delegate(object s, CoreWebView2PermissionRequestedEventArgs e) { e.State = CoreWebView2PermissionState.Deny; };
                    core.DownloadStarting += delegate(object s, CoreWebView2DownloadStartingEventArgs e) { e.Cancel = true; };
                    // Only the maps open in here; every other link goes to your own browser
                    core.NewWindowRequested += delegate(object s, CoreWebView2NewWindowRequestedEventArgs e)
                    {
                        if (_main && e.Name.StartsWith("ov-", StringComparison.Ordinal)) { OpenPanel(e.Name.Substring(3), e); return; }
                        e.Handled = true;
                        if (e.IsUserInitiated) OpenInBrowser(e.Uri);
                    };
                    core.NavigationStarting += delegate(object s, CoreWebView2NavigationStartingEventArgs e)
                    {
                        if (IsMapSite(e.Uri)) return;
                        e.Cancel = true;
                        if (e.IsUserInitiated) OpenInBrowser(e.Uri);
                    };
                    core.NavigationCompleted += delegate(object s, CoreWebView2NavigationCompletedEventArgs e)
                    {
                        if (e.IsSuccess) _web.Visibility = Visibility.Visible;
                        else if (e.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled)
                        {
                            _page = null; // So that the button tries again
                            Say((HasFolder ? "The 3D map could not be loaded from the folder 3d-maps." : "The 3D map could not be loaded. It comes from tarkovmapss.com and needs internet.") + "\nYour own map, routes and item finder work without it.");
                        }
                    };
                }
                if (_page == null) return;
                if (_page.StartsWith("https://" + LocalHost, StringComparison.Ordinal))
                {
                    WritePage(_page.Substring(LocalHost.Length + 9, _page.Length - LocalHost.Length - 9 - "/overlay.html".Length));
                    _web.CoreWebView2.Navigate(_page + "?" + DateTime.UtcNow.Ticks); // Never an older saved copy
                }
                // Only the part after # changes from map to map, which alone would not load the page anew
                else _web.CoreWebView2.Navigate(Site + "?map=" + _page + "#" + _page);
                _web.Visibility = Visibility.Visible;
            }
            catch (ObjectDisposedException) { }
            catch (Exception ex)
            {
                _page = null;
                Say("The 3D map could not be opened: " + ex.Message + (HasFolder ? "" : "\nUse \"Open in browser\" instead."));
            }
        }

        // Each kind of news is sent once, and again only when something in it changed
        public void Send(string kind, object what, bool always = false)
        {
            if (!_pageReady) return;
            string old, json = "{\"kind\":\"" + kind + "\",\"data\":" + JsonSerializer.Serialize(what) + "}";
            if (!always && _sent.TryGetValue(kind, out old) && old == json) return;
            _sent[kind] = json;
            _web.CoreWebView2.PostWebMessageAsJson(json);
        }

        private void OnMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            Uri from;
            if (!Uri.TryCreate(e.Source, UriKind.Absolute, out from) || from.Host != LocalHost) return;
            string cmd;
            JsonElement all;
            try
            {
                using (JsonDocument d = JsonDocument.Parse(e.WebMessageAsJson)) all = d.RootElement.Clone();
                cmd = all.GetProperty("cmd").GetString();
            }
            catch (Exception) { return; }
            if (cmd == "ready")
            {
                _pageReady = true;
                _sent.Clear();
            }
            // Not from inside the browser's own event: a click may close this window
            Dispatcher.BeginInvoke(new Action(delegate { if (Asked != null) Asked(cmd, all); }));
        }

        private static bool IsMapSite(string url)
        {
            Uri u;
            return Uri.TryCreate(url, UriKind.Absolute, out u) && u.Scheme == Uri.UriSchemeHttps && (u.Host == LocalHost || u.Host == "tarkovmapss.com" || u.Host == "www.tarkovmapss.com" || u.Host == "tarkovmapss.github.io");
        }

        public static void OpenInBrowser(string url)
        {
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u) || (u.Scheme != Uri.UriSchemeHttps && u.Scheme != Uri.UriSchemeHttp)) return;
            try { Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true }); }
            catch { }
        }
    }
}
