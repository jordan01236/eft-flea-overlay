using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace TarkovOverlay
{
    // Ways on foot, and the Route tab: closest quest, way out, all quests, and every exit by how far you have to walk
    public partial class MapWindow
    {
        private static readonly SolidColorBrush WalkFastBrush = BrushFromHex("#FFFF3B30");
        private static readonly SolidColorBrush WalkSafeBrush = BrushFromHex("#FF2EE6A0");

        private Button _tabRouteBtn;
        private TextBlock _tabRouteText;
        private Border _tabRouteUnderline;
        private bool _walkRefresh;
        private string _routeNote = "";

        // ==================== DISTANCES ====================

        // A way was worked out in the background. Many can come in at once; draw once for all of them
        private void WalkReady()
        {
            lock (_routePicks)
            {
                if (_walkRefresh) return;
                _walkRefresh = true;
            }
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate
            {
                lock (_routePicks) _walkRefresh = false;
                if (_isPanning) RedrawMapCanvas();
                else RefreshMapAndLists();
            }));
        }

        private WorldPoint2D Me()
        {
            return new WorldPoint2D(_lastLocation.X, _lastLocation.Z);
        }

        // Metres on foot from where you are; a straight line on maps without walking data and for the moment it takes to work it out
        private double WalkFromMe(double x, double z)
        {
            WalkMap walk = WalkMap.For(_activeMap);
            double m = walk == null ? -1 : walk.Meters(Me(), new WorldPoint2D(x, z), false, WalkReady);
            return m >= 0 ? m : Dist2D(_lastLocation.X, _lastLocation.Z, x, z);
        }

        private bool WalkKnown()
        {
            WalkMap walk = WalkMap.For(_activeMap);
            return walk != null && HasLivePositionOnActiveMap() && walk.Has(Me(), false, WalkReady);
        }

        // For a route past several places: on foot once all of it is known, so that the order does not mix two ways of measuring
        private Func<WorldPoint2D, WorldPoint2D, double> RouteMeasure(List<WorldPoint2D> places, out bool onFoot)
        {
            WalkMap walk = WalkMap.For(_activeMap);
            onFoot = walk != null && places.Count <= 40;
            if (onFoot) foreach (WorldPoint2D p in places) onFoot &= walk.Has(p, false, WalkReady);
            if (!onFoot) return RoutePlanner.Distance;
            return delegate(WorldPoint2D a, WorldPoint2D b)
            {
                double m = walk.Meters(a, b, false, null);
                return m >= 0 ? m : RoutePlanner.Distance(a, b);
            };
        }

        // ==================== MAP ====================

        // Null for a straight line
        private WalkPath FindWay(WorldPoint2D from, WorldPoint2D to, bool safe)
        {
            WalkMap walk = WalkMap.For(_activeMap);
            return walk == null ? null : walk.Path(from, to, safe, WalkReady);
        }

        private List<Point> WayOnCanvas(WorldPoint2D from, WorldPoint2D to, bool safe, Func<double, double, Point> toCanvas)
        {
            WalkPath way = FindWay(from, to, safe);
            return (way != null ? way.Points : new List<WorldPoint2D> { from, to }).ConvertAll(delegate(WorldPoint2D p) { return toCanvas(p.X, p.Z); });
        }

        private void DrawWay(List<Point> points, Brush color, double width, DoubleCollection dashes)
        {
            foreach (bool outline in new bool[] { true, false })
            {
                double size = outline ? width + 2.4 : width;
                Polyline line = new Polyline
                {
                    Points = new PointCollection(points),
                    Stroke = outline ? BrushFromHex("#CC000000") : color,
                    StrokeThickness = size,
                    StrokeLineJoin = PenLineJoin.Round,
                    IsHitTestVisible = false
                };
                if (dashes != null)
                {
                    // Dashes are counted in line widths; the outline keeps the same rhythm
                    line.StrokeDashArray = new DoubleCollection();
                    foreach (double d in dashes) line.StrokeDashArray.Add(d * width / size);
                    line.StrokeDashCap = PenLineCap.Round;
                }
                _mapCanvas.Children.Add(line);
            }
        }

        // The place you picked, for the two ways to it
        private bool PickedPlace(out WorldPoint2D to, out string name)
        {
            to = new WorldPoint2D();
            name = "";
            if (_selectedKey != null && _selectedKey.Locks.Count > 0)
            {
                MapLock l = ClosestLock(_selectedKey);
                to = new WorldPoint2D(l.X, l.Z);
                name = _selectedKey.Name;
            }
            else if (_selectedExtract != null)
            {
                to = new WorldPoint2D(_selectedExtract.X, _selectedExtract.Z);
                name = _selectedExtract.Name;
            }
            else if (_selectedTask != null && !_selectedTask.NoPlace)
            {
                to = new WorldPoint2D(_selectedTask.X, _selectedTask.Z);
                name = _selectedTask.TaskName;
            }
            else if (_findPick != null)
            {
                to = new WorldPoint2D(_findPick.Place.X, _findPick.Place.Z);
                name = (_findItem != null ? _findItem.Name + ": " : "") + _findPick.Where;
            }
            else return false;
            return true;
        }

        // Red is the fastest way, green keeps to trees, rocks and walls
        private void DrawWaysToPicked(Func<double, double, Point> toCanvas)
        {
            WorldPoint2D to;
            string name;
            if (!PickedPlace(out to, out name)) return;
            if (WalkMap.For(_activeMap) == null)
            {
                DrawWay(new List<Point> { toCanvas(_lastLocation.X, _lastLocation.Z), toCanvas(to.X, to.Z) }, AppleYellowBrush, 2.2, new DoubleCollection { 4, 3 });
                return;
            }
            if (FindWay(Me(), to, true) != null) DrawWay(WayOnCanvas(Me(), to, true, toCanvas), WalkSafeBrush, 3, null);
            DrawWay(WayOnCanvas(Me(), to, false, toCanvas), WalkFastBrush, 2.4, null);
        }

        // ==================== ROUTE TAB ====================

        private UIElement BuildRouteTab()
        {
            _tabRouteBtn = CreateTabButton("Route", out _tabRouteText, out _tabRouteUnderline);
            _tabRouteBtn.Margin = new Thickness(13, 0, 0, 0);
            _tabRouteBtn.ToolTip = "The way to your quests or out, on foot from where you are";
            _tabRouteBtn.Click += delegate { OpenBottomTab("route"); };
            return _tabRouteBtn;
        }

        private void RefreshRouteTab(bool active)
        {
            if (_tabRouteText == null) return;
            _tabRouteText.Foreground = active ? TextPrimaryBrush : TextMutedBrush;
            _tabRouteUnderline.Background = active ? AppleYellowBrush : Brushes.Transparent;
        }

        private List<MapTaskSpot> ActiveSpots()
        {
            return _activeMap.Tasks.FindAll(delegate(MapTaskSpot t) { return !t.NoPlace && !t.Optional && Quests.StatusOf(t.QuestId) == "active"; });
        }

        private Button CreateRouteAction(string text, string tip, bool main, Action click)
        {
            Button b = CreateFilterButton(text);
            b.FontSize = 12;
            b.Padding = new Thickness(11, 6, 11, 6);
            b.Margin = new Thickness(0, 0, 7, 0);
            b.ToolTip = tip;
            b.Background = main ? AppleYellowBrush : BgPopoverHoverBrush;
            b.Foreground = main ? Brushes.Black : TextPrimaryBrush;
            b.Click += delegate(object s, RoutedEventArgs e) { e.Handled = true; _routeNote = ""; click(); RefreshMapAndLists(); };
            return b;
        }

        private void ClearPicked()
        {
            _selectedKey = null;
            _selectedTask = null;
            _selectedExtract = null;
            _findPick = null;
        }

        private void RouteToNearestQuest()
        {
            List<MapTaskSpot> spots = ActiveSpots();
            if (!HasLivePositionOnActiveMap()) { _routeNote = "Take a raid screenshot first, so that your position is known."; return; }
            if (spots.Count == 0) { _routeNote = "None of your active quests has a place on " + _activeMap.Name + "."; return; }
            MapTaskSpot best = null;
            double closest = double.MaxValue;
            foreach (MapTaskSpot t in spots)
            {
                double d = WalkFromMe(t.X, t.Z);
                if (d >= closest) continue;
                closest = d;
                best = t;
            }
            ClearPicked();
            _routePicks.Clear();
            _selectedTask = best;
            ShowFloorOf(best.X, best.Y, best.Z);
            RevealOnMap(best.X, best.Z);
        }

        private void RouteOut()
        {
            if (!HasLivePositionOnActiveMap()) { _routeNote = "Take a raid screenshot first, so that your position is known."; return; }
            MapExtractPoint exit = ClosestExtract(GetFilteredExtracts());
            if (exit == null) { _routeNote = "No exit fits the filter under Extracts."; return; }
            ClearPicked();
            _routePicks.Clear();
            _selectedExtract = exit;
            ShowFloorOf(exit.X, exit.Y, exit.Z);
            RevealOnMap(exit.X, exit.Z);
        }

        private void RouteAllQuests()
        {
            List<MapTaskSpot> spots = ActiveSpots();
            if (spots.Count == 0) { _routeNote = "None of your active quests has a place on " + _activeMap.Name + "."; return; }
            ClearPicked();
            _routePicks.Clear();
            _routeMap = _activeMap.NormalizedName;
            ResetView();
            foreach (MapTaskSpot t in spots) if (!_routePicks.Contains(t.UniqueKey)) _routePicks.Add(t.UniqueKey);
        }

        private void RebuildRouteList()
        {
            StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 4, 8, 6) };
            buttons.Children.Add(CreateRouteAction("Nearest quest", "The way to the closest place of an active quest", true, RouteToNearestQuest));
            buttons.Children.Add(CreateRouteAction("Way out", "The way to the closest exit you can use", true, RouteOut));
            buttons.Children.Add(CreateRouteAction("Route all quests", "One way past every active quest on this map, then out", true, RouteAllQuests));
            buttons.Children.Add(CreateRouteAction("Pick quests", "Choose them in the Tasks list with +", false, delegate { _activeBottomTab = "tasks"; }));
            buttons.Children.Add(CreateRouteAction("Clear", "Take every line off the map", false, delegate { ClearPicked(); _routePicks.Clear(); }));
            _bottomListPanel.Children.Add(buttons);
            if (_routeNote.Length > 0) AddItemNote(_routeNote, AppleOrangeBrush);

            bool here = HasLivePositionOnActiveMap();
            WorldPoint2D to;
            string name;
            bool picked = PickedPlace(out to, out name);
            MapRoute route = _selectedTask == null && _selectedKey == null && _findPick == null ? PlanRoute() : null;
            if (route != null) AddRouteList(route);
            else if (picked) AddPickedWay(to, name, here);
            else if (!here) AddItemNote("Press your screenshot key in a raid: distances and routes then start where you are.", TextSecondaryBrush);

            AddItemHeading(here ? WalkMap.For(_activeMap) != null ? "EXITS · CLOSEST FIRST, ON FOOT" : "EXITS · CLOSEST FIRST, IN A STRAIGHT LINE" : "EXITS");
            RebuildExtractList();
        }

        private void AddPickedWay(WorldPoint2D to, string name, bool here)
        {
            AddItemHeading("TO " + name.ToUpperInvariant());
            if (!here) { AddItemNote("The way is drawn once your position is known: press your screenshot key in a raid.", TextSecondaryBrush); return; }
            if (WalkMap.For(_activeMap) == null)
            {
                AddItemNote(string.Format("{0:0} m in a straight line. There is no walking data for {1}.", RoutePlanner.Distance(Me(), to), _activeMap.Name), TextSecondaryBrush);
                return;
            }
            WalkPath fast = FindWay(Me(), to, false), safe = FindWay(Me(), to, true);
            if (fast == null || safe == null) { AddItemNote("Working out the way...", TextSecondaryBrush); return; }
            AddWayLine(WalkFastBrush, "Fastest", fast);
            AddWayLine(WalkSafeBrush, "More cover", safe);
        }

        private void AddWayLine(Brush color, string name, WalkPath way)
        {
            StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 2, 8, 2) };
            line.Children.Add(new Rectangle { Width = 16, Height = 3, Fill = color, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            line.Children.Add(new TextBlock { Text = string.Format("{0} {1:0} m", name, way.Meters), FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = TextPrimaryBrush });
            string about = WayWarning(way);
            if (about.Length > 0) line.Children.Add(new TextBlock { Text = "   " + about, FontSize = 11, Foreground = way.Mines ? AppleRedBrush : TextSecondaryBrush, VerticalAlignment = VerticalAlignment.Center });
            _bottomListPanel.Children.Add(line);
        }

        // The drawing has no doors and gates, so say where to look for one
        private static string WayWarning(WalkPath way)
        {
            List<string> parts = new List<string>();
            if (way.Mines) parts.Add("CROSSES A MINE OR SNIPER ZONE");
            if (way.Fence) parts.Add("crosses a fence: look for a gap or gate");
            if (way.Building) parts.Add("goes through a building: look for its doors");
            if (way.Water) parts.Add("goes through water");
            return string.Join(" · ", parts);
        }
    }
}
