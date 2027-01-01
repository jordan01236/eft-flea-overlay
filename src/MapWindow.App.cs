using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace TarkovOverlay
{
    // The 3D map as the main window. This class keeps doing the work (logs, screenshots, stash, routes) while its own flat map is hidden,
    // tells the page what to show, and does what is clicked there. The flat map shows when you choose it, and for maps without a 3D one
    public partial class MapWindow
    {
        private Map3DWindow _map3D;
        private bool _shown; // One of the two windows should be on screen
        private string _want = ""; // The open panels in the page that need a list of their own
        private Border _map3DChip;
        private readonly HashSet<string> _iconsAsked = new HashSet<string>();
        private Dictionary<string, List<QuestItemNeed>> _needsByRow = new Dictionary<string, List<QuestItemNeed>>();

        private bool Is3D
        {
            get { return !_state.Use2DMap && Map3DWindow.HasFolder && _activeMap != null && Map3DWindow.Has(_activeMap.NormalizedName); }
        }

        // ==================== WINDOWS ====================

        // On the flat map: back to the 3D one
        private UIElement Build3DButton()
        {
            _map3DChip = new Border
            {
                Background = AppleYellowBrush,
                CornerRadius = new CornerRadius(13),
                Padding = new Thickness(13, 4, 13, 5),
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 46, 12, 0),
                Cursor = Cursors.Hand,
                ToolTip = "The 3D map of this place, TarkovOverlay",
                Child = new TextBlock { Text = "Open 3D map", FontSize = 11.5, FontWeight = FontWeights.Bold, Foreground = Brushes.Black }
            };
            _map3DChip.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            _map3DChip.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; Toggle3D(); };
            return _map3DChip;
        }

        private void Toggle3D()
        {
            if (_activeMap == null) return;
            if (Map3DWindow.HasFolder) { Use2D(false); return; }
            // Without his files: his website, over this window
            if (_map3D != null) { _map3D.Close(); return; }
            _map3D = new Map3DWindow(false) { Owner = this, Topmost = Topmost, Left = Left + ShellShadowMargin, Top = Top + ShellShadowMargin, Width = Math.Max(480, ActualWidth - 2 * ShellShadowMargin), Height = Math.Max(320, ActualHeight - 2 * ShellShadowMargin) };
            _map3D.Closed += delegate { _map3D = null; };
            _map3D.Show();
            Sync3D();
        }

        private void Use2D(bool flat)
        {
            _state.Use2DMap = flat;
            StateStore.Save(_state);
            ClearPicked();
            _routePicks.Clear();
            if (Is3D || flat) ShowWithoutStealingFocus();
            RefreshMapAndLists();
        }

        private void HideAll()
        {
            _shown = false;
            Hide();
            if (_map3D != null) _map3D.Hide();
        }

        private void Show3D()
        {
            if (_map3D == null)
            {
                _map3D = new Map3DWindow(true) { Topmost = Topmost, PanelPlaces = _state.PanelPlaces ?? (_state.PanelPlaces = new Dictionary<string, double[]>()) };
                Place3D();
                _map3D.Asked += On3DAsked;
                _map3D.Closing += delegate(object s, System.ComponentModel.CancelEventArgs e)
                {
                    e.Cancel = true; // Like the flat map: it goes to the icon beside the clock
                    HideAll();
                };
                _map3D.IsVisibleChanged += delegate { if (!_map3D.IsVisible) Save3DPlace(); };
                _map3D.Deactivated += delegate { Save3DPlace(); };
                _map3D.PanelMoved += delegate { StateStore.Save(_state); };
            }
            if (!_map3D.IsVisible)
            {
                if (_map3D.WindowState == WindowState.Maximized) _map3D.WindowState = WindowState.Normal; // See NeverMaximized
                _map3D.Show();
            }
            IntPtr hwnd = new WindowInteropHelper(_map3D).Handle;
            if (_map3D.WindowState == WindowState.Minimized) NativeMethods.ShowWindow(hwnd, NativeMethods.SW_SHOWNOACTIVATE);
            NativeMethods.SetWindowPos(hwnd, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0, NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
            Sync3D();
        }

        // Where it was the last time if that is still on a screen, otherwise large on the second monitor
        private void Place3D()
        {
            Rect r = new Rect(_state.Map3DLeft, _state.Map3DTop, Math.Max(0, _state.Map3DWidth), Math.Max(0, _state.Map3DHeight));
            Rect all = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
            Rect seen = Rect.Intersect(all, r);
            if (r.Width < 480 || r.Height < 320 || seen.IsEmpty || seen.Width < 200 || seen.Height < 100 || r.Top < all.Top - 5)
            {
                double left, top, width, height;
                GetTargetScreenWorkArea(out left, out top, out width, out height, false);
                r = new Rect(left + width * 0.04, top + height * 0.04, Math.Max(480, width * 0.92), Math.Max(320, height * 0.92));
            }
            _map3D.Left = r.Left;
            _map3D.Top = r.Top;
            _map3D.Width = r.Width;
            _map3D.Height = r.Height;
            if (_state.Map3DFull) _map3D.Loaded += delegate { _map3D.ToggleFull(); };
        }

        private void Save3DPlace()
        {
            if (_map3D == null || _map3D.WindowState == WindowState.Minimized) return;
            Rect r = _map3D.NormalPlace;
            if (double.IsNaN(r.Left) || (r == new Rect(_state.Map3DLeft, _state.Map3DTop, _state.Map3DWidth, _state.Map3DHeight) && _state.Map3DFull == _map3D.Full)) return;
            _state.Map3DLeft = r.Left;
            _state.Map3DTop = r.Top;
            _state.Map3DWidth = r.Width;
            _state.Map3DHeight = r.Height;
            _state.Map3DFull = _map3D.Full;
            StateStore.Save(_state);
        }

        // Tells the 3D window everything that changed. Also changes over when the new map has no 3D version, or has one again
        private void Sync3D()
        {
            if (_activeMap == null) return;
            if (_map3DChip != null)
            {
                bool has = Map3DWindow.Has(_activeMap.NormalizedName);
                _map3DChip.Visibility = has ? Visibility.Visible : Visibility.Collapsed;
            }
            if (!Map3DWindow.HasFolder)
            {
                if (_map3D != null) _map3D.ShowMap(_activeMap);
                return;
            }
            if (_shown && Is3D != (_map3D != null && _map3D.IsVisible)) { ShowWithoutStealingFocus(); return; }
            if (!Is3D || _map3D == null || !_map3D.IsVisible) return;
            _map3D.ShowMap(_activeMap);
            _map3D.Send("main", State3D());
            _map3D.Send("settings", SettingsState());
            _map3D.Send("extra", ExtraState());
            List<string> wants = new List<string>(_want.Split(',')); // More than one when a panel has its own window
            if (wants.Contains("items")) _map3D.Send("items", ItemsState());
            if (wants.Contains("bring")) _map3D.Send("bring", BringState());
            if (wants.Contains("hideout")) _map3D.Send("hideout", HideoutState());
            if (wants.Contains("stash")) _map3D.Send("stash", StashState());
            if (wants.Contains("allquests")) _map3D.Send("allquests", AllQuestsState());
        }

        // ==================== WHAT IS CLICKED IN THE PAGE ====================

        private static string Str(JsonElement e, string name)
        {
            JsonElement v;
            return e.TryGetProperty(name, out v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
        }

        private static int Num(JsonElement e, string name)
        {
            JsonElement v;
            int n;
            return e.TryGetProperty(name, out v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out n) ? n : 0;
        }

        private void On3DAsked(string what, JsonElement e)
        {
            if (_activeMap == null) return;
            string id = Str(e, "id");
            if (what == "ready") { _want = ""; _iconsAsked.Clear(); Sync3D(); }
            else if (what == "map")
            {
                TarkovMapData map = FindMapByNorm(id);
                if (map != null && map != _activeMap) ShowMap(map, null);
            }
            else if (what == "flat") Use2D(true);
            else if (what == "look" && (id == "regular" || id == "pve" || id == "pvpseason")) Quests.Look(id);
            else if ((what == "done" || what == "active" || what == "open") && _activeMap.Quests.ContainsKey(id)) Quests.SetByHand(id, what);
            else if (what == "want") { _want = id; Sync3D(); }
            else if (what == "bringmap")
            {
                _bringMap = id;
                _bringMapFrom = _activeMap.NormalizedName;
                Sync3D();
            }
            else if (what == "plan") SetPlan(e);
            else if (what == "here") HereFromPage(e);
            else if (what == "have")
            {
                List<QuestItemNeed> needs;
                if (_needsByRow.TryGetValue(id, out needs)) Quests.SetHave(needs, Num(e, "n"));
            }
            else if (what == "level" && _hideout != null && _hideout.Exists(delegate(HideoutStation s) { return s.Id == id; })) { SetHideoutLevel(id, Num(e, "n")); Sync3D(); }
            else if (what == "set")
            {
                SettingRow row = _settingRows.Find(delegate(SettingRow r) { return r.Name == id; });
                string value = Str(e, "value");
                if (row == null || (row.Kind == "choice" && Array.IndexOf(row.Options, value) < 0)) return;
                row.Set(value);
                RefreshSettings();
            }
            else if (what == "key") KeyFromPage(id);
            else if (what == "welcomed") CloseWelcomeFromPage();
            else if (what == "welcome") ShowWelcome();
            else if (what == "forget") Quests.Reset();
            else if (what == "find") RankFor(id);
            else if (what == "search") SearchFor(id);
            else if (what == "price") PriceFor(id);
            else if (what == "wiki" && _activeMap.Quests.ContainsKey(id)) Map3DWindow.OpenInBrowser("https://escapefromtarkov.fandom.com/wiki/" + Uri.EscapeDataString(_activeMap.Quests[id].Name.Replace(' ', '_')));
            else if (what == "icon" && _iconsAsked.Add(id)) SendIcon(id);
            else if (what == "stash") StashAsked(Str(e, "act"), id, Str(e, "value"));
        }

        // A middle click on the 3D map; without a place it takes the mark away
        private void HereFromPage(JsonElement e)
        {
            double x, y, z;
            if (Str(e, "map") != _activeMap.NormalizedName) return; // Clicked while the map was changing
            if (Real(e, "x", out x) && Real(e, "y", out y) && Real(e, "z", out z)) MarkMe(-x, y, z, true);
            else if (_lastLocation != null && _lastLocation.ByHand)
            {
                _lastLocation = null;
                RefreshMapAndLists();
            }
        }

        private static bool Real(JsonElement e, string name, out double n)
        {
            JsonElement v;
            n = 0;
            return e.TryGetProperty(name, out v) && v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out n) && Math.Abs(n) < 100000;
        }

        private async void SendIcon(string id)
        {
            if (await LoadIcon(id) != null || File.Exists(Path.Combine(IconFolder, Path.GetFileName(id) + ".webp"))) { if (_map3D != null) _map3D.Send("icon-" + id, id); }
            else _iconsAsked.Remove(id); // Tried again when it is shown again
        }

        private void CloseWelcomeFromPage()
        {
            CloseWelcome();
            Sync3D();
        }

        private void KeyFromPage(string code)
        {
            Key key;
            if (code.StartsWith("Numpad", StringComparison.Ordinal) && code.Length == 7) code = "NumPad" + code.Substring(6);
            else if (code == "ScrollLock") code = "Scroll";
            else if (code == "PrintScreen") code = "Snapshot";
            else if (code == "Backspace") code = "Back";
            if (!Enum.TryParse(code, out key)) return;
            if (_waitingChosen != null) TakeChosenKey(key);
            else if (_waitingForKey) TakeScreenshotKey(key);
        }

        // The steps to visit, by quest and text. The order is worked out here, from where you are
        private void SetPlan(JsonElement e)
        {
            _routePicks.Clear();
            _routeMap = _activeMap.NormalizedName;
            ClearPicked();
            JsonElement steps;
            if (e.TryGetProperty("steps", out steps) && steps.ValueKind == JsonValueKind.Array) foreach (JsonElement s in steps.EnumerateArray())
            {
                string quest = Str(s, "q"), text = Str(s, "t");
                MapTaskSpot spot = _activeMap.Tasks.Find(delegate(MapTaskSpot t) { return !t.NoPlace && t.QuestId == quest && t.ObjectiveText == text; });
                if (spot != null && !_routePicks.Contains(spot.UniqueKey)) _routePicks.Add(spot.UniqueKey);
            }
            RefreshMapAndLists();
        }

        // ==================== MAPS, QUESTS, POSITION, EXITS ====================

        private int ActiveQuestsOn(TarkovMapData map)
        {
            HashSet<string> ids = new HashSet<string>();
            foreach (MapTaskSpot t in map.Tasks) if (!t.Optional && Quests.StatusOf(t.QuestId) == "active") ids.Add(t.QuestId);
            return ids.Count;
        }

        private static bool HasPlace(MapTaskSpot t)
        {
            return !t.NoPlace;
        }

        // In the page x runs the other way than in the game, and so do its angles
        private static double[] Page(double x, double y, double z)
        {
            return new double[] { -x, y, z };
        }

        private object State3D()
        {
            bool here = HasLivePositionOnActiveMap();
            List<object> maps = new List<object>(), quests = new List<object>();
            foreach (TarkovMapData m in _maps) maps.Add(new { id = m.NormalizedName, name = m.Name, count = ActiveQuestsOn(m), has = Map3DWindow.Has(m.NormalizedName) });

            List<MapTaskSpot> all = new List<MapTaskSpot>(_activeMap.Tasks);
            all.AddRange(_activeMap.AnyMapTasks);
            Dictionary<string, List<MapTaskSpot>> byQuest = new Dictionary<string, List<MapTaskSpot>>();
            foreach (MapTaskSpot t in all)
            {
                if (t.Optional || Quests.StatusOf(t.QuestId) != "active") continue;
                List<MapTaskSpot> list;
                if (!byQuest.TryGetValue(t.QuestId, out list)) byQuest[t.QuestId] = list = new List<MapTaskSpot>();
                list.Add(t);
            }
            List<List<MapTaskSpot>> order = new List<List<MapTaskSpot>>(byQuest.Values);
            order.Sort(delegate(List<MapTaskSpot> a, List<MapTaskSpot> b)
            {
                bool pa = a.Exists(HasPlace), pb = b.Exists(HasPlace);
                return pa != pb ? pb.CompareTo(pa) : string.Compare(a[0].TaskName, b[0].TaskName, StringComparison.OrdinalIgnoreCase);
            });
            foreach (List<MapTaskSpot> list in order)
            {
                List<object> steps = new List<object>();
                foreach (MapTaskSpot first in list)
                {
                    if (list.Find(delegate(MapTaskSpot t) { return t.ObjectiveText == first.ObjectiveText; }) != first) continue; // One step with several places
                    List<double[]> spots = new List<double[]>();
                    double closest = double.MaxValue;
                    foreach (MapTaskSpot t in list) if (HasPlace(t) && t.ObjectiveText == first.ObjectiveText)
                    {
                        List<double[]> places = t.Places.Count > 0 ? t.Places : new List<double[]> { new double[] { t.X, t.Y, t.Z } };
                        foreach (double[] p in places)
                        {
                            double d = here ? WalkFromMe(p[0], p[2]) : 0;
                            // The closest one is the first in the list
                            if (d < closest) { closest = d; spots.Insert(0, Page(p[0], p[1], p[2])); }
                            else spots.Add(Page(p[0], p[1], p[2]));
                        }
                    }
                    steps.Add(new { text = first.ObjectiveText, needs = first.Needs, spots = spots, d = here && spots.Count > 0 ? Math.Round(closest) : -1 });
                }
                QuestInfo q;
                quests.Add(new { id = list[0].QuestId, name = list[0].TaskName, trader = _activeMap.Quests.TryGetValue(list[0].QuestId, out q) ? q.Trader ?? "" : "", steps = steps });
            }
            object you = null;
            if (here) you = new { x = -_lastLocation.X, y = _lastLocation.Y, z = _lastLocation.Z, yaw = -_lastLocation.WorldYawDeg, hand = _lastLocation.ByHand, t = _lastLocation.FilePath + _lastLocation.TimestampLocal.Ticks, at = _lastLocation.TimestampLocal.ToString("HH:mm:ss") };
            return new
            {
                profile = Quests.ProfileLabel, since = Quests.Since, current = Quests.Current.StartsWith("pvpseason") ? "pvpseason" : Quests.Current, played = Quests.Played.StartsWith("pvpseason") ? "pvpseason" : Quests.Played,
                map = _activeMap.NormalizedName, mapName = _activeMap.Name, raid = _inRaid, maps = maps, quests = quests, you = you, exits = ExitsState(here), exitsRead = HasRaidExtracts() ? _raidExtracts.Extracts.Count + " of " + _raidExtracts.Listed : "", wayOut = HasRaidExtracts() ? _wayOutAsked : "", plan = PlanState()
            };
        }

        private List<object> ExitsState(bool here)
        {
            List<MapExtractPoint> exits = new List<MapExtractPoint>(_activeMap.Extracts);
            exits.AddRange(_activeMap.Transits);
            if (here) exits.Sort(delegate(MapExtractPoint a, MapExtractPoint b) { return ExtractDistance(a).CompareTo(ExtractDistance(b)); });
            MapExtractPoint best = here ? ClosestExtract(GetFilteredExtracts()) : null;
            List<MapExtractPoint> open = RouteExits();
            List<object> list = new List<object>();
            foreach (MapExtractPoint x in exits)
                list.Add(new { name = x.Name, kind = x.Faction, note = x.Note, hostile = IsHostile(x), raid = HasRaidExtracts() && _raidExtracts.Extracts.Contains(x), p = Page(x.X, x.Y, x.Z), d = here ? Math.Round(ExtractDistance(x)) : -1, best = x == best, open = open.Contains(x), skip = x.Skip });
            return list;
        }

        private object PlanState()
        {
            MapRoute route = PlanRoute();
            if (route == null) return null;
            List<object> stops = new List<object>();
            for (int i = 0; i < route.Stops.Count; i++) stops.Add(new { q = route.Stops[i].QuestId, t = route.Stops[i].ObjectiveText, name = route.Stops[i].TaskName, leg = Math.Round(route.Legs[i]) });
            object end = null;
            if (route.End != null) end = new { name = route.EndName, note = route.EndNote, x = -route.End.Value.X, z = route.End.Value.Z, leg = Math.Round(route.Legs[route.Legs.Count - 1]), q = route.EndQuest != null ? route.EndQuest.QuestId : "", t = route.EndQuest != null ? route.EndQuest.ObjectiveText : "" };
            return new { stops = stops, end = end, total = Math.Round(route.Length), foot = route.OnFoot };
        }

        // What his map does not have: mine and sniper zones, and where the UN stands
        private object ExtraState()
        {
            List<object> zones = _activeMap.Hazards.ConvertAll(delegate(MapHazardZone h)
            {
                return (object)new { sniper = h.HazardType == "sniper", x = -h.X, z = h.Z, line = h.Outline == null ? new List<double[]>() : h.Outline.ConvertAll(delegate(WorldPoint2D p) { return new double[] { -p.X, p.Z }; }) };
            });
            List<object> un = _activeMap.UnSpawns.ConvertAll(delegate(MapUnSpawn u) { return (object)new { kind = u.Kind, x = -u.X, z = u.Z }; });
            return new { map = _activeMap.NormalizedName, zones = zones, un = un };
        }

        private object SettingsState()
        {
            List<object> rows = new List<object>();
            // The character is chosen above the quests, where its quests change with it. The step of Getting started is the same as the row "Screenshot key"
            foreach (SettingRow r in _settingRows)
                if (r.Name != "Character" && r.Name != "Remember map buttons" && !r.Name.StartsWith("3.")) rows.Add(new { name = r.Name, kind = r.Kind, about = r.About().Trim(), value = r.Value(), options = r.Options });
            return new { rows = rows, waiting = _waitingForKey || _waitingChosen != null, welcome = _welcomeOpen };
        }

        private object AllQuestsState()
        {
            Dictionary<string, List<string>> maps = new Dictionary<string, List<string>>();
            foreach (TarkovMapData m in _maps) foreach (MapTaskSpot t in m.Tasks)
            {
                List<string> on;
                if (!maps.TryGetValue(t.QuestId, out on)) maps[t.QuestId] = on = new List<string>();
                if (!on.Contains(m.Name)) on.Add(m.Name);
            }
            List<QuestInfo> quests = new List<QuestInfo>(_activeMap.Quests.Values);
            SortQuests(quests);
            return quests.ConvertAll(delegate(QuestInfo q)
            {
                List<string> on;
                QuestMark mark = Quests.MarkOf(q.Id);
                return (object)new { id = q.Id, name = q.Name, t = mark == null ? 0 : mark.Time, hand = mark != null && mark.Hand, trader = q.Trader ?? "", level = q.MinLevel, side = q.Side ?? "", status = Quests.StatusOf(q.Id), maps = maps.TryGetValue(q.Id, out on) ? string.Join(", ", on) : "" };
            });
        }

        // ==================== WHAT TO BRING ====================

        private string _bringMap = "", _bringMapFrom = ""; // The map picked in that list, and the one that was shown then

        private object BringState()
        {
            RefreshItemPrices(); // Its pictures
            // A map picked there counts until another map is opened
            TarkovMapData map = _bringMapFrom == _activeMap.NormalizedName ? FindMapByNorm(_bringMap) ?? _activeMap : _activeMap;
            Dictionary<string, int> stash = StashCounts(false);
            List<string> order = new List<string>();
            Dictionary<string, List<MapTaskSpot>> byQuest = new Dictionary<string, List<MapTaskSpot>>();
            HashSet<string> here = new HashSet<string>();
            List<MapTaskSpot> all = new List<MapTaskSpot>(map.Tasks);
            all.AddRange(map.AnyMapTasks);
            foreach (MapTaskSpot t in all)
            {
                if (t.Optional || Quests.StatusOf(t.QuestId) != "active") continue;
                if (!byQuest.ContainsKey(t.QuestId))
                {
                    byQuest[t.QuestId] = new List<MapTaskSpot>();
                    order.Add(t.QuestId);
                }
                byQuest[t.QuestId].Add(t);
                if (!map.AnyMapTasks.Contains(t)) here.Add(t.QuestId);
            }
            order.Sort(delegate(string a, string b) { return string.Compare(byQuest[a][0].TaskName, byQuest[b][0].TaskName, StringComparison.OrdinalIgnoreCase); });
            List<object> quests = new List<object>();
            foreach (string id in order)
            {
                QuestInfo q;
                map.Quests.TryGetValue(id, out q);
                HashSet<string> seen = new HashSet<string>(), counted = new HashSet<string>();
                List<object> steps = new List<object>();
                foreach (MapTaskSpot t in byQuest[id])
                {
                    if (!seen.Add(t.ObjectiveText)) continue; // One step with several places
                    List<object> needs = new List<object>();
                    foreach (MapTaskSpot same in byQuest[id]) if (same.ObjectiveText == t.ObjectiveText) foreach (BringItem b in same.Bring)
                    {
                        List<string> ids = new List<string>(b.Ids);
                        ids.Sort(StringComparer.Ordinal);
                        string key = b.Kind + ":" + (ids.Count > 0 ? string.Join(",", ids) : b.Names[0]);
                        if (!counted.Add(b.Step + key)) continue;
                        int have = 0, n;
                        List<string> mine = new List<string>();
                        foreach (string item in b.Ids) if (stash.TryGetValue(item, out n) && n > 0)
                        {
                            have += n;
                            FleaItemResult known = ItemById(item);
                            if (known != null) mine.Add(known.Name);
                        }
                        // Also what was marked by hand under Items
                        if (q != null && b.Ids.Count > 0) foreach (QuestItemNeed need in q.Items) if (need.Kind == (b.Kind == "key" ? "key" : "place") && need.ItemIds.Exists(b.Ids.Contains)) have = Math.Max(have, Quests.HaveOf(need));
                        needs.Add(new { key = key, kind = b.Kind, names = b.Names, icon = b.Ids.Count > 0 ? b.Ids[0] : "", n = b.Count, have = have, mine = mine });
                    }
                    steps.Add(new { text = t.ObjectiveText, needs = needs });
                }
                quests.Add(new { id = id, name = byQuest[id][0].TaskName, trader = q != null ? q.Trader ?? "" : "", here = here.Contains(id), steps = steps });
            }
            return new { map = map.NormalizedName, name = map.Name, quests = quests, stash = _stash.Of(Quests.Current).UpdatedUtc.HasValue };
        }

        // ==================== ITEMS YOU NEED ====================

        private class NeedRow
        {
            public string Key, Name, Icon;
            public bool Now, IsKey, Fir, Money;
            public int Quests, Hideout, Have, NowCount;
            public List<object> For = new List<object>();
            public List<QuestItemNeed> Needs = new List<QuestItemNeed>(), LaterNeeds = new List<QuestItemNeed>();
        }

        private object ItemsState()
        {
            RefreshItemPrices(); // Also has the names of all items
            LoadHideout();
            Dictionary<string, NeedRow> rows = new Dictionary<string, NeedRow>();
            Func<string, NeedRow> row = delegate(string key)
            {
                NeedRow r;
                if (!rows.TryGetValue(key, out r)) rows[key] = r = new NeedRow { Key = key };
                return r;
            };
            foreach (QuestInfo q in _activeMap.Quests.Values)
            {
                string status = Quests.StatusOf(q.Id);
                if (status == "done") continue;
                foreach (QuestItemNeed n in q.Items)
                {
                    if (n.Optional || n.ItemIds.Count == 0) continue;
                    List<string> ids = new List<string>(n.ItemIds);
                    ids.Sort(StringComparer.Ordinal);
                    bool key = n.Kind == "key", active = status == "active";
                    NeedRow r = row((key ? "key:" : "") + string.Join(",", ids));
                    r.IsKey = key;
                    r.Name = (n.IsAnyOfKind ? "Any: " : "") + n.Text;
                    r.Icon = n.ItemIds[0];
                    r.Money = MoneyIds.Contains(n.ItemIds[0]);
                    r.Fir |= n.FoundInRaid;
                    r.Now |= active;
                    int have = Quests.HaveOf(n);
                    if (key) { r.Quests = 1; r.Have = Math.Max(r.Have, have); } // One key opens the door for all of them
                    else { r.Quests += n.Count; r.Have += have; }
                    if (active) r.NowCount += n.Count;
                    (active ? r.Needs : r.LaterNeeds).Add(n);
                    r.For.Add(new { n = n.Count, name = q.Name, who = q.Trader ?? "", fir = n.FoundInRaid, active = active, how = n.Kind });
                }
            }
            if (_hideout != null)
            {
                Dictionary<string, int> mine = MyHideout(), stash = StashCounts(false), total = new Dictionary<string, int>();
                foreach (HideoutStation s in _hideout)
                {
                    int level;
                    mine.TryGetValue(s.Id, out level);
                    HideoutLevel next = NextLevel(s, level);
                    foreach (HideoutLevel l in s.Levels) if (l.Level > level) foreach (HideoutNeed n in l.Items)
                    {
                        FleaItemResult item = ItemById(n.ItemId);
                        NeedRow r = row(n.ItemId);
                        if (r.Name == null) { r.Name = item != null ? item.Name : "Item"; r.Icon = n.ItemId; r.Money = MoneyIds.Contains(n.ItemId); }
                        r.Hideout += n.Count;
                        r.Now |= l == next;
                        if (l == next) r.NowCount += n.Count;
                        r.For.Add(new { n = n.Count, name = s.Name + " level " + l.Level, who = "hideout", fir = n.FoundInRaid, active = l == next, how = "" });
                    }
                }
                foreach (NeedRow r in rows.Values)
                {
                    if (r.Hideout == 0) continue;
                    // What is left in the stash after the quests took theirs
                    int left;
                    stash.TryGetValue(r.Key, out left);
                    foreach (QuestItemNeed n in r.Needs) left -= Quests.InStash(n);
                    foreach (QuestItemNeed n in r.LaterNeeds) left -= Quests.InStash(n);
                    QuestItemNeed own = HideoutHave(r.Key, r.Hideout);
                    r.Have += Math.Max(Quests.HaveOf(own), Math.Max(0, Math.Min(left, r.Hideout)));
                    r.LaterNeeds.Insert(0, own);
                }
            }
            _needsByRow = new Dictionary<string, List<QuestItemNeed>>();
            List<object> list = new List<object>();
            List<NeedRow> sorted = new List<NeedRow>(rows.Values);
            sorted.Sort(delegate(NeedRow a, NeedRow b) { int c = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); return c != 0 ? c : string.CompareOrdinal(a.Key, b.Key); });
            foreach (NeedRow r in sorted)
            {
                r.Needs.AddRange(r.LaterNeeds);
                _needsByRow[r.Key] = r.IsKey ? new List<QuestItemNeed> { r.Needs[0] } : r.Needs;
                list.Add(new { key = r.Key, name = r.Name, icon = r.Icon, now = r.Now, isKey = r.IsKey, fir = r.Fir, money = r.Money, quests = r.Quests, hideout = r.Hideout, have = r.Have, total = r.Quests + r.Hideout, nowCount = r.NowCount, what = r.For });
            }
            return new { rows = list, loading = _hideout == null && _hideoutProblem == null, problem = _hideoutProblem ?? "", notSet = _hideout == null ? 0 : _hideout.FindAll(delegate(HideoutStation s) { return !MyHideout().ContainsKey(s.Id); }).Count };
        }

        // Items put aside for the hideout are kept beside those for quests
        private static QuestItemNeed HideoutHave(string item, int count)
        {
            return new QuestItemNeed { Id = "hideout:" + item, Kind = "hand", ItemIds = new List<string> { item }, Text = "", Count = count };
        }

        private Dictionary<string, int> StashCounts(bool firOnly)
        {
            Dictionary<string, int> have = new Dictionary<string, int>();
            foreach (StashItem i in _stash.Of(Quests.Current).Items)
            {
                if (i.Ids.Count != 1 || (firOnly && i.Fir != "yes")) continue;
                int n;
                have[i.Ids[0]] = (have.TryGetValue(i.Ids[0], out n) ? n : 0) + i.Count;
            }
            return have;
        }

        // ==================== HIDEOUT ====================

        private object HideoutState()
        {
            RefreshItemPrices();
            LoadHideout();
            if (_hideout == null) return new { problem = _hideoutProblem ?? "", stations = new List<object>(), built = 0, total = 0, notSet = 0, missing = 0, ready = 0 };
            Dictionary<string, int> mine = MyHideout(), have = StashCounts(false), haveFir = StashCounts(true);
            HashSet<string> missing = new HashSet<string>(), ready = new HashSet<string>();
            int built = 0, total = 0, notSet = 0;
            List<object> stations = new List<object>();
            foreach (HideoutStation s in _hideout)
            {
                int level;
                bool known = mine.TryGetValue(s.Id, out level), can = known;
                if (!known) notSet++;
                total += s.Levels.Count;
                built += Math.Min(level, s.Levels.Count);
                HideoutLevel next = NextLevel(s, level);
                List<object> levels = new List<object>();
                foreach (HideoutLevel l in s.Levels)
                {
                    if (l.Level <= level) continue;
                    List<object> items = new List<object>();
                    foreach (HideoutNeed n in l.Items)
                    {
                        FleaItemResult item = ItemById(n.ItemId);
                        bool money = MoneyIds.Contains(n.ItemId);
                        int got = Math.Max(HaveFor(n, have, haveFir), Quests.HaveOf(HideoutHave(n.ItemId, int.MaxValue)));
                        if (l == next)
                        {
                            can &= got >= n.Count;
                            if (!money) (got >= n.Count ? ready : missing).Add(n.ItemId);
                        }
                        items.Add(new { id = n.ItemId, name = item != null ? item.Name : "Item", shortName = item != null ? item.ShortName : "?", have = got, count = n.Count, fir = n.FoundInRaid, money = money ? (n.ItemId == "5696686a4bdc2da3298b456a" ? "$" : n.ItemId == "569668774bdc2da2298b4568" ? "€" : "₽") + ShortMoney(n.Count) : "" });
                    }
                    if (l == next) can &= l.Stations.TrueForAll(delegate(KeyValuePair<string, int> r) { int o; return mine.TryGetValue(r.Key, out o) && o >= r.Value; });
                    levels.Add(new { level = l.Level, after = string.Join(", ", AfterWhat(l, mine)), items = items });
                }
                stations.Add(new { id = s.Id, name = s.Name, known = known, level = level, max = s.Levels.Count, can = can && next != null, levels = levels });
            }
            ready.ExceptWith(missing);
            return new { problem = "", stations = stations, built = built, total = total, notSet = notSet, missing = missing.Count, ready = ready.Count };
        }

        // ==================== STASH ====================

        private object StashState()
        {
            RefreshItemPrices();
            StashProfile p = _stash.Of(Quests.Current);
            if (_stashArea.StartsWith("box:") && !p.Boxes.Exists(delegate(StashBox b) { return b.Area == _stashArea; })) _stashArea = "";
            List<object> rows = new List<object>(), areas = new List<object>();
            List<string> notes = new List<string>();
            long worth = 0;
            int count = 0;
            if (_items != null) foreach (StashLine l in StashLines(p.Items.FindAll(delegate(StashItem i) { return _stashArea.Length == 0 || i.Area == _stashArea; })))
            {
                worth += l.Value;
                if (l.Item == null || !MoneyIds.Contains(l.Item.Id)) count += l.Count;
                List<object> which = new List<object>();
                if (l.NotSure) foreach (string id in l.Parts[0].Ids) if (ItemById(id) != null) which.Add(new { id = id, name = ItemById(id).Name });
                rows.Add(new
                {
                    key = l.Key, name = l.Name, icon = l.Item != null ? l.Item.Id : "", n = l.Count, fir = l.Fir, other = l.Other, unsure = l.Unsure, value = l.Value, each = l.Count > 0 ? l.Value / l.Count : 0,
                    quests = l.NotSure || l.Item == null ? "" : ActiveQuestsFor(l.Item.Id), needed = l.Needed, which = which, place = l.NotSure || l.Unsure > 0 ? PlaceOf(l.Parts[0]) : ""
                });
            }
            areas.Add(new { id = "", name = "Everything" });
            if (p.Items.Exists(delegate(StashItem i) { return i.Area == "stash"; })) areas.Add(new { id = "stash", name = "Stash" });
            foreach (StashBox b in p.Boxes) areas.Add(new { id = b.Area, name = b.Name });
            if (p.Rows > 0) notes.Add(p.RowsSeen.Count >= p.Rows ? "All " + p.Rows + " stash rows seen." : string.Format("{0} of {1} stash rows seen: {2}.", p.RowsSeen.Count, p.Rows, RowRanges(p.RowsSeen)));
            if (p.UpdatedUtc.HasValue) notes.Add("Updated " + p.UpdatedUtc.Value.ToLocalTime().ToString("MMM d HH:mm") + ".");
            if (_items != null && _items.Count > 0 && _items[0].FleaClosed) notes.Add("The season flea market is not open yet, so this counts what traders pay.");
            string unread = p.Unread != null && p.Unread.Count > 0 ? CountText(p.Unread.Count, "square") + " could not be read: " + SquareNames(p.Unread) + ". Take a picture of that part again with your mouse outside the stash." : "";
            return new { empty = p.Items.Count == 0, loading = _items == null, worth = worth, count = count, about = string.Join(" ", notes), note = _stashNote, bad = _stashNoteBad, unread = unread, areas = areas, area = _stashArea, files = StashFilesOnDisk(p).Count, rows = rows };
        }

        private void StashAsked(string act, string key, string value)
        {
            StashProfile p = _stash.Of(Quests.Current);
            if (act == "recent") ReadRecentScreenshots();
            else if (act == "clear") DeleteWholeStash();
            else if (act == "area") _stashArea = key;
            else if (act == "forget" && _stashArea.StartsWith("box:")) _stash.RemoveBox(Quests.Current, _stashArea);
            else if (act == "which" || act == "fir")
            {
                StashLine l = StashLines(p.Items).Find(delegate(StashLine o) { return o.Key == key; });
                if (l == null) return;
                foreach (StashItem i in l.Parts)
                {
                    if (act == "which" && i.Ids.Contains(value)) i.Ids = new List<string> { value };
                    else if (act == "fir" && i.Fir == "unsure" && (value == "yes" || value == "no")) i.Fir = value;
                    else continue;
                    i.ByHand = true;
                }
                _stash.Save();
            }
            Sync3D();
        }

        // ==================== FINDING ITEMS ====================

        private void RankFor(string name)
        {
            RefreshItemPrices();
            if (_items == null) return;
            FleaItemResult item = _items.Find(delegate(FleaItemResult i) { return !i.IsPreset && i.Name.Equals(name, StringComparison.OrdinalIgnoreCase); });
            if (item == null) return;
            RankMaps(item.Id, delegate(List<KeyValuePair<TarkovMapData, FindResult>> all)
            {
                if (_map3D == null) return;
                _map3D.Send("found", new { name = item.Name, maps = all.ConvertAll(delegate(KeyValuePair<TarkovMapData, FindResult> f) { return (object)new { id = f.Key.NormalizedName, name = f.Key.Name, places = f.Value.Spots.Count, per = PerRaidText(f.Value) }; }) }, true);
            });
        }

        private void SearchFor(string query)
        {
            RefreshItemPrices();
            if (_items == null || query.Trim().Length < 2) return;
            List<FleaItemResult> found = SearchItems(query, false, PlacedItems());
            _map3D.Send("search", new { q = query, rows = found.GetRange(0, Math.Min(8, found.Count)).ConvertAll(delegate(FleaItemResult i) { return (object)new { name = i.Name, shortName = i.ShortName }; }) }, true);
        }

        private void PriceFor(string query)
        {
            RefreshItemPrices();
            if (_items == null || query.Trim().Length < 2) return;
            List<FleaItemResult> found = SearchItems(query, true, null);
            _map3D.Send("price", new
            {
                q = query,
                rows = found.GetRange(0, Math.Min(12, found.Count)).ConvertAll(delegate(FleaItemResult i)
                {
                    return (object)new
                    {
                        id = i.Id, name = i.Name, preset = i.IsPreset,
                        flea = i.HasFleaPrice ? Rub(i.FleaSellPrice) : i.IsFleaBanned ? "Not on the flea market" : i.FleaClosed ? "Season flea not open yet" : "No flea offers",
                        trader = i.HasTraderPrice ? i.EffectiveBestTraderName + " " + Rub(i.EffectiveBestTraderPriceRub) : "No trader buys it",
                        slot = i.Slots > 1 ? Rub(i.BestPricePerSlot) + " per slot" : "", good = i.BestPricePerSlot >= _state.HighlightPerSlotThreshold, keep = CountToKeep(i.Id)
                    };
                })
            }, true);
        }
    }
}
