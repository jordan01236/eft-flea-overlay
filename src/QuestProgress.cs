using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace TarkovOverlay
{
    public class QuestInfo
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public List<string> NeedsDone { get; set; } // Quests that must be finished before this one starts
        public string Trader { get; set; }
        public string Side { get; set; } // "BEAR" or "USEC" when only one side gets this quest
        public int MinLevel { get; set; }
        public List<QuestItemNeed> Items { get; set; }

        public QuestInfo()
        {
            NeedsDone = new List<string>();
            Items = new List<QuestItemNeed>();
        }
    }

    // Something a quest wants you to bring
    public class QuestItemNeed
    {
        public string Id { get; set; }
        public string Kind { get; set; } // "hand", "place", "find" or "key"
        public List<string> ItemIds { get; set; } // Any one of these counts
        public string Text { get; set; }
        public int Count { get; set; }
        public bool FoundInRaid { get; set; }
        public bool Optional { get; set; }

        // Long lists mean "any item of this kind", such as any medicine
        public bool IsAnyOfKind
        {
            get { return ItemIds.Count > 5; }
        }
    }

    public class QuestMark
    {
        public string Status { get; set; } // "active", "done" or "open"
        public long Time { get; set; }     // Unix seconds; the newest mark wins
        public bool Hand { get; set; }     // You set it, not the logs
    }

    public class QuestProfile
    {
        public long ClearedAt { get; set; } // Older log entries are ignored, e.g. after a wipe
        public Dictionary<string, QuestMark> Marks { get; set; }
        public Dictionary<string, int> Have { get; set; } // Items put aside, by QuestItemNeed.Id

        public QuestProfile()
        {
            Marks = new Dictionary<string, QuestMark>();
            Have = new Dictionary<string, int>();
        }
    }

    public class QuestSave
    {
        public string Current { get; set; } // "regular", "pve", "pvpseason": Tarkov keeps separate quests for each
        public string Played { get; set; } // The one the logs name last; Current is another one while you look at that
        public Dictionary<string, QuestProfile> Profiles { get; set; }

        public QuestSave()
        {
            Current = "regular";
            Profiles = new Dictionary<string, QuestProfile>();
        }
    }

    // Which quests are active or finished, from Tarkov's logs and from marks set by hand
    public sealed class QuestProgress
    {
        private readonly object _lock = new object();
        private readonly string _path;
        private QuestSave _save = new QuestSave();
        private Dictionary<string, QuestInfo> _catalog = new Dictionary<string, QuestInfo>();
        private Dictionary<string, int> _fromStash = new Dictionary<string, int>(); // By QuestItemNeed.Id, for the current character
        private bool _logSeen;
        private HashSet<string> _implied; // Must be done, because a later quest was started

        public event Action Changed;
        public event Action<string, DateTime> ProfileReset; // A character was started anew in Tarkov (its name, when in UTC)

        public QuestProgress(string path)
        {
            _path = path;
            try
            {
                if (File.Exists(path)) _save = JsonSerializer.Deserialize<QuestSave>(File.ReadAllText(path)) ?? new QuestSave();
                if (_save.Profiles == null) _save.Profiles = new Dictionary<string, QuestProfile>();
                if (string.IsNullOrEmpty(_save.Current)) _save.Current = "regular";
            }
            catch { _save = new QuestSave(); }
        }

        // The character whose quests are shown: the one played last, until you pick another
        public string Current
        {
            get { lock (_lock) return _save.Current; }
        }

        public string Played
        {
            get { lock (_lock) return _save.Played ?? _save.Current; }
        }

        // When the character shown was last started anew, in Unix seconds; 0 when that is not known
        public long Since
        {
            get { lock (_lock) return Profile(_save.Current).ClearedAt; }
        }

        // Shows another character's quests, until the next raid or until you play another one
        public void Look(string name)
        {
            lock (_lock)
            {
                if (name == "pvpseason")
                {
                    if (Played.StartsWith("pvpseason")) name = Played;
                    else foreach (string p in _save.Profiles.Keys) if (p.StartsWith("pvpseason") && string.CompareOrdinal(p, name) > 0) name = p;
                }
                if (name == _save.Current) return;
                if (_save.Played == null) _save.Played = _save.Current;
                _save.Current = name;
                _implied = null;
                Write();
            }
            Notify();
        }

        public string ProfileLabel
        {
            get
            {
                string p;
                lock (_lock) p = _save.Current;
                return p == "regular" ? "PvP" : p == "pve" ? "PvE" : p == "pvpseason" ? "PvP season" : p;
            }
        }

        public void SetCatalog(Dictionary<string, QuestInfo> catalog)
        {
            lock (_lock)
            {
                _catalog = catalog ?? new Dictionary<string, QuestInfo>();
                _implied = null;
            }
        }

        private QuestProfile Profile(string name)
        {
            QuestProfile p;
            if (!_save.Profiles.TryGetValue(name, out p)) _save.Profiles[name] = p = new QuestProfile();
            return p;
        }

        public string StatusOf(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return "open";
            lock (_lock)
            {
                QuestMark mark;
                if (Profile(_save.Current).Marks.TryGetValue(questId, out mark)) return mark.Status;
                if (_implied == null)
                {
                    _implied = new HashSet<string>();
                    foreach (KeyValuePair<string, QuestMark> kv in Profile(_save.Current).Marks)
                    {
                        if (kv.Value.Status != "open") AddNeeded(kv.Key);
                    }
                    // Some quests exist once for BEAR and once for USEC. One of them started or finished tells your side.
                    string side = "";
                    long newest = -1;
                    foreach (KeyValuePair<string, QuestMark> kv in Profile(_save.Current).Marks)
                    {
                        QuestInfo q;
                        if (kv.Value.Status == "open" || kv.Value.Time <= newest || !_catalog.TryGetValue(kv.Key, out q) || string.IsNullOrEmpty(q.Side)) continue;
                        side = q.Side;
                        newest = kv.Value.Time;
                    }
                    if (side.Length > 0) foreach (QuestInfo q in _catalog.Values) if (!string.IsNullOrEmpty(q.Side) && q.Side != side) _implied.Add(q.Id);
                }
                return _implied.Contains(questId) ? "done" : "open";
            }
        }

        private void AddNeeded(string questId)
        {
            QuestInfo q;
            if (!_catalog.TryGetValue(questId, out q)) return;
            foreach (string id in q.NeedsDone)
            {
                if (_implied.Add(id)) AddNeeded(id);
            }
        }

        // When the quest got its status, or null when that only follows from another quest
        public QuestMark MarkOf(string questId)
        {
            QuestMark m;
            lock (_lock) return Profile(_save.Current).Marks.TryGetValue(questId, out m) ? m : null;
        }

        public int Count(string status)
        {
            int n = 0;
            lock (_lock)
            {
                foreach (QuestMark m in Profile(_save.Current).Marks.Values) if (m.Status == status) n++;
            }
            return n;
        }

        public void SetByHand(string questId, string status)
        {
            lock (_lock)
            {
                Profile(_save.Current).Marks[questId] = new QuestMark { Status = status, Time = DateTimeOffset.UtcNow.ToUnixTimeSeconds(), Hand = true };
                _implied = null;
                Write();
            }
            Notify();
        }

        public int HaveOf(QuestItemNeed need)
        {
            int n;
            lock (_lock) return Math.Max(Profile(_save.Current).Have.TryGetValue(need.Id, out n) ? Math.Min(n, need.Count) : 0, InStash(need));
        }

        // The part that the stash screenshots account for
        public int InStash(QuestItemNeed need)
        {
            int n;
            lock (_lock) return _fromStash.TryGetValue(need.Id, out n) ? Math.Min(n, need.Count) : 0;
        }

        public void SetFromStash(Dictionary<string, int> counts)
        {
            lock (_lock)
            {
                bool same = counts.Count == _fromStash.Count;
                foreach (KeyValuePair<string, int> kv in counts)
                {
                    int n;
                    same = same && _fromStash.TryGetValue(kv.Key, out n) && n == kv.Value;
                }
                if (same) return;
                _fromStash = counts;
            }
            Notify();
        }

        public void SetHave(QuestItemNeed need, int count)
        {
            SetHave(new List<QuestItemNeed> { need }, count);
        }

        // Shares the number out over all needs for the same item, the first ones first
        public void SetHave(List<QuestItemNeed> needs, int count)
        {
            lock (_lock)
            {
                Dictionary<string, int> have = Profile(_save.Current).Have;
                foreach (QuestItemNeed need in needs)
                {
                    int part = Math.Max(0, Math.Min(count, need.Count));
                    if (part > 0) have[need.Id] = part;
                    else have.Remove(need.Id);
                    count -= Math.Max(part, InStash(need));
                }
                Write();
            }
            Notify();
        }

        // Forgets the current character's progress, for example after a wipe
        public void Reset()
        {
            lock (_lock)
            {
                QuestProfile p = Profile(_save.Current);
                p.Marks.Clear();
                p.Have.Clear();
                p.ClearedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                _implied = null;
                Write();
            }
            Notify();
        }

        public class LogEntry
        {
            public string Profile;
            public string QuestId;
            public string Status; // Of the quest, or "reset" when the whole character was started anew
            public long Time;
        }

        public void ApplyLog(List<LogEntry> entries, string currentProfile)
        {
            bool changed = false;
            List<LogEntry> resets = new List<LogEntry>();
            lock (_lock)
            {
                DateTime saved = File.Exists(_path) ? File.GetLastWriteTimeUtc(_path) : DateTime.MinValue;
                foreach (LogEntry e in entries)
                {
                    if (e.Status != "reset") continue;
                    QuestProfile p = Profile(e.Profile);
                    if (e.Time <= p.ClearedAt) continue;
                    p.ClearedAt = e.Time;
                    foreach (string id in new List<string>(p.Marks.Keys)) if (p.Marks[id].Time < e.Time) p.Marks.Remove(id);
                    // Items marked after the reset stay
                    if (saved < DateTimeOffset.FromUnixTimeSeconds(e.Time).UtcDateTime) p.Have.Clear();
                    resets.Add(e);
                    changed = true;
                }
                foreach (LogEntry e in entries)
                {
                    if (e.Status == "reset") continue;
                    QuestProfile p = Profile(e.Profile);
                    QuestMark old;
                    if (e.Time <= p.ClearedAt) continue;
                    if (p.Marks.TryGetValue(e.QuestId, out old) && (old.Time > e.Time || (old.Time == e.Time && old.Status == e.Status))) continue;
                    p.Marks[e.QuestId] = new QuestMark { Status = e.Status, Time = e.Time };
                    changed = true;
                }
                if (!string.IsNullOrEmpty(currentProfile) && (!_logSeen || currentProfile != _save.Played))
                {
                    _logSeen = true;
                    changed |= currentProfile != _save.Current || currentProfile != _save.Played;
                    _save.Current = _save.Played = currentProfile;
                }
                if (changed)
                {
                    _implied = null;
                    Write();
                }
            }
            if (ProfileReset != null) foreach (LogEntry e in resets) ProfileReset(e.Profile, DateTimeOffset.FromUnixTimeSeconds(e.Time).UtcDateTime);
            if (changed) Notify();
        }

        private void Write()
        {
            try
            {
                string tmp = _path + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(_save));
                File.Move(tmp, _path, true);
            }
            catch { }
        }

        private void Notify()
        {
            Action handler = Changed;
            if (handler != null) handler();
        }
    }

    // Reads quest starts and finishes from Tarkov's notification logs. Only the quest ID, time and status are used;
    // message texts are skipped and nothing is sent anywhere.
    public sealed class QuestLogReader : IDisposable
    {
        private static readonly Regex QuestRegex = new Regex(
            @"""type""\s*:\s*(10|11|12)\s*,\s*""dt""\s*:\s*(\d+)\s*,\s*""text""\s*:\s*""(?:[^""\\]|\\.)*""\s*,\s*""templateId""\s*:\s*""([0-9a-f]{24})\b",
            RegexOptions.Compiled);
        private static readonly Regex ModeRegex = new Regex(
            @"^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2})[^\r\n]*Session mode:\s*(\w+)", RegexOptions.Compiled | RegexOptions.Multiline);

        // Tarkov's server made a new character: the first one, or after resetting the profile
        private static readonly Regex ResetRegex = new Regex(
            @"^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2})[^\r\n]*<--- Response[^\r\n]*/client/game/profile/create\b", RegexOptions.Compiled | RegexOptions.Multiline);

        private readonly List<string> _roots;
        private readonly QuestProgress _progress;
        private Timer _timer;
        private string _lastState = "";
        private int _busy;

        public QuestLogReader(List<string> logRoots, QuestProgress progress)
        {
            _roots = logRoots;
            _progress = progress;
        }

        public void Start()
        {
            Task.Run(delegate
            {
                Interlocked.Exchange(ref _busy, 1);
                try
                {
                    List<string> folders = Folders();
                    string mode = null;
                    List<QuestProgress.LogEntry> all = new List<QuestProgress.LogEntry>();
                    foreach (string f in folders) mode = ReadFolder(f, all) ?? mode;
                    _progress.ApplyLog(all, mode);
                }
                catch { }
                finally { Interlocked.Exchange(ref _busy, 0); }
                _timer = new Timer(delegate { Poll(); }, null, 5000, 5000);
            });
        }

        private List<string> Folders()
        {
            List<string> folders = new List<string>();
            foreach (string root in _roots)
            {
                if (Directory.Exists(root)) folders.AddRange(Directory.GetDirectories(root, "log_*"));
            }
            // Folder names start with the date, but the hour has no leading zero
            folders.Sort(delegate(string a, string b) { return Directory.GetCreationTimeUtc(a).CompareTo(Directory.GetCreationTimeUtc(b)); });
            return folders;
        }

        private void Poll()
        {
            if (Interlocked.Exchange(ref _busy, 1) == 1) return;
            try
            {
                List<string> folders = Folders();
                if (folders.Count == 0) return;
                string newest = folders[folders.Count - 1];
                string state = newest;
                foreach (string f in Directory.GetFiles(newest, "*.log"))
                {
                    if (IsNotificationLog(f) || IsApplicationLog(f) || IsBackendLog(f)) state += "|" + new FileInfo(f).Length;
                }
                if (state == _lastState) return;
                List<QuestProgress.LogEntry> entries = new List<QuestProgress.LogEntry>();
                string mode = ReadFolder(newest, entries);
                _progress.ApplyLog(entries, mode);
                _lastState = state;
            }
            catch { }
            finally { Interlocked.Exchange(ref _busy, 0); }
        }

        private static bool IsNotificationLog(string path) { return Path.GetFileName(path).Contains("notifications"); }
        private static bool IsBackendLog(string path) { return Path.GetFileName(path).Contains("backend"); }
        private static bool IsApplicationLog(string path) { return Path.GetFileName(path).Contains("application"); }

        // Returns the character type that was played last in this session
        public static string ReadFolder(string folder, List<QuestProgress.LogEntry> output)
        {
            List<KeyValuePair<long, string>> modes = new List<KeyValuePair<long, string>>();
            string[] files = Directory.GetFiles(folder, "*.log");
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            foreach (string f in files)
            {
                if (!IsApplicationLog(f)) continue;
                foreach (Match m in ModeRegex.Matches(ReadShared(f)))
                {
                    long time = Seconds(m.Groups[1].Value);
                    if (time > 0) modes.Add(new KeyValuePair<long, string>(time, m.Groups[2].Value.ToLowerInvariant()));
                }
            }
            foreach (string f in files)
            {
                if (!IsBackendLog(f)) continue;
                foreach (Match m in ResetRegex.Matches(ReadShared(f)))
                {
                    long time = Seconds(m.Groups[1].Value);
                    if (time > 0 && modes.Count > 0) output.Add(new QuestProgress.LogEntry { Profile = ModeAt(modes, time), Status = "reset", Time = time });
                }
            }
            foreach (string f in files)
            {
                if (!IsNotificationLog(f)) continue;
                foreach (Match m in QuestRegex.Matches(ReadShared(f)))
                {
                    long time = long.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                    string mode = ModeAt(modes, time);
                    string type = m.Groups[1].Value;
                    output.Add(new QuestProgress.LogEntry
                    {
                        Profile = mode,
                        QuestId = m.Groups[3].Value,
                        Status = type == "10" ? "active" : type == "12" ? "done" : "open", // 11 = failed
                        Time = time
                    });
                }
            }
            return modes.Count > 0 ? modes[modes.Count - 1].Value : null;
        }

        private static string ModeAt(List<KeyValuePair<long, string>> modes, long time)
        {
            string mode = modes.Count > 0 ? modes[0].Value : "regular";
            foreach (KeyValuePair<long, string> kv in modes) if (kv.Key <= time) mode = kv.Value;
            return mode;
        }

        // 0 when it is not a time
        private static long Seconds(string text)
        {
            DateTime local;
            return DateTime.TryParseExact(text, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out local) ? new DateTimeOffset(local).ToUnixTimeSeconds() : 0;
        }

        private static string ReadShared(string path)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (StreamReader r = new StreamReader(fs)) return r.ReadToEnd();
        }

        public void Dispose()
        {
            if (_timer != null) _timer.Dispose();
        }
    }
}
