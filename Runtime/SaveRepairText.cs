using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// Words what Keevi Fixes removed from or repaired in a loaded save, short for the player and in full for the log.
    /// </summary>
    internal static class SaveRepairText
    {
        private const string Indent = "  ";
        private const int LogWidth = 110;

        private const string HiddenUser = "[user]";

        private static readonly Regex UserFolder = new Regex(
            @"(?<=^(?:[a-z]:)?[\\/](?:var[\\/])?(?:users|home)[\\/])[^\\/]+",
            RegexOptions.IgnoreCase);

        /// <summary>
        /// Returns the summary for the player: a line for the removed boats, one or two for the other removed items, one
        /// for the removed saved objects that are not part of a removed boat, and one each for duplicated items and
        /// repaired markets.
        /// </summary>
        public static List<string> Summary(SaveRepairReport report)
        {
            return Summary(report, false, false);
        }

        /// <summary>
        /// Returns the notification for <paramref name="report"/> as the mod's name followed by the summary, in three
        /// ways from the longest: as it is, with duplicated items and repaired markets in one line, and with the
        /// removed items in one line as well.
        /// </summary>
        public static List<IList<string>> NoticeChoices(SaveRepairReport report)
        {
            return new List<IList<string>>
            {
                NoticeLines(report, false, false),
                NoticeLines(report, true, false),
                NoticeLines(report, true, true),
            };
        }

        /// <summary>
        /// Returns the path of the BepInEx log file with the user's name hidden, or null when BepInEx writes none.
        /// </summary>
        public static string LogPath()
        {
            string path = Path.Combine(Paths.BepInExRootPath, "LogOutput.log");
            return File.Exists(path) ? HideUserName(Path.GetFullPath(path)) : null;
        }

        /// <summary>
        /// Returns <paramref name="path"/> with [user] in place of the user's own folder, the one in the Users or home
        /// folder at the root of a drive, as in C:\Users\name or, on Linux through Proton, Z:\home\name.
        /// </summary>
        public static string HideUserName(string path)
        {
            return UserFolder.Replace(path, HiddenUser, 1);
        }

        /// <summary>
        /// Returns <paramref name="text"/> split into lines of at most <paramref name="width"/> characters at spaces and
        /// path separators, keeping a longer word whole.
        /// </summary>
        public static List<string> Wrap(string text, int width)
        {
            var lines = new List<string>();
            var line = new StringBuilder();
            foreach (string word in Words(text))
            {
                if (line.Length > 0 && line.Length + word.Length > width)
                {
                    lines.Add(line.ToString().TrimEnd());
                    line.Length = 0;
                }

                line.Append(word);
            }

            if (line.Length > 0)
                lines.Add(line.ToString().TrimEnd());

            return lines;
        }

        /// <summary>
        /// Returns the full account of <paramref name="report"/> for the log: each removed boat with the items aboard
        /// and its own saved objects, the other removed items by where they were and the crate they were in, the other
        /// removed saved objects, the repairs and the items taken out of crates missing from the save.
        /// </summary>
        public static string Details(SaveRepairReport report)
        {
            var text = new StringBuilder(report.HasLosses
                ? "Removed from the loaded save what the game no longer has:"
                : "Repaired the loaded save:");
            foreach (RemovedBoat boat in report.Boats)
                AppendBoat(text, boat, report);

            if (report.Items.Count > 0)
            {
                Line(text, 1).Append(report.Boats.Count > 0 ? "Items not aboard a removed boat:" : "Items:");
                AppendByPlace(text, report.Items, report.Objects, "In the ", 2);
            }

            List<RemovedObject> loose = report.LooseObjects.ToList();
            if (loose.Count > 0)
            {
                Line(text, 1).Append("Saved objects not part of a removed boat:");
                foreach (string kind in ObjectKinds(loose))
                    Line(text, 2).Append(kind);
            }

            if (report.Duplicates > 0)
                Line(text, 1).Append("Removed ").Append(Count(report.Duplicates, "duplicated item"));

            if (report.Markets > 0)
                Line(text, 1).Append("Repaired ").Append(Count(report.Markets, "market"));

            if (report.TakenOut.Count > 0)
            {
                Line(text, 1).Append(
                    "Took items out of crates missing from the save and left them where the crate was:");
                AppendByPlace(text, report.TakenOut, report.Objects, "Out of the ", 2);
            }

            return text.ToString();
        }

        /// <summary>
        /// Returns the account for the log of <paramref name="report"/>, what was removed when the items of a boat or a
        /// house loaded after the save's report was shown.
        /// </summary>
        public static string LateDetails(SaveRepairReport report)
        {
            var text = new StringBuilder(
                "Removed when the items of a boat or a house loaded, after the save had loaded:");
            AppendByPlace(text, report.Items, report.Objects, "In the ", 1);
            if (report.Duplicates > 0)
                Line(text, 1).Append("Removed ").Append(Count(report.Duplicates, "duplicated item"));

            return text.ToString();
        }

        /// <summary>
        /// Returns the notification of <paramref name="report"/>, what was removed when the items of
        /// <paramref name="owner"/> loaded after the save's report was shown: the mod's name and a line for the items
        /// that failed to load and one for those the game no longer has, with their mod when all came from the same.
        /// </summary>
        public static List<string> LateNotice(SaveRepairReport report, SaveableObject owner)
        {
            string place = SavePlaces.PlayerPlace(owner);
            var lines = new List<string> { Plugin.PLUGIN_NAME };
            AddLateLine(lines, report.Items.Where(item => item.LoadFailed).ToList(), place, "that failed to load");
            AddLateLine(
                lines,
                report.Items.Where(item => !item.LoadFailed).ToList(),
                place,
                "that the game no longer has");
            return lines;
        }

        private static void AddLateLine(List<string> lines, IList<SavedItem> items, string place, string reason)
        {
            if (items.Count == 0)
                return;

            lines.Add(string.Format(
                "Removed {0}{1} {2} {3}",
                Count(items.Count, "item"),
                FromOneMod(items.Select(item => item.Mod)),
                place,
                reason));
        }

        /// <summary>
        /// Adds <paramref name="items"/> by where they were at <paramref name="depth"/>, and within that by the crate
        /// they were stored in, each crate in a line of <paramref name="crateLead"/> and its name.
        /// </summary>
        private static void AppendByPlace(
            StringBuilder text,
            IEnumerable<SavedItem> items,
            IList<RemovedObject> removedObjects,
            string crateLead,
            int depth)
        {
            foreach (IGrouping<string, SavedItem> place in items
                .GroupBy(item => SavePlaces.Of(item, removedObjects))
                .OrderBy(Order))
            {
                Line(text, depth).Append(place.Key).Append(':');
                AppendItems(text, place.Where(item => item.Crate == null), depth + 1);
                foreach (IGrouping<string, SavedItem> crate in place.Where(item => item.Crate != null)
                    .GroupBy(item => item.Crate)
                    .OrderBy(crate => crate.Key))
                {
                    Line(text, depth + 1).Append(crateLead).Append(crate.Key).Append(':');
                    AppendItems(text, crate, depth + 2);
                }
            }
        }

        private static List<string> NoticeLines(SaveRepairReport report, bool repairsInOneLine, bool itemsInOneLine)
        {
            List<string> lines = Summary(report, repairsInOneLine, itemsInOneLine);
            lines.Insert(0, Plugin.PLUGIN_NAME);
            return lines;
        }

        private static List<string> Summary(SaveRepairReport report, bool repairsInOneLine, bool itemsInOneLine)
        {
            var lines = new List<string>();
            if (report.Boats.Count > 0)
                lines.Add(BoatsLine(report.Boats));

            AddItemLines(lines, report.Items, itemsInOneLine);
            List<RemovedObject> loose = report.LooseObjects.ToList();
            if (loose.Count > 0)
                lines.Add(ObjectsLine(loose));

            AddRepairLines(lines, report, repairsInOneLine);
            return lines;
        }

        private static void AddRepairLines(List<string> lines, SaveRepairReport report, bool inOneLine)
        {
            string duplicates = report.Duplicates > 0 ? "Removed " + Count(report.Duplicates, "duplicated item") : null;
            string markets = report.Markets > 0 ? "Repaired " + Count(report.Markets, "market") : null;
            if (inOneLine && duplicates != null && markets != null)
            {
                lines.Add(duplicates + ", " + LowerFirst(markets));
                return;
            }

            if (duplicates != null)
                lines.Add(duplicates);

            if (markets != null)
                lines.Add(markets);
        }

        private static string BoatsLine(IList<RemovedBoat> boats)
        {
            int aboard = boats.Sum(boat => boat.Items.Count);
            string with = aboard > 0 ? string.Format(" with {0} aboard", Count(aboard, "item")) : string.Empty;
            if (boats.Count == 1)
            {
                RemovedBoat boat = boats[0];
                return string.Format(
                    "Removed {0} {1}{2}",
                    BoatName(boat),
                    LowerFirst(SavePlaces.NearOrAtSea(boat.Position)),
                    with);
            }

            string mod = FromOneMod(boats.Select(boat => boat.Mod));
            return string.Format("Removed {0}{1}{2}", Count(boats.Count, "boat"), mod, with);
        }

        /// <summary>
        /// Adds the removed items not aboard a removed boat: the items of their mod and the other items in two lines
        /// when the items the game no longer has all came from one known mod and <paramref name="inOneLine"/> is
        /// false, and the count of all of them otherwise.
        /// </summary>
        private static void AddItemLines(List<string> lines, IList<SavedItem> items, bool inOneLine)
        {
            if (items.Count == 0)
                return;

            List<string> mods = items.Where(item => item.Name == null).Select(item => item.Mod).Distinct().ToList();
            if (inOneLine || mods.Count != 1 || mods[0] == null)
            {
                lines.Add("Removed " + Count(items.Count, "item"));
                return;
            }

            int fromMod = items.Count(item => item.Name == null);
            lines.Add(string.Format("Removed {0} from {1}", Count(fromMod, "item"), mods[0]));
            if (items.Count > fromMod)
                lines.Add("Removed " + Count(items.Count - fromMod, "other item"));
        }

        private static string ObjectsLine(List<RemovedObject> objects)
        {
            IEnumerable<string> mods = objects.Select(removed => removed.Origin != null ? removed.Origin.Mod : null);
            return "Removed " + Count(objects.Count, "saved object") + FromOneMod(mods);
        }

        /// <summary>
        /// Returns " from" and the mod when every one of <paramref name="mods"/> is the same known mod.
        /// </summary>
        private static string FromOneMod(IEnumerable<string> mods)
        {
            List<string> distinct = mods.Distinct().ToList();
            return distinct.Count == 1 && distinct[0] != null ? " from " + distinct[0] : string.Empty;
        }

        private static void AppendBoat(StringBuilder text, RemovedBoat boat, SaveRepairReport report)
        {
            Line(text, 1).Append(Capitalised(BoatName(boat))).AppendFormat(
                " ({0}, save index {1}, {2})",
                SavePlaces.Ownership(boat.Owned),
                boat.SaveIndex,
                LowerFirst(SavePlaces.Near(boat.Position)));
            if (boat.Items.Count > 0)
            {
                text.Append(" with ").Append(Count(boat.Items.Count, "item")).Append(" aboard:");
                AppendItems(text, boat.Items, 2);
            }

            List<RemovedObject> parts = report.Objects.Where(removed => report.OwnerOf(removed) == boat).ToList();
            List<RemovedObject> known = parts.Where(part => part.Origin != null).ToList();
            if (known.Count > 0)
            {
                List<string> kinds = CountedLabels(known.Select(part => part.Origin.Name)).ToList();
                AppendList(text, "Its saved objects:", kinds, 2);
                text.Append(" (").Append(SaveIndexes(known)).Append(')');
            }

            List<RemovedObject> unknown = parts.Where(part => part.Origin == null).ToList();
            if (unknown.Count > 0)
            {
                Line(text, 2).AppendFormat(
                    "Probably its saved objects: {0} of unknown origin ({1})",
                    Count(unknown.Count, "object"),
                    SaveIndexes(unknown));
            }
        }

        /// <summary>
        /// Adds <paramref name="items"/> at <paramref name="depth"/>: the items the game has by name, then the items
        /// it no longer has by their mod and prefab index.
        /// </summary>
        private static void AppendItems(StringBuilder text, IEnumerable<SavedItem> items, int depth)
        {
            List<SavedItem> all = items.ToList();
            List<string> named = CountedLabels(all.Where(item => item.Name != null).Select(NamedLabel)).ToList();
            if (named.Count > 0)
                AppendList(text, string.Empty, named, depth);

            foreach (IGrouping<string, SavedItem> mod in all.Where(item => item.Name == null)
                .GroupBy(item => item.Mod)
                .OrderBy(mod => mod.Key == null)
                .ThenBy(mod => mod.Key))
            {
                List<string> numbers = mod.GroupBy(item => item.PrefabIndex)
                    .OrderBy(kind => kind.Key)
                    .Select(kind => Counted("#" + kind.Key, kind.Count()))
                    .ToList();
                string from = mod.Key != null ? "From " + mod.Key : "From an unknown mod";
                AppendList(text, from + ": items", numbers, depth);
            }
        }

        /// <summary>
        /// Adds a line at <paramref name="depth"/> of <paramref name="head"/> followed by <paramref name="entries"/>
        /// separated by commas, carrying on in lines one level deeper where it would grow longer than the log's width.
        /// </summary>
        private static void AppendList(StringBuilder text, string head, IList<string> entries, int depth)
        {
            var line = new StringBuilder(head);
            int lineDepth = depth;
            bool hasEntry = false;
            for (int i = 0; i < entries.Count; i++)
            {
                string entry = i < entries.Count - 1 ? entries[i] + "," : entries[i];
                if (hasEntry && line.Length + 1 + entry.Length > LogWidth - lineDepth * Indent.Length)
                {
                    Line(text, lineDepth).Append(line);
                    line.Length = 0;
                    lineDepth = depth + 1;
                }

                if (line.Length > 0)
                    line.Append(' ');

                line.Append(entry);
                hasEntry = true;
            }

            Line(text, lineDepth).Append(line);
        }

        private static StringBuilder Line(StringBuilder text, int depth)
        {
            text.AppendLine();
            for (int i = 0; i < depth; i++)
                text.Append(Indent);

            return text;
        }

        private static string NamedLabel(SavedItem item)
        {
            return item.LoadFailed ? item.Name + " (failed to load)" : item.Name;
        }

        /// <summary>
        /// Returns each kind of saved object in <paramref name="objects"/> with its count, its mod and its save indexes.
        /// </summary>
        private static IEnumerable<string> ObjectKinds(IEnumerable<RemovedObject> objects)
        {
            return objects
                .GroupBy(removed => removed.Origin != null ? removed.Origin.Name + "\n" + removed.Origin.Mod : null)
                .OrderBy(kind => kind.Key == null)
                .ThenBy(kind => kind.Key)
                .Select(kind =>
                {
                    SavedObjectOrigin origin = kind.First().Origin;
                    string label = origin != null
                        ? Counted(origin.Name, kind.Count()) + " from " + origin.Mod
                        : Counted("unknown saved object", kind.Count());
                    return string.Format("{0} ({1})", label, SaveIndexes(kind));
                });
        }

        private static IEnumerable<string> CountedLabels(IEnumerable<string> labels)
        {
            return labels.GroupBy(label => label)
                .OrderBy(kind => kind.Key)
                .Select(kind => Counted(kind.Key, kind.Count()));
        }

        private static string Counted(string label, int count)
        {
            return count > 1 ? string.Format("{0} x{1}", label, count) : label;
        }

        private static string SaveIndexes(IEnumerable<RemovedObject> objects)
        {
            List<string> indexes = objects.Select(removed => removed.SaveIndex)
                .OrderBy(index => index)
                .Select(index => index.ToString())
                .ToList();
            return (indexes.Count == 1 ? "save index " : "save indexes ") + string.Join(", ", indexes.ToArray());
        }

        private static int Order(IGrouping<string, SavedItem> place)
        {
            switch (place.First().Place)
            {
                case SavedItemPlace.Inventory:
                    return 0;
                case SavedItemPlace.Object:
                    return 1;
                default:
                    return 2;
            }
        }

        private static string BoatName(RemovedBoat boat)
        {
            if (boat.Name == null)
                return "an unknown boat";

            return boat.Mod != null ? string.Format("the {0} from {1}", boat.Name, boat.Mod) : "the " + boat.Name;
        }

        private static IEnumerable<string> Words(string text)
        {
            int start = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c != ' ' && c != '\\' && c != '/')
                    continue;

                yield return text.Substring(start, i - start + 1);
                start = i + 1;
            }

            if (start < text.Length)
                yield return text.Substring(start);
        }

        private static string Count(int count, string noun)
        {
            return string.Format("{0} {1}{2}", count, noun, count == 1 ? string.Empty : "s");
        }

        private static string Capitalised(string text)
        {
            return string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        private static string LowerFirst(string text)
        {
            return string.IsNullOrEmpty(text) ? text : char.ToLowerInvariant(text[0]) + text.Substring(1);
        }
    }
}
