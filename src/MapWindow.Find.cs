using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace TarkovOverlay
{
    // The Find tab: every place where an item can be, with the odds, and which maps are best for it
    public partial class MapWindow
    {
        private static readonly SolidColorBrush FindPinkBrush = BrushFromHex("#FFFF2FD0");
        private const int BestSpots = 12;

        private Button _tabFindBtn;
        private TextBlock _tabFindText;
        private Border _tabFindUnderline;
        private string _findQuery = "";
        private FleaItemResult _findItem;
        private FindSpot _findPick;
        private FindResult _found;
        private string _foundFor = "";
        private List<KeyValuePair<TarkovMapData, FindResult>> _foundMaps; // Best first; null while it is being worked out
        private string _foundMapsFor = "";

        private UIElement BuildFindTab()
        {
            _tabFindBtn = CreateTabButton("Find item", out _tabFindText, out _tabFindUnderline);
            _tabFindBtn.Margin = new Thickness(13, 0, 0, 0);
            _tabFindBtn.ToolTip = "Where an item can be, with the odds";
            _tabFindBtn.Click += delegate { OpenBottomTab("find"); };
            return _tabFindBtn;
        }

        private void RefreshFindTab(bool active)
        {
            if (_tabFindText == null) return;
            _tabFindText.Foreground = active ? TextPrimaryBrush : _findItem != null ? FindPinkBrush : TextMutedBrush;
            _tabFindUnderline.Background = active ? AppleYellowBrush : Brushes.Transparent;
        }

        private void FindItem(FleaItemResult item)
        {
            _findItem = item;
            _findPick = null;
            _findQuery = "";
            ResetView(); // All its places at once
            _activeBottomTab = "find";
            SetSheetExpanded(true);
            RefreshMapAndLists();
        }

        private FindResult Found()
        {
            if (_findItem == null || _activeMap == null) return null;
            string key = _findItem.Id + "|" + _activeMap.NormalizedName + "|" + _state.GameMode;
            if (_foundFor == key) return _found;
            _found = ItemOdds.Find(_activeMap, _findItem.Id);
            _foundFor = key;
            _findPick = null; // It was a place on the map before
            return _found;
        }

        private bool FoundHere()
        {
            FindResult r = Found();
            return r != null && r.Spots.Count > 0;
        }

        private HashSet<string> _placed;
        private List<TarkovMapData> _placedOf;

        // Items that lie somewhere on a map
        private HashSet<string> PlacedItems()
        {
            if (_placedOf == _maps) return _placed;
            _placedOf = _maps;
            _placed = new HashSet<string>();
            foreach (TarkovMapData m in _maps) ItemOdds.AddItems(m, _placed);
            return _placed;
        }

        // The other maps are read in the background
        private void RankMaps()
        {
            string key = _findItem.Id + "|" + _state.GameMode;
            if (_foundMapsFor == key) return;
            _foundMapsFor = key;
            _foundMaps = null;
            RankMaps(_findItem.Id, delegate(List<KeyValuePair<TarkovMapData, FindResult>> all)
            {
                if (_foundMapsFor != key) return;
                _foundMaps = all;
                if (_isSheetExpanded && _activeBottomTab == "find") RebuildBottomList();
            });
        }

        private void RankMaps(string id, Action<List<KeyValuePair<TarkovMapData, FindResult>>> done)
        {
            List<TarkovMapData> maps = new List<TarkovMapData>(_maps);
            Task.Run(delegate
            {
                List<KeyValuePair<TarkovMapData, FindResult>> all = new List<KeyValuePair<TarkovMapData, FindResult>>();
                foreach (TarkovMapData m in maps)
                {
                    FindResult r = ItemOdds.Find(m, id);
                    if (r.Spots.Count > 0) all.Add(new KeyValuePair<TarkovMapData, FindResult>(m, r));
                }
                all.Sort(delegate(KeyValuePair<TarkovMapData, FindResult> a, KeyValuePair<TarkovMapData, FindResult> b)
                {
                    int c = b.Value.PerRaid.CompareTo(a.Value.PerRaid);
                    return c != 0 ? c : b.Value.Spots.Count.CompareTo(a.Value.Spots.Count);
                });
                Dispatcher.BeginInvoke(new Action(delegate { done(all); }));
            });
        }

        // ==================== LIST ====================

        private void RebuildFindList()
        {
            RefreshItemPrices(); // Also has the names of all items
            if (_findQuery.Length > 0 || _findItem == null)
            {
                AddFindSuggestions();
                return;
            }
            FindResult r = Found();
            RankMaps();

            DockPanel head = new DockPanel { Margin = new Thickness(8, 4, 8, 2) };
            Button clear = CreateInlineTextButton("Clear search", 11.5, FontWeights.SemiBold);
            clear.Foreground = AppleBlueBrush;
            clear.Click += delegate { _findItem = null; _findPick = null; RefreshMapAndLists(); };
            DockPanel.SetDock(clear, Dock.Right);
            head.Children.Add(clear);
            TextBlock title = new TextBlock { FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = TextPrimaryBrush, TextTrimming = TextTrimming.CharacterEllipsis };
            title.Inlines.Add(new System.Windows.Documents.Run(_findItem.Name));
            title.Inlines.Add(new System.Windows.Documents.Run(r.Spots.Count > 0 ? "   can be in " + CountText(r.Spots.Count, "place") + " on " + _activeMap.Name : "") { Foreground = FindPinkBrush, FontSize = 12, FontWeight = FontWeights.SemiBold });
            head.Children.Add(title);
            _bottomListPanel.Children.Add(head);

            if (r.Spots.Count == 0) AddItemNote("No known place on " + _activeMap.Name + ". It may come only from traders, bosses, crafts or quests.", TextSecondaryBrush);
            else
            {
                Dictionary<string, int> kinds = new Dictionary<string, int>();
                foreach (FindSpot s in r.Spots) kinds[s.Where] = kinds.ContainsKey(s.Where) ? kinds[s.Where] + 1 : 1;
                List<string> parts = new List<string>();
                foreach (KeyValuePair<string, int> kv in kinds) parts.Add(kv.Key + " " + kv.Value);
                AddItemNote(string.Join(" · ", parts), TextSecondaryBrush);
                AddItemNote(r.HasOdds ? "The odds are from March 2025, before Tarkov 1.0, and can be different now. For a container they include that it is there at all."
                    : "There are no odds for " + _activeMap.Name + ", only places.", AppleYellowSoftBrush);
                AddItemHeading("BEST ODDS · CLICK TO GO THERE");
                for (int i = 0; i < r.Spots.Count && i < BestSpots; i++) _bottomListPanel.Children.Add(CreateFindRow(r.Spots[i], i + 1));
            }

            AddItemHeading("BEST MAPS FOR IT");
            if (_foundMaps == null) AddItemNote("Looking at the other maps...", TextMutedBrush);
            else if (_foundMaps.Count == 0) AddItemNote("No map has a known place for it.", TextMutedBrush);
            else foreach (KeyValuePair<TarkovMapData, FindResult> kv in _foundMaps) _bottomListPanel.Children.Add(CreateFindMapRow(kv.Key, kv.Value));
        }

        private void AddFindSuggestions()
        {
            if (_findQuery.Length == 0)
            {
                AddItemNote("Type an item to see every place it can be, the odds, and the best maps for it. To find a room, search its key under Keys.", TextSecondaryBrush);
                return;
            }
            if (_items == null || _itemsMode != _state.GameMode)
            {
                AddItemNote(_itemsFailed ? "The list of items could not be loaded. Trying again in a minute." : "Loading items...", TextSecondaryBrush);
                return;
            }
            List<FleaItemResult> found = SearchItems(_findQuery, false, PlacedItems());
            if (found.Count == 0) AddItemNote("No item called \"" + _findQuery + "\" lies on any map.", TextSecondaryBrush);
            for (int i = 0; i < found.Count && i < MaxFoundItems; i++)
            {
                FleaItemResult item = found[i];
                _bottomListPanel.Children.Add(CreateFindLine(item.Name, item.ShortName == item.Name ? "" : item.ShortName, "", TextPrimaryBrush, false, delegate { FindItem(item); }));
            }
        }

        private Border CreateFindLine(string text, string about, string right, Brush rightColor, bool picked, Action click)
        {
            DockPanel line = new DockPanel();
            TextBlock end = new TextBlock { Text = right, FontSize = 12.5, FontWeight = FontWeights.Bold, Foreground = rightColor, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
            DockPanel.SetDock(end, Dock.Right);
            line.Children.Add(end);
            TextBlock name = new TextBlock { FontSize = 12.5, Foreground = TextPrimaryBrush, TextTrimming = TextTrimming.CharacterEllipsis };
            name.Inlines.Add(new System.Windows.Documents.Run(text) { FontWeight = FontWeights.SemiBold });
            if (about.Length > 0) name.Inlines.Add(new System.Windows.Documents.Run("   " + about) { FontSize = 11, Foreground = TextMutedBrush });
            line.Children.Add(name);
            Brush rest = picked ? BgRowSelectedYellowBrush : Brushes.Transparent;
            Border row = new Border { Background = rest, BorderBrush = RowHairlineBrush, BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(8, 5, 8, 6), Cursor = Cursors.Hand, Child = line };
            row.MouseEnter += delegate { if (!picked) row.Background = BgRowHoverBrush; };
            row.MouseLeave += delegate { row.Background = rest; };
            row.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; click(); };
            return row;
        }

        private UIElement CreateFindRow(FindSpot spot, int number)
        {
            string about = spot.Place.Floor != null ? spot.Place.Floor.Name : "";
            if (HasLivePositionOnActiveMap()) about += (about.Length > 0 ? " · " : "") + string.Format("{0:0} m", WalkFromMe(spot.Place.X, spot.Place.Z));
            return CreateFindLine(number + ".  " + spot.Where, about, ItemOdds.Text(spot.Odds), spot.Odds < 0 ? TextMutedBrush : FindPinkBrush, _findPick == spot, delegate { GoToSpot(spot); });
        }

        private static string PerRaidText(FindResult r)
        {
            return !r.HasOdds ? "odds unknown" : r.PerRaid >= 0.095 ? string.Format("about {0:0.0} per raid", r.PerRaid) : r.PerRaid > 0 ? "one in " + Math.Round(1 / r.PerRaid).ToString("N0") + " raids" : "odds unknown";
        }

        private UIElement CreateFindMapRow(TarkovMapData map, FindResult r)
        {
            string right = PerRaidText(r);
            Border row = CreateFindLine(map.Name, CountText(r.Spots.Count, "place"), right, map == _activeMap ? AppleYellowBrush : TextSecondaryBrush, map == _activeMap, delegate
            {
                if (map == _activeMap) return;
                _findPick = null;
                ResetView();
                ShowMap(map, null);
            });
            row.ToolTip = "How many are on the whole map in an average raid, by the older odds, before anyone takes them";
            return row;
        }

        private void GoToSpot(FindSpot spot)
        {
            if (_findPick == spot)
            {
                _findPick = null;
                ResetView();
                RefreshMapAndLists();
                return;
            }
            ClearPicked();
            _findPick = spot;
            ShowFloorOf(spot.Place.X, spot.Place.Y, spot.Place.Z);
            MapVisualMeta meta = MapImageService.GetMeta(_activeMap.NormalizedName);
            if (meta != null)
            {
                _viewMapName = _activeMap.NormalizedName;
                if (_zoom < 4) _zoom = 4;
                meta.WorldToImageUV(spot.Place.X, spot.Place.Z, out _viewU, out _viewV);
            }
            RefreshMapAndLists();
            RevealOnMap(spot.Place.X, spot.Place.Z);
        }

        // ==================== MAP ====================

        private void DrawFound(Func<double, double, Point> toCanvas, double cw, double ch)
        {
            FindResult r = Found();
            if (r == null || r.Spots.Count == 0) return;
            MapFloor floor = ShownFloor();
            double top = Math.Max(r.Spots[0].Odds, 1e-9);
            // Bright for the better places, faint for the poor ones. One shape per brightness and floor keeps dragging smooth
            for (int level = 0; level < 3; level++)
            {
                foreach (int side in new int[] { -1, 1, 0 })
                {
                    double size = (_zoom >= 3 ? 4.5 : 3) + level * 0.8;
                    StreamGeometry geo = new StreamGeometry { FillRule = FillRule.Nonzero };
                    bool any = false;
                    using (StreamGeometryContext c = geo.Open())
                    {
                        foreach (FindSpot s in r.Spots)
                        {
                            double share = s.Odds < 0 ? 0.3 : s.Odds / top;
                            if ((share >= 0.5 ? 2 : share >= 0.15 ? 1 : 0) != level || MapFloors.Side(floor, s.Place.Floor, s.Place.X, s.Place.Z) != side) continue;
                            Point p = toCanvas(s.Place.X, s.Place.Z);
                            if (p.X < -10 || p.X > cw + 10 || p.Y < -10 || p.Y > ch + 10) continue;
                            any = true;
                            c.BeginFigure(new Point(p.X - size, p.Y - size), true, true);
                            c.LineTo(new Point(p.X + size, p.Y - size), true, false);
                            c.LineTo(new Point(p.X + size, p.Y + size), true, false);
                            c.LineTo(new Point(p.X - size, p.Y + size), true, false);
                        }
                    }
                    if (!any) continue;
                    geo.Freeze();
                    _mapCanvas.Children.Add(new System.Windows.Shapes.Path
                    {
                        Data = geo,
                        Fill = FindPinkBrush,
                        Stroke = level == 2 ? Brushes.White : Brushes.Black,
                        StrokeThickness = 1,
                        Opacity = (level == 2 ? 1 : level == 1 ? 0.8 : 0.45) * (side == 0 ? 1 : OtherFloorOpacity),
                        IsHitTestVisible = false
                    });
                }
            }
            for (int i = Math.Min(BestSpots, r.Spots.Count) - 1; i >= 0; i--)
            {
                FindSpot s = r.Spots[i];
                Point p = toCanvas(s.Place.X, s.Place.Z);
                if (p.X < -10 || p.X > cw + 10 || p.Y < -10 || p.Y > ch + 10) continue;
                Border badge = new Border
                {
                    MinWidth = 17,
                    Height = 17,
                    Padding = new Thickness(3, 0, 3, 0),
                    CornerRadius = new CornerRadius(5),
                    Background = s == _findPick ? AppleYellowBrush : FindPinkBrush,
                    BorderBrush = Brushes.White,
                    BorderThickness = new Thickness(1.4),
                    Cursor = Cursors.Hand,
                    ToolTip = s.Where + " · " + ItemOdds.Text(s.Odds),
                    Child = new TextBlock { Text = (i + 1).ToString(), FontSize = 9.5, FontWeight = FontWeights.Bold, Foreground = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                };
                badge.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; _activeBottomTab = "find"; GoToSpot(s); };
                MeasureLabel(badge);
                Canvas.SetLeft(badge, p.X - badge.DesiredSize.Width / 2);
                Canvas.SetTop(badge, p.Y - 8.5);
                _mapCanvas.Children.Add(badge);
            }
        }
    }
}
