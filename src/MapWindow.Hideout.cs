using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TarkovOverlay
{
    public class HideoutNeed
    {
        public string ItemId;
        public int Count;
        public bool FoundInRaid;
    }

    public class HideoutLevel
    {
        public int Level;
        public List<HideoutNeed> Items = new List<HideoutNeed>();
        public List<KeyValuePair<string, int>> Stations = new List<KeyValuePair<string, int>>(); // Station id and its level
        public List<string> Traders = new List<string>(); // "Ragman level 2"
    }

    public class HideoutStation
    {
        public string Id, Name;
        public List<HideoutLevel> Levels = new List<HideoutLevel>();

        public static List<HideoutStation> Load(string mode)
        {
            Dictionary<string, object> root = Json.ParseObject(Http.GetData(mode, "hideout"));
            Dictionary<string, string> en = MapDataService.ParseStringTable(Http.GetData(mode, "hideout_en"));
            List<HideoutStation> all = new List<HideoutStation>();
            foreach (object raw in ((Dictionary<string, object>)root["data"]).Values)
            {
                Dictionary<string, object> s = raw as Dictionary<string, object>;
                if (s == null || Text(s, "normalizedName") == "christmas-tree") continue; // Only there in the holidays
                HideoutStation st = new HideoutStation { Id = Text(s, "id"), Name = Text(s, "name") };
                string name;
                if (en.TryGetValue(st.Name, out name)) st.Name = name;
                foreach (Dictionary<string, object> l in Rows(s, "levels"))
                {
                    HideoutLevel level = new HideoutLevel { Level = Number(l, "level") };
                    foreach (Dictionary<string, object> r in Rows(l, "itemRequirements"))
                    {
                        object a;
                        Dictionary<string, object> attributes = r.TryGetValue("attributes", out a) ? a as Dictionary<string, object> : null;
                        level.Items.Add(new HideoutNeed { ItemId = Text(r, "item"), Count = Number(r, "count"), FoundInRaid = attributes != null && Text(attributes, "foundInRaid").Equals("true", StringComparison.OrdinalIgnoreCase) });
                    }
                    foreach (Dictionary<string, object> r in Rows(l, "stationLevelRequirements"))
                        if (Text(r, "station") != st.Id) level.Stations.Add(new KeyValuePair<string, int>(Text(r, "station"), Number(r, "level")));
                    foreach (Dictionary<string, object> r in Rows(l, "traderRequirements"))
                    {
                        string trader = TarkovApiService.TraderName(Text(r, "trader"));
                        int at = Math.Max(Number(r, "level"), Number(r, "value"));
                        if (trader.Length > 0 && at > 0) level.Traders.Add(trader + " level " + at);
                    }
                    st.Levels.Add(level);
                }
                st.Levels.Sort(delegate(HideoutLevel x, HideoutLevel y) { return x.Level.CompareTo(y.Level); });
                all.Add(st);
            }
            all.Sort(delegate(HideoutStation x, HideoutStation y) { return string.Compare(x.Name, y.Name, StringComparison.OrdinalIgnoreCase); });
            return all;
        }

        private static string Text(Dictionary<string, object> d, string key)
        {
            object v;
            return d.TryGetValue(key, out v) && v != null ? Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) : "";
        }

        private static int Number(Dictionary<string, object> d, string key)
        {
            double n;
            return double.TryParse(Text(d, key), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out n) ? (int)n : 0;
        }

        private static List<Dictionary<string, object>> Rows(Dictionary<string, object> d, string key)
        {
            List<Dictionary<string, object>> rows = new List<Dictionary<string, object>>();
            object v;
            if (d.TryGetValue(key, out v) && v is ArrayList) foreach (object o in (ArrayList)v) if (o is Dictionary<string, object>) rows.Add((Dictionary<string, object>)o);
            return rows;
        }
    }

    // The Hideout tab: what every station needs next, and how much of it is in your stash.
    // Tarkov's logs do not tell the levels of your hideout, so you click them once
    public partial class MapWindow
    {
        private Button _tabHideoutBtn;
        private TextBlock _tabHideoutText;
        private Border _tabHideoutUnderline;
        private List<HideoutStation> _hideout;
        private string _hideoutMode = "", _hideoutProblem;
        private Dictionary<string, Dictionary<string, int>> _hideoutLevels; // Per character: station id and its level
        private bool _hideoutAllLater;
        private readonly HashSet<string> _hideoutLater = new HashSet<string>();

        private static readonly Dictionary<string, Task<BitmapSource>> _icons = new Dictionary<string, Task<BitmapSource>>();
        private static readonly SemaphoreSlim _iconTurn = new SemaphoreSlim(6);

        private static string HideoutPath
        {
            get { return Path.Combine(StateStore.GetFolder(), "hideout.json"); }
        }

        private UIElement BuildHideoutTab()
        {
            _tabHideoutBtn = CreateTabButton("Hideout", out _tabHideoutText, out _tabHideoutUnderline);
            _tabHideoutBtn.Margin = new Thickness(13, 0, 0, 0);
            _tabHideoutBtn.ToolTip = "What each hideout station needs next, and what you already have";
            _tabHideoutBtn.Click += delegate { OpenBottomTab("hideout"); };
            return _tabHideoutBtn;
        }

        private void RefreshHideoutTab(bool active)
        {
            if (_tabHideoutText == null) return;
            _tabHideoutText.Foreground = active ? TextPrimaryBrush : TextMutedBrush;
            _tabHideoutUnderline.Background = active ? AppleYellowBrush : Brushes.Transparent;
        }

        private Dictionary<string, int> MyHideout()
        {
            if (_hideoutLevels == null)
            {
                try { if (File.Exists(HideoutPath)) _hideoutLevels = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, int>>>(File.ReadAllText(HideoutPath)); }
                catch { }
                if (_hideoutLevels == null) _hideoutLevels = new Dictionary<string, Dictionary<string, int>>();
            }
            Dictionary<string, int> mine;
            if (!_hideoutLevels.TryGetValue(Quests.Current, out mine) || mine == null) _hideoutLevels[Quests.Current] = mine = new Dictionary<string, int>();
            return mine;
        }

        // The character was started anew in Tarkov: its hideout and stash are empty again. What was entered after that stays
        private void ForgetOldProfile(string profile, DateTime utc)
        {
            _stash.ClearBefore(profile, utc);
            MyHideout();
            if (_hideoutLevels.ContainsKey(profile) && File.Exists(HideoutPath) && File.GetLastWriteTimeUtc(HideoutPath) < utc)
            {
                _hideoutLevels.Remove(profile);
                SaveHideout();
            }
            UpdateQuestsFromStash();
            RefreshMapAndLists();
        }

        private void SetHideoutLevel(string station, int level)
        {
            MyHideout()[station] = level;
            SaveHideout();
            RebuildBottomList();
        }

        private void SaveHideout()
        {
            try
            {
                string tmp = HideoutPath + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(_hideoutLevels));
                File.Move(tmp, HideoutPath, true);
            }
            catch { }
        }

        private void LoadHideout()
        {
            string mode = TarkovApiService.NormalizeMode(_state.GameMode);
            if (_hideoutMode == mode) return;
            _hideoutMode = mode;
            _hideout = null;
            _hideoutProblem = null;
            Task.Run(delegate
            {
                List<HideoutStation> loaded = null;
                try { loaded = HideoutStation.Load(mode); }
                catch { }
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (_hideoutMode != mode) return;
                    _hideout = loaded;
                    if (loaded == null) _hideoutProblem = "The hideout list could not be loaded. It needs internet the first time.";
                    Sync3D();
                    if (_isSheetExpanded && _activeBottomTab == "hideout") RebuildBottomList();
                }));
            });
        }

        private void RebuildHideoutList()
        {
            RefreshItemPrices(); // Also has the names of all items
            LoadHideout();
            if (_hideout == null)
            {
                AddItemNote(_hideoutProblem ?? "Loading the hideout...", TextSecondaryBrush);
                if (_hideoutProblem == null) return;
                Button again = CreateFilterButton("Try again");
                again.HorizontalAlignment = HorizontalAlignment.Left;
                again.Click += delegate { _hideoutMode = ""; RebuildBottomList(); };
                _bottomListPanel.Children.Add(again);
                return;
            }

            Dictionary<string, int> mine = MyHideout(), have = new Dictionary<string, int>(), haveFir = new Dictionary<string, int>();
            foreach (StashItem i in _stash.Of(Quests.Current).Items)
            {
                if (i.Ids.Count != 1) continue;
                int n;
                have[i.Ids[0]] = (have.TryGetValue(i.Ids[0], out n) ? n : 0) + i.Count;
                if (i.Fir == "yes") haveFir[i.Ids[0]] = (haveFir.TryGetValue(i.Ids[0], out n) ? n : 0) + i.Count;
            }

            int built = 0, total = 0, notSet = 0;
            HashSet<string> missing = new HashSet<string>(), ready = new HashSet<string>();
            foreach (HideoutStation s in _hideout)
            {
                int level;
                if (!mine.TryGetValue(s.Id, out level)) notSet++;
                total += s.Levels.Count;
                built += Math.Min(level, s.Levels.Count);
                HideoutLevel next = NextLevel(s, level);
                if (next == null) continue;
                foreach (HideoutNeed n in next.Items) if (!MoneyIds.Contains(n.ItemId)) (HaveFor(n, have, haveFir) >= n.Count ? ready : missing).Add(n.ItemId);
            }
            ready.ExceptWith(missing);

            DockPanel head = new DockPanel { Margin = new Thickness(8, 6, 8, 2) };
            Button later = CreateFilterButton(_hideoutAllLater ? "Hide later levels" : "Show all later levels");
            SetPicked(later, _hideoutAllLater);
            later.Click += delegate { _hideoutAllLater = !_hideoutAllLater; _hideoutLater.Clear(); RebuildBottomList(); };
            DockPanel.SetDock(later, Dock.Right);
            head.Children.Add(later);
            head.Children.Add(new TextBlock
            {
                Text = "My hideout · " + Quests.ProfileLabel + " · " + built + " of " + total + " levels built",
                FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = TextPrimaryBrush, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis
            });
            _bottomListPanel.Children.Add(head);
            AddItemNote("For the next levels: " + CountText(missing.Count, "different item") + " still to find, " + ready.Count + " ready. What you have comes from your stash screenshots. Click an item to see where it can be.", TextMutedBrush);
            if (notSet > 0) AddItemNote("Click the level you have at each station, once. " + notSet + " not set yet, and counted as not built.", AppleOrangeBrush);

            WrapPanel cards = new WrapPanel { Margin = new Thickness(4, 2, 0, 6) };
            foreach (HideoutStation s in _hideout) cards.Children.Add(CreateStationCard(s, mine, have, haveFir));
            _bottomListPanel.Children.Add(cards);
        }

        private static HideoutLevel NextLevel(HideoutStation s, int level)
        {
            return s.Levels.Find(delegate(HideoutLevel l) { return l.Level > level; });
        }

        private static int HaveFor(HideoutNeed need, Dictionary<string, int> have, Dictionary<string, int> haveFir)
        {
            int n;
            return (need.FoundInRaid ? haveFir : have).TryGetValue(need.ItemId, out n) ? n : 0;
        }

        private UIElement CreateStationCard(HideoutStation s, Dictionary<string, int> mine, Dictionary<string, int> have, Dictionary<string, int> haveFir)
        {
            int level;
            bool known = mine.TryGetValue(s.Id, out level);
            StackPanel body = new StackPanel();
            body.Children.Add(new TextBlock { Text = s.Name, FontSize = 13, FontWeight = FontWeights.Bold, Foreground = TextPrimaryBrush, TextTrimming = TextTrimming.CharacterEllipsis });

            System.Windows.Controls.Primitives.UniformGrid picker = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 };
            for (int i = 0; i <= s.Levels.Count; i++)
            {
                int to = i;
                bool picked = known && level == i;
                Border b = new Border { CornerRadius = new CornerRadius(4), Padding = new Thickness(0, 4, 0, 4), Cursor = Cursors.Hand, Background = picked ? AppleYellowBrush : Brushes.Transparent };
                b.Child = new TextBlock { Text = i == 0 ? "None" : i.ToString(), FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = picked ? Brushes.Black : TextPrimaryBrush, HorizontalAlignment = HorizontalAlignment.Center };
                b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; SetHideoutLevel(s.Id, to); };
                picker.Children.Add(b);
            }
            body.Children.Add(new Border { Background = BgOuterFrameBrush, CornerRadius = new CornerRadius(5), Padding = new Thickness(2), Margin = new Thickness(0, 5, 0, 5), Child = picker });

            HideoutLevel next = NextLevel(s, level);
            bool canBuild = false;
            if (next == null) body.Children.Add(new TextBlock { Text = "Fully built", FontSize = 11, Foreground = AppleGreenBrush });
            else
            {
                List<string> after = AfterWhat(next, mine);
                bool items = next.Items.TrueForAll(delegate(HideoutNeed n) { return HaveFor(n, have, haveFir) >= n.Count; });
                bool stations = next.Stations.TrueForAll(delegate(KeyValuePair<string, int> r) { int l; return mine.TryGetValue(r.Key, out l) && l >= r.Value; });
                canBuild = known && items && stations;
                body.Children.Add(new TextBlock
                {
                    Text = "Next is level " + next.Level + (after.Count > 0 ? ", after " + string.Join(", ", after) : "") + "." + (canBuild && after.Count == 0 ? " You have everything." : canBuild ? " You have all items." : ""),
                    FontSize = 11, Foreground = canBuild ? AppleGreenBrush : TextMutedBrush, TextWrapping = TextWrapping.Wrap
                });
                body.Children.Add(CreateNeeds(next, have, haveFir));

                List<HideoutLevel> rest = s.Levels.FindAll(delegate(HideoutLevel l) { return l.Level > next.Level; });
                if (rest.Count > 0)
                {
                    bool open = _hideoutAllLater || _hideoutLater.Contains(s.Id);
                    if (!_hideoutAllLater)
                    {
                        string range = rest.Count == 1 ? "Later level (" + rest[0].Level + ")" : "Later levels (" + rest[0].Level + " to " + rest[rest.Count - 1].Level + ")";
                        Button more = CreateFilterButton(open ? "Hide later levels" : range);
                        more.HorizontalAlignment = HorizontalAlignment.Stretch;
                        more.Background = BgPillStandbyBrush;
                        more.Margin = new Thickness(0, 4, 0, 0);
                        more.Click += delegate { if (!_hideoutLater.Remove(s.Id)) _hideoutLater.Add(s.Id); RebuildBottomList(); };
                        body.Children.Add(more);
                    }
                    if (open) foreach (HideoutLevel l in rest)
                    {
                        List<string> then = AfterWhat(l, mine);
                        body.Children.Add(new TextBlock { Text = "Level " + l.Level + (then.Count > 0 ? ", after " + string.Join(", ", then) : "") + ".", FontSize = 11, Foreground = TextMutedBrush, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 7, 0, 0) });
                        body.Children.Add(CreateNeeds(l, have, haveFir));
                    }
                }
            }
            return new Border { Width = 252, Margin = new Thickness(4), Padding = new Thickness(10, 8, 8, 8), CornerRadius = new CornerRadius(7), Background = BgPopoverItemBrush, BorderThickness = new Thickness(1.5), BorderBrush = canBuild ? BorderGreenNotchBrush : Brushes.Transparent, Child = body };
        }

        // Stations you still have to build first, and traders, whose levels are not known here
        private List<string> AfterWhat(HideoutLevel l, Dictionary<string, int> mine)
        {
            List<string> after = new List<string>();
            foreach (KeyValuePair<string, int> r in l.Stations)
            {
                int now;
                if (mine.TryGetValue(r.Key, out now) && now >= r.Value) continue;
                HideoutStation other = _hideout.Find(delegate(HideoutStation s) { return s.Id == r.Key; });
                if (other != null) after.Add(other.Name + " " + r.Value);
            }
            after.AddRange(l.Traders);
            return after;
        }

        private UIElement CreateNeeds(HideoutLevel l, Dictionary<string, int> have, Dictionary<string, int> haveFir)
        {
            WrapPanel wrap = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            foreach (HideoutNeed n in l.Items)
            {
                HideoutNeed need = n;
                FleaItemResult item = ItemById(n.ItemId);
                int got = HaveFor(n, have, haveFir);
                bool money = MoneyIds.Contains(n.ItemId), enough = got >= n.Count;
                string name = item != null ? item.Name : "Item";
                StackPanel one = new StackPanel { Width = 46, Margin = new Thickness(0, 0, 0, 4), Background = Brushes.Transparent };
                Grid picture = new Grid { Width = 40, Height = 40, Background = BgSearchBrush };
                TextBlock shortName = new TextBlock { Text = item != null ? item.ShortName : "?", FontSize = 9, Foreground = TextMutedBrush, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                Image image = new Image { Stretch = Stretch.Uniform };
                picture.Children.Add(shortName);
                picture.Children.Add(image);
                ShowIcon(n.ItemId, image, shortName);
                one.Children.Add(picture);
                string sign = n.ItemId == "5696686a4bdc2da3298b456a" ? "$" : n.ItemId == "569668774bdc2da2298b4568" ? "€" : "₽";
                string count = money ? sign + ShortMoney(n.Count) : Math.Min(got, n.Count) + "/" + n.Count;
                one.Children.Add(new TextBlock { Text = count, FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = enough ? AppleGreenBrush : TextPrimaryBrush, TextAlignment = TextAlignment.Center, Width = 46, Margin = new Thickness(-3, 1, 0, 0) });
                one.ToolTip = name + (money ? "" : "\nYou have " + got + " of " + n.Count) + (n.FoundInRaid ? "\nMust be found in raid" : "") + (money || item == null ? "" : "\nClick to see where it can be");
                if (!money && item != null)
                {
                    one.Cursor = Cursors.Hand;
                    one.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; FindItem(item); };
                }
                wrap.Children.Add(one);
            }
            return wrap;
        }

        private static string ShortMoney(int n)
        {
            if (n >= 1000000) return (n / 1000000.0).ToString("0.##") + "M";
            return n >= 1000 ? (n / 1000.0).ToString("0.#") + "k" : n.ToString();
        }

        // Pictures come from tarkov.dev once and are then kept on disk, so they also show without internet
        private async void ShowIcon(string id, Image image, TextBlock instead)
        {
            Task<BitmapSource> load;
            if (!_icons.TryGetValue(id, out load)) _icons[id] = load = LoadIcon(id);
            BitmapSource picture = await load;
            if (picture == null) { _icons.Remove(id); return; } // The short name stays, and it is tried again next time
            image.Source = picture;
            instead.Text = "";
        }

        private static string IconFolder
        {
            get { return Path.Combine(StateStore.GetFolder(), "icons"); }
        }

        private static async Task<BitmapSource> LoadIcon(string id)
        {
            foreach (char c in id) if (!Uri.IsHexDigit(c)) return null; // It becomes part of a file name
            if (id.Length != 24) return null;
            string folder = IconFolder, path = Path.Combine(folder, id + ".webp");
            await _iconTurn.WaitAsync();
            try
            {
                return await Task.Run(delegate
                {
                    byte[] data = File.Exists(path) ? File.ReadAllBytes(path) : null;
                    bool fresh = data == null;
                    if (fresh) data = Http.GetBytes("https://assets.tarkov.dev/" + id + "-icon.webp");
                    BitmapFrame f = BitmapFrame.Create(new MemoryStream(data), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                    f.Freeze();
                    if (fresh)
                    {
                        Directory.CreateDirectory(folder);
                        File.WriteAllBytes(path, data);
                    }
                    return (BitmapSource)f;
                });
            }
            catch { return null; }
            finally { _iconTurn.Release(); }
        }
    }
}
