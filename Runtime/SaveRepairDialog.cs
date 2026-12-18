using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace KeeviFixes.Runtime
{
    /// <summary>
    /// Pauses the game and shows the player, on a parchment built from the game's own settings menu in front of them,
    /// what loading removed from the save, letting them continue, suppress saving and continue, or quit without saving.
    /// </summary>
    internal sealed class SaveRepairDialog : MonoBehaviour
    {
        private const int BodyWidth = 52;
        private const float BodyScale = 0.013f;
        private const float BodyLineSpacing = 0.8f;
        private const float BodyTop = 2.02f;
        private const float BodyBottom = -0.74f;
        private const float BodyMaxWidth = 2.1f;
        private const float TitleMaxWidth = 1.4f;
        private const float ButtonsBelowBody = 0.2f;
        private const float ParchmentBelowButtons = 0.19f;
        private const float ButtonSpacing = 0.68f;
        private const float ButtonWidening = 1.4f;
        private const float ButtonTextScale = 0.011f;
        private const float ButtonTextRoom = 0.85f;
        private const float MenuDrop = 1.1f;
        private const float MenuDistance = 1.3f;
        private const float SlideDistance = 4f;
        private const float SlideSeconds = 0.3f;
        private const float LongestSlideStep = 1f / 30f;

        private const string Title = "Save repair";

        private const string Intro = "Keevi Fixes removed missing or broken data from the save so it could load.";

        private const string Advice =
            "If you expected this, press continue. If not, don't save the game, we recommend checking the mods for " +
            "updates and the BepInEx log, or reporting the problem to the mod authors.";

        private static readonly AccessTools.FieldRef<StartMenu, GameObject> SettingsUi =
            AccessTools.FieldRefAccess<StartMenu, GameObject>("settingsUI");

        private static readonly FieldInfo SettingsMid = AccessTools.Field(typeof(StartMenu), "settingsMid");

        private static readonly Vector3 SlideOffset = Vector3.down * SlideDistance;

        private static SaveRepairDialog instance;

        private StartMenu menu;
        private Transform panel;
        private Vector3 panelRest;
        private bool sliding;
        private bool paused;
        private float pausedTimeScale;
        private bool lookWasEnabled;

        /// <summary>Gets whether the dialog is open.</summary>
        public static bool IsOpen
        {
            get { return instance != null; }
        }

        /// <summary>
        /// Pauses the game and opens the dialog for <paramref name="report"/> in front of the player, unless one is
        /// open.
        /// </summary>
        /// <returns>Whether the dialog is open; false when it could not be built from the game's menu.</returns>
        public static bool Open(SaveRepairReport report)
        {
            if (instance != null)
                return true;

            StartMenu menu = FindObjectOfType<StartMenu>();
            Templates templates = Templates.Find(menu);
            if (templates == null || !CanSeePlayer())
            {
                Plugin.Log.LogWarning(
                    "Could not build the save repair dialog from the game's menu, the game may have updated. " +
                    "Showing a notification instead.");
                return false;
            }

            var root = new GameObject(Plugin.PLUGIN_NAME + " save repair dialog");
            root.SetActive(false);
            root.layer = templates.Settings.gameObject.layer;
            var dialog = root.AddComponent<SaveRepairDialog>();
            dialog.menu = menu;
            try
            {
                dialog.Build(report, templates);
            }
            catch (Exception ex)
            {
                Destroy(root);
                Plugin.Log.LogError("Could not build the save repair dialog, showing a notification instead: " + ex);
                return false;
            }

            instance = dialog;
            dialog.Pause();
            dialog.SlideIn();
            return true;
        }

        private static bool CanSeePlayer()
        {
            return Settings.VRLookEnabled ? Refs.observerMirror != null : Camera.main != null;
        }

        private void Build(SaveRepairReport report, Templates templates)
        {
            transform.localScale = menu.transform.lossyScale;
            panel = new GameObject("panel") { layer = gameObject.layer }.transform;
            panel.SetParent(transform, false);
            panel.localPosition = templates.Settings.localPosition;
            panel.localRotation = templates.Settings.localRotation;
            panel.localScale = templates.Settings.localScale;

            Transform parchment = Instantiate(templates.Parchment, panel, false).transform;
            TextMesh title = Instantiate(templates.Banner, panel, false).GetComponentInChildren<TextMesh>(true);
            TextMesh body = Instantiate(templates.Text, panel, false).GetComponent<TextMesh>();
            var buttons = new List<GameObject>
            {
                AddButton(templates.Button, panel, -ButtonSpacing, "continue", Continue),
                AddButton(templates.Button, panel, 0f, "suppress saving\nand continue", SuppressAndContinue),
                AddButton(templates.Button, panel, ButtonSpacing, "quit without\nsaving", Quit),
            };

            gameObject.SetActive(true);
            title.text = Title;
            Fit(title, panel, TitleMaxWidth, float.MaxValue);
            WriteBody(body, report);
            Fit(body, panel, BodyMaxWidth, BodyTop - BodyBottom);
            float buttonsY = PanelBounds(body.GetComponent<Renderer>(), panel).min.y - ButtonsBelowBody;
            foreach (GameObject button in buttons)
            {
                Vector3 position = button.transform.localPosition;
                button.transform.localPosition = new Vector3(position.x, buttonsY, position.z);
                FitLabel(button, panel);
            }

            ShrinkParchment(parchment, panel, buttonsY - ParchmentBelowButtons);
            PlaceInFrontOfPlayer();
            panelRest = panel.localPosition;
        }

        private static GameObject AddButton(GameObject template, Transform panel, float x, string label, Action pressed)
        {
            GameObject button = Instantiate(template, panel, false);
            Vector3 position = template.transform.localPosition;
            button.transform.localPosition = new Vector3(x, position.y, position.z);
            foreach (StartMenuButton original in button.GetComponentsInChildren<StartMenuButton>(true))
            {
                GameObject host = original.gameObject;
                DestroyImmediate(original);
                host.AddComponent<SaveRepairButton>().Pressed = pressed;
                Vector3 size = host.transform.localScale;
                host.transform.localScale = new Vector3(size.x * ButtonWidening, size.y, size.z);
            }

            foreach (TextMesh text in button.GetComponentsInChildren<TextMesh>(true))
            {
                if (text.name != "text")
                {
                    text.gameObject.SetActive(false);
                    continue;
                }

                text.text = label;
                text.transform.localScale = Vector3.one * ButtonTextScale;
                Transform background = button.GetComponentInChildren<SaveRepairButton>(true).transform;
                text.transform.localPosition = new Vector3(
                    background.localPosition.x,
                    background.localPosition.y,
                    text.transform.localPosition.z);
            }

            return button;
        }

        private static void WriteBody(TextMesh body, SaveRepairReport report)
        {
            body.transform.localPosition = new Vector3(0f, BodyTop, body.transform.localPosition.z);
            body.transform.localScale = Vector3.one * BodyScale;
            body.anchor = TextAnchor.UpperCenter;
            body.alignment = TextAlignment.Left;
            body.lineSpacing = BodyLineSpacing;
            body.text = BodyText(report);
        }

        private static string BodyText(SaveRepairReport report)
        {
            var lines = new List<string>();
            lines.AddRange(SaveRepairText.Wrap(Intro, BodyWidth));
            lines.Add(string.Empty);
            foreach (string line in SaveRepairText.Summary(report))
            {
                List<string> wrapped = SaveRepairText.Wrap(line, BodyWidth - 2);
                for (int i = 0; i < wrapped.Count; i++)
                    lines.Add((i == 0 ? "- " : "  ") + wrapped[i]);
            }

            lines.Add(string.Empty);
            lines.AddRange(SaveRepairText.Wrap(Advice, BodyWidth));
            lines.Add(string.Empty);
            string path = SaveRepairText.LogPath();
            if (path != null)
            {
                lines.Add("More details in the log:");
                lines.AddRange(SaveRepairText.Wrap(path, BodyWidth));
            }
            else
            {
                lines.Add("More details in the BepInEx log.");
            }

            return string.Join("\n", lines.ToArray());
        }

        private static void FitLabel(GameObject button, Transform panel)
        {
            Renderer background = button.GetComponentInChildren<SaveRepairButton>(true).GetComponent<Renderer>();
            Vector3 room = PanelBounds(background, panel).size * ButtonTextRoom;
            foreach (TextMesh text in button.GetComponentsInChildren<TextMesh>(false))
                Fit(text, panel, room.x, room.y);
        }

        private static void Fit(TextMesh text, Transform panel, float width, float height)
        {
            Vector3 size = PanelBounds(text.GetComponent<Renderer>(), panel).size;
            if (size.x <= 0f || size.y <= 0f)
                return;

            float shrink = Mathf.Min(1f, width / size.x, height / size.y);
            text.transform.localScale *= shrink;
        }

        /// <summary>
        /// Shortens <paramref name="parchment"/> to end at <paramref name="bottom"/>, keeping its top, and moves
        /// <paramref name="panel"/> down so that the parchment's middle stays where it was.
        /// </summary>
        private static void ShrinkParchment(Transform parchment, Transform panel, float bottom)
        {
            Bounds bounds = PanelBounds(parchment.GetComponent<Renderer>(), panel);
            float top = bounds.max.y;
            float stretch = (top - bottom) / bounds.size.y;
            if (stretch >= 1f)
                return;

            Vector3 position = parchment.localPosition;
            Vector3 scale = parchment.localScale;
            parchment.localPosition = new Vector3(position.x, top - stretch * (top - position.y), position.z);
            parchment.localScale = new Vector3(scale.x, scale.y * stretch, scale.z);
            panel.localPosition += Vector3.down * ((1f - stretch) * bounds.size.y / 2f);
        }

        private static Bounds PanelBounds(Renderer renderer, Transform panel)
        {
            Bounds world = renderer.bounds;
            Vector3 size = panel.InverseTransformVector(world.size);
            return new Bounds(
                panel.InverseTransformPoint(world.center),
                new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)));
        }

        private void PlaceInFrontOfPlayer()
        {
            Transform view = Settings.VRLookEnabled ? Refs.observerMirror.transform : Camera.main.transform;
            transform.position = view.position;
            transform.rotation = view.rotation;
            if (!Settings.VRLookEnabled)
                transform.Translate(Vector3.down * MenuDrop, Space.Self);

            transform.Translate(Vector3.forward * MenuDistance, Space.Self);
            Physics.SyncTransforms();
        }

        private void Pause()
        {
            if (CrateInventoryUI.instance != null)
                CrateInventoryUI.instance.HideInventory(true);

            if (MissionListUI.instance != null)
                MissionListUI.instance.SetMenuActive(false);

            if (PlayerNeedsUI.instance != null)
                PlayerNeedsUI.instance.CloseNeedsUI();

            paused = true;
            pausedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            lookWasEnabled = MouseLook.MouseLookIsEnabled();
            MouseLook.ToggleMouseLookAndCursor(false);
            GameState.wasInSettingsMenu = true;
            if (UISoundPlayer.instance != null)
                UISoundPlayer.instance.PlayUISound(UISounds.smallPop, 0.75f, 1f);

            Plugin.Log.LogInfo("Showing what loading removed from the save; the game is paused.");
        }

        private void Continue()
        {
            if (sliding)
                return;

            Plugin.Log.LogInfo("The player continued after the save repair.");
            Close();
        }

        private void SuppressAndContinue()
        {
            if (sliding)
                return;

            SaveSuppression.TurnOn();
            Close();
        }

        private void Quit()
        {
            if (sliding)
                return;

            Plugin.Log.LogInfo("The player quit without saving after the save repair.");
            SaveSuppression.TurnOn();
            Application.Quit();
        }

        private void SlideIn()
        {
            panel.localPosition = panelRest + SlideOffset;
            StartCoroutine(Slide(panelRest, null));
        }

        private void Close()
        {
            StartCoroutine(Slide(panelRest + SlideOffset, Finish));
        }

        private void Finish()
        {
            Resume();
            instance = null;
            Destroy(gameObject);
        }

        /// <summary>
        /// Moves the dialog's panel to <paramref name="target"/> with the easing of the game's settings menu, in real
        /// time, ignores button presses until it arrives, then calls <paramref name="arrived"/>.
        /// </summary>
        private IEnumerator Slide(Vector3 target, Action arrived)
        {
            sliding = true;
            Vector3 start = panel.localPosition;
            for (float time = 0f; time < SlideSeconds; time += Mathf.Min(Time.unscaledDeltaTime, LongestSlideStep))
            {
                panel.localPosition = Vector3.Lerp(start, target, ExponentialInOut(time / SlideSeconds));
                yield return null;
            }

            panel.localPosition = target;
            Physics.SyncTransforms();
            sliding = false;
            arrived?.Invoke();
        }

        /// <summary>
        /// Returns how far, from 0 to 1, the exponential in-out easing of the game's settings menu has gone when
        /// <paramref name="progress"/> of its time has passed.
        /// </summary>
        private static float ExponentialInOut(float progress)
        {
            float halves = progress * 2f;
            if (halves < 1f)
                return Mathf.Pow(2f, 10f * (halves - 1f)) / 2f;

            return (2f - Mathf.Pow(2f, -10f * (halves - 1f))) / 2f;
        }

        private void Resume()
        {
            if (!paused)
                return;

            paused = false;
            Time.timeScale = pausedTimeScale;
            MouseLook.ToggleMouseLookAndCursor(true);
            MouseLook.ToggleMouseLook(lookWasEnabled);
            if (menu != null && menu.isActiveAndEnabled)
                menu.StartCoroutine(ClearSettingsFlag());
            else
                GameState.wasInSettingsMenu = false;
        }

        private static IEnumerator ClearSettingsFlag()
        {
            yield return new WaitForEndOfFrame();
            GameState.wasInSettingsMenu = false;
        }

        private void OnDestroy()
        {
            Resume();
            if (instance == this)
                instance = null;
        }

        /// <summary>The parts of the game's settings menu the dialog is built from.</summary>
        private sealed class Templates
        {
            private Templates(Transform settings, GameObject parchment, GameObject banner, GameObject text,
                GameObject button)
            {
                Settings = settings;
                Parchment = parchment;
                Banner = banner;
                Text = text;
                Button = button;
            }

            public Transform Settings { get; }

            public GameObject Parchment { get; }

            public GameObject Banner { get; }

            public GameObject Text { get; }

            public GameObject Button { get; }

            /// <summary>
            /// Returns the parts of the settings menu of <paramref name="menu"/>, taken from its middle panel when the
            /// game has one, or null when one of them is missing.
            /// </summary>
            public static Templates Find(StartMenu menu)
            {
                GameObject settings = menu != null ? SettingsUi(menu) : null;
                if (settings == null)
                    return null;

                Transform parts = PartsOf(menu, settings.transform);
                Transform parchment = parts.Find("bg");
                Transform banner = parts.Find("bg (1)");
                Transform text = parts.Find("text (1)");
                Transform button = parts.Find("button back");
                bool complete = parchment != null && banner != null && text != null && button != null
                    && parchment.GetComponent<Renderer>() != null
                    && banner.GetComponentInChildren<TextMesh>(true) != null
                    && text.GetComponent<TextMesh>() != null
                    && button.GetComponentInChildren<StartMenuButton>(true) != null
                    && button.Find("text") != null;
                if (!complete)
                    return null;

                return new Templates(
                    settings.transform,
                    parchment.gameObject,
                    banner.gameObject,
                    text.gameObject,
                    button.gameObject);
            }

            private static Transform PartsOf(StartMenu menu, Transform settings)
            {
                Transform middle = SettingsMid != null ? SettingsMid.GetValue(menu) as Transform : null;
                return middle != null ? middle : settings;
            }
        }
    }
}
