using System;
using System.Collections;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;
using VRTRAKILL.Utilities;

namespace Plugin.Systems.Updates
{
    // A small text strip at the bottom of the main menu, shown for a few seconds; it takes no input.
    internal static class UpdateNotice
    {
        private const float ShowSeconds = 15f;
        private const float MaxWaitSeconds = 600f;

        // Waits for the main menu, shows the text there for 15 seconds, then removes it; gives up after 10 minutes.
        // bottomOffset lifts the strip so two notices of two lines each (update and startup warning) fit under the menu.
        public static IEnumerator ShowOnMainMenu(string text, float bottomOffset = 20)
        {
            for (float waited = 0; !IsMainMenuReady(); waited += 1f)
            {
                if (waited > MaxWaitSeconds) yield break;
                yield return new WaitForSecondsRealtime(1f);
            }
            // the menu canvases convert in the frames after the scene loads; add the notice after them
            yield return new WaitForSecondsRealtime(2f);

            GameObject notice = null;
            try { notice = Create(text, bottomOffset); }
            catch (Exception e) { Vars.Log.LogWarning("Could not show the update notice: " + e.Message); }
            if (notice == null) yield break;

            yield return new WaitForSecondsRealtime(ShowSeconds);
            if (notice != null) UnityEngine.Object.Destroy(notice);
        }

        // Returns true when the main menu is open and the VR camera exists. If a game update removed what tells the menu
        // apart, the notice goes in the first view there is.
        private static bool IsMainMenuReady()
        {
            try { return IsMainMenuOpen() && Vars.MainCamera != null; }
            catch (Exception e) when (e is TypeLoadException || e is MissingMemberException) { return Vars.MainCamera != null; }
            catch (Exception) { return false; }
        }

        // On its own: a game type that is gone fails the whole method that names it, before any try inside it runs.
        // GetInstance avoids the one-shot Find of Instance.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool IsMainMenuOpen()
            => MonoSingleton.GetInstance(typeof(OptionsManager)) is OptionsManager O && O != null && O.mainMenu;

        // Builds the notice canvas and converts it to a VR canvas like the game menus. onMonitor: a black window with the
        // text instead, for the monitor only, until it is destroyed (needs the headset mirror off: HeadsetMirror).
        internal static GameObject Create(string text, float bottomOffset, bool onMonitor = false)
        {
            GameObject root = new GameObject("VRTRAKILL Update Notice");
            try { Build(root, text, bottomOffset, onMonitor); }
            catch (Exception) { UnityEngine.Object.Destroy(root); throw; }
            return root;
        }

        private static void Build(GameObject root, string text, float bottomOffset, bool onMonitor)
        {
            if (onMonitor)
            {
                root.hideFlags = HideFlags.HideAndDontSave;
                UnityEngine.Object.DontDestroyOnLoad(root);
                root.AddComponent<VRCamera.MonitorOnly>(); // before the canvas exists, so no conversion pass can take it
            }
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = onMonitor ? 32001 : 30000; // over the streamer view (StreamerOverlay)
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            if (onMonitor) scaler.matchWidthOrHeight = 1f; // a very wide window would cut the text off at the top

            if (onMonitor)
            {
                Image back = new GameObject("Background", typeof(RectTransform)).AddComponent<Image>();
                back.transform.SetParent(root.transform, false);
                back.rectTransform.anchorMin = Vector2.zero; back.rectTransform.anchorMax = Vector2.one;
                back.rectTransform.offsetMin = back.rectTransform.offsetMax = Vector2.zero;
                back.color = Color.black;
            }

            GameObject panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);
            RectTransform panelRect = (RectTransform)panel.transform;
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(.5f, 0);
            panelRect.pivot = new Vector2(.5f, 0);
            panelRect.anchoredPosition = new Vector2(0, bottomOffset);
            panelRect.sizeDelta = new Vector2(1300, 70);
            Image background = panel.AddComponent<Image>();
            background.color = new Color(0, 0, 0, .8f);
            background.raycastTarget = false;

            GameObject label = new GameObject("Text", typeof(RectTransform));
            label.transform.SetParent(panel.transform, false);
            RectTransform labelRect = (RectTransform)label.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(20, 0);
            labelRect.offsetMax = new Vector2(-20, 0);
            Text t = label.AddComponent<Text>();
            t.font = FindFont();
            t.fontSize = 30;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.color = Color.white;
            t.raycastTarget = false;
            t.text = text;
            // a warning and where to get the update take two lines: the strip grows upwards to fit them
            panelRect.sizeDelta = new Vector2(1300, Mathf.Max(70, t.preferredHeight + 20));

            if (onMonitor) return;
            UI.UIConverter.ConvertCanvas(canvas);
            // the UI camera only draws the UI layer, and objects made in code start on Default
            root.RecursiveChangeLayer((int)Layers.UI);
        }

        // Returns a font the game already uses, or Unity's built-in runtime font.
        private static Font FindFont()
        {
            foreach (Text existing in Resources.FindObjectsOfTypeAll<Text>())
                if (existing != null && existing.font != null) return existing.font;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }
}
