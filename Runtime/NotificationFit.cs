using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// Shows notifications of Keevi Fixes that are too long for the game's notification scroll with smaller letters,
    /// and gives the next notification its letters back.
    /// </summary>
    internal static class NotificationFit
    {
        private const string Yardstick = "Failed to sell - crate/barrel not full";
        private const float YardstickShare = 0.86f;
        private const float WidestShare = 0.95f;
        private const float ShareStep = 0.01f;
        private const float LinesThatFit = 4.04f;
        private const float LinesAboveMiddle = 1.95f;
        private const float LineSpacing = 0.9f;
        private const float SmallestScale = 0.63f;
        private const float ScaleStep = 0.05f;

        private static readonly AccessTools.FieldRef<NotificationUi, TextMesh> NotificationText =
            AccessTools.FieldRefAccess<NotificationUi, TextMesh>("text");

        private static bool hasLetters;
        private static float letterSize;
        private static float letterSpacing;
        private static TextMesh shrunk;
        private static Vector3 shrunkPosition;

        /// <summary>
        /// Shows in the game's notification for <paramref name="seconds"/> the first of <paramref name="choices"/>, the
        /// same lines from the longest to the shortest, that fits the scroll, wrapped and with letters made smaller as
        /// far as needed, lines allowed a little onto the scroll's frame when the smallest letters are not enough, and
        /// the last of them when none fits.
        /// </summary>
        public static void Show(IList<IList<string>> choices, float seconds)
        {
            NotificationUi ui = NotificationUi.instance;
            if (ui == null || choices.Count == 0)
                return;

            ui.ShowNotification(string.Join("\n", new List<string>(choices[0]).ToArray()), seconds);
            TextMesh text = NotificationText(ui);
            if (text == null || text.font == null || !hasLetters)
                return;

            Fitting fitting = Choose(text, choices);
            text.text = string.Join("\n", fitting.Lines.ToArray());
            text.characterSize = letterSize * fitting.Scale;
            text.lineSpacing = letterSpacing * LineSpacing;
            shrunk = text;
            shrunkPosition = text.transform.localPosition;
            float aboveMiddle = Height(fitting.Lines.Count, fitting.Scale) / 2f - LinesAboveMiddle;
            if (aboveMiddle > 0f)
                text.transform.localPosition += Vector3.down * (aboveMiddle * LineHeight(text));
        }

        /// <summary>
        /// Gives the notification of <paramref name="ui"/> back the letter size, line spacing and position it had before
        /// <see cref="Show"/> changed them, remembering the letters the first time it is called.
        /// </summary>
        public static void BeforeNotification(NotificationUi ui)
        {
            TextMesh text = NotificationText(ui);
            if (text == null)
                return;

            if (!hasLetters)
            {
                letterSize = text.characterSize;
                letterSpacing = text.lineSpacing;
                hasLetters = true;
            }

            if (shrunk == text)
            {
                text.characterSize = letterSize;
                text.lineSpacing = letterSpacing;
                text.transform.localPosition = shrunkPosition;
                shrunk = null;
            }
        }

        private static Fitting Choose(TextMesh text, IList<IList<string>> choices)
        {
            Fitting fitting = Shrink(text, choices[0]);
            for (int i = choices.Count == 1 ? 0 : 1; !fitting.Fits && i < choices.Count; i++)
            {
                if (i > 0)
                {
                    fitting = Shrink(text, choices[i]);
                    if (fitting.Fits)
                        break;
                }

                fitting = Widen(text, choices[i], fitting);
            }

            return fitting;
        }

        /// <summary>
        /// Returns <paramref name="lines"/> laid out at the largest letter scale they fit at, or at the smallest scale
        /// when they fit at none.
        /// </summary>
        private static Fitting Shrink(TextMesh text, IList<string> lines)
        {
            Fitting fitting = null;
            foreach (float scale in Scales())
            {
                fitting = Layout(text, lines, scale, YardstickShare);
                if (fitting.Fits)
                    break;
            }

            return fitting;
        }

        /// <summary>
        /// Returns <paramref name="lines"/> laid out at the smallest letter scale and the narrowest width up to
        /// <see cref="WidestShare"/> they fit in, or else at the narrowest width that takes the fewest lines, or
        /// <paramref name="narrowest"/> when no width takes fewer lines than it.
        /// </summary>
        private static Fitting Widen(TextMesh text, IList<string> lines, Fitting narrowest)
        {
            Fitting best = narrowest;
            for (float share = YardstickShare + ShareStep; share <= WidestShare + ShareStep / 2f; share += ShareStep)
            {
                Fitting fitting = Layout(text, lines, SmallestScale, share);
                if (fitting.Fits)
                    return fitting;

                if (fitting.Lines.Count < best.Lines.Count)
                    best = fitting;
            }

            return best;
        }

        private static IEnumerable<float> Scales()
        {
            for (float scale = 1f; scale > SmallestScale + 0.005f; scale -= ScaleStep)
                yield return scale;

            yield return SmallestScale;
        }

        private static Fitting Layout(TextMesh text, IList<string> lines, float scale, float share)
        {
            List<string> wrapped = Wrap(text, lines, Width(text, Yardstick) * share / scale);
            return new Fitting(wrapped, scale, Height(wrapped.Count, scale) <= LinesThatFit);
        }

        private static float Height(int lines, float scale)
        {
            return lines * LineSpacing * scale;
        }

        /// <summary>
        /// Returns the height of a line of <paramref name="text"/> at its own letter size and line spacing, in the
        /// units of its parent, or 0 when it can't be measured.
        /// </summary>
        private static float LineHeight(TextMesh text)
        {
            var probe = new GameObject(Plugin.PLUGIN_NAME + " text probe");
            try
            {
                Renderer renderer = probe.AddComponent<MeshRenderer>();
                TextMesh mesh = probe.AddComponent<TextMesh>();
                mesh.font = text.font;
                mesh.fontSize = text.fontSize;
                mesh.fontStyle = text.fontStyle;
                mesh.characterSize = letterSize;
                mesh.lineSpacing = letterSpacing;
                mesh.anchor = TextAnchor.MiddleCenter;
                mesh.text = "A";
                float one = renderer.bounds.size.y;
                mesh.text = "A\nA";
                float two = renderer.bounds.size.y;
                return Mathf.Max(0f, two - one) * text.transform.localScale.y;
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }
        }

        private static List<string> Wrap(TextMesh text, IList<string> lines, float limit)
        {
            var wrapped = new List<string>();
            var line = new StringBuilder();
            foreach (string paragraph in lines)
            {
                foreach (string word in paragraph.Split(' '))
                {
                    string longer = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && Width(text, longer) > limit)
                    {
                        wrapped.Add(line.ToString());
                        line.Length = 0;
                        line.Append(word);
                    }
                    else
                    {
                        line.Length = 0;
                        line.Append(longer);
                    }
                }

                wrapped.Add(line.ToString());
                line.Length = 0;
            }

            return wrapped;
        }

        private static float Width(TextMesh text, string line)
        {
            Font font = text.font;
            font.RequestCharactersInTexture(line, text.fontSize, text.fontStyle);
            float width = 0f;
            foreach (char letter in line)
            {
                CharacterInfo info;
                if (font.GetCharacterInfo(letter, out info, text.fontSize, text.fontStyle))
                    width += info.advance;
            }

            return width;
        }

        /// <summary>Lines wrapped to fit the notification at a letter scale, and whether they fit it.</summary>
        private sealed class Fitting
        {
            public Fitting(List<string> lines, float scale, bool fits)
            {
                Lines = lines;
                Scale = scale;
                Fits = fits;
            }

            public List<string> Lines { get; }

            public float Scale { get; }

            public bool Fits { get; }
        }
    }
}
