using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
// UX/UI code
namespace Shotgun
{
    public class MenuUI : MonoBehaviour
    {
        public ShotgunGame game;
        public bool showHelp = true;

        VisualElement root, menu, done, donePanel;
        Label sign, help;
        readonly Dictionary<string, VisualElement> panels = new Dictionary<string, VisualElement>();
        string current = "main";
        VisualElement levelList;
        Label lockHint;
        Button resumeBtn;
        readonly Dictionary<string, Label> settingVals = new Dictionary<string, Label>();

        // keyboard selection
        readonly Dictionary<Button, Action> btnAction = new Dictionary<Button, Action>();
        readonly List<Button> actions = new List<Button>();
        bool selVisible;

        // level complete
        Label doneKicker, doneTitle, doneTime, doneBest, doneDeaths, doneNote, doneHint;
        Button doneNext;

        readonly string[] Zooms = { "auto", "1", "1.5", "2" };

        public void Build()
        {
            var ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.name = "Shotgun UI";
            ps.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/ShotgunTheme");
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1600, 900);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 1f;   // 900 UI px = screen height, the same scale the HUD and camera use
            ps.sortingOrder = 10;

            var go = new GameObject("UI");
            go.SetActive(false);
            go.transform.SetParent(transform, false);
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = ps;
            go.SetActive(true);

            var uss = Resources.Load<StyleSheet>("UI/Shotgun");
            var r = doc.rootVisualElement;
            if (uss != null) r.styleSheets.Add(uss); else Debug.LogError("Shotgun: Resources/UI/Shotgun.uss missing");
            if (SpriteLib.font != null) r.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(SpriteLib.font));
            r.pickingMode = PickingMode.Ignore;

            root = new VisualElement(); root.AddToClassList("sg"); root.pickingMode = PickingMode.Ignore;
            r.Add(root);

            // the bottom guide during gameplay located at the bottom right of the screen
            sign = Lbl("", "sign"); sign.pickingMode = PickingMode.Ignore; sign.style.display = DisplayStyle.None;
            root.Add(sign);
            help = Lbl("A / D move  ·  Space jump  ·  Left click fire / boost in the air  ·  Q dash (WASD aims it)  ·  E sword / parry  ·  R restart", "help");
            help.pickingMode = PickingMode.Ignore;
            root.Add(help);

            BuildMenu();
            BuildDone();
            LoadSettings();
        }

        // ---------- helpers ----------
        static Label Lbl(string text, params string[] cls)
        {
            var l = new Label(text);
            foreach (var c in cls) l.AddToClassList(c);
            return l;
        }
        Button Btn(VisualElement parent, string text, Action a, params string[] cls)
        {
            var b = new Button { text = text, focusable = false };
            b.AddToClassList("btn");
            foreach (var c in cls) b.AddToClassList(c);
            b.clicked += a;
            btnAction[b] = a;
            parent.Add(b);
            return b;
        }
        VisualElement Panel(string id)
        {
            var p = new VisualElement(); p.AddToClassList("panel");
            p.style.display = DisplayStyle.None;
            menu.Add(p); panels[id] = p;
            return p;
        }

        // ---------- menu ----------
        void BuildMenu()
        {
            menu = new VisualElement(); menu.AddToClassList("menu");
            root.Add(menu);
            var gunTex = Resources.Load<Texture2D>("UI/menu_gun");
            if (gunTex != null)
            {
                foreach (var shadow in new[] { true, false })   // drop shadow first, then the gun
                {
                    var g = new VisualElement(); g.AddToClassList("menu-gun");
                    if (shadow) g.AddToClassList("menu-gun-shadow");
                    g.style.backgroundImage = new StyleBackground(gunTex);
                    g.pickingMode = PickingMode.Ignore;
                    menu.Add(g);
                }
            }

            var main = Panel("main");
            main.Add(Lbl("Shotgun", "h1"));
            Btn(main, "Play", () => Show("play"));
            Btn(main, "Settings", () => Show("settings"));
            Btn(main, "Exit", () => Show("exit"));
            main.Add(Lbl("Esc pauses and returns here", "hint"));

            var play = Panel("play");
            play.Add(Lbl("Play", "h2"));
            resumeBtn = Btn(play, "Resume", () => game.StartPlay());
            Btn(play, "Tutorial", () => { game.LoadLevel(0); game.StartPlay(); });
            Btn(play, "Level select", () => Show("levels"));
            Btn(play, "Back", () => Show("main"), "back");

            var levels = Panel("levels");
            levels.Add(Lbl("Level select", "h2"));
            levelList = new VisualElement(); levels.Add(levelList);
            lockHint = Lbl("", "hint"); levels.Add(lockHint);
            Btn(levels, "Back", () => Show("play"), "back");

            var set = Panel("settings");
            set.Add(Lbl("Settings", "h2"));
            Opt(set, "sound", "Sound effects", () => game.sfx.SetSound(!game.sfx.soundOn));
            Opt(set, "music", "Music", () => game.sfx.SetMusic(!game.sfx.musicOn));
            Opt(set, "shake", "Screen shake", () => game.screenShake = !game.screenShake);
            Opt(set, "zoom", "Camera zoom", () => game.rig.zoomSetting = Zooms[(Array.IndexOf(Zooms, game.rig.zoomSetting) + 1) % Zooms.Length]);
            Opt(set, "hud", "Show HUD", () => game.hud.showHud = !game.hud.showHud);
            Opt(set, "help", "Show controls hint", () => showHelp = !showHelp);
            Opt(set, "minimap", "Minimap (M)", () => game.hud.showMinimap = !game.hud.showMinimap);
            Opt(set, "arrows", "Offscreen enemy arrows", () => game.hud.showArrows = !game.hud.showArrows);
            var keys = new VisualElement(); keys.AddToClassList("keys"); set.Add(keys);
            foreach (var (k, d) in new[] {
                ("A / D", "Move"), ("Space", "Jump"),
                ("Left click", "Fire: hurts monsters, shoots down spit, up to 5 weakening boosts in the air"),
                ("Q + WASD", "Dash (you can't be hit mid-dash)"),
                ("E", "Sword swing toward the cursor: hits monsters, parries spit back"),
                ("R", "Restart level (from the start, not the checkpoint)"),
                ("M", "Show / hide minimap"),
                ("Esc", "Pause / menu") })
            {
                var row = new VisualElement(); row.AddToClassList("keyrow");
                row.Add(Lbl(k, "kbd")); row.Add(Lbl(d, "keydesc"));
                keys.Add(row);
            }
            Btn(set, "Back", () => Show("main"), "back");

            var exit = Panel("exit");
            exit.Add(Lbl("Thanks for playing", "h2"));
            exit.Add(Lbl("Quit to the desktop?", "sub"));
            Btn(exit, "Quit", Quit);
            Btn(exit, "Back to menu", () => Show("main"));
        }

        void Opt(VisualElement parent, string key, string name, Action toggle)
        {
            var b = Btn(parent, "", () => { toggle(); SaveSettings(); RenderSettings(); }, "opt");
            b.Add(Lbl(name));
            var v = Lbl("", "val"); b.Add(v);
            settingVals[key] = v;
        }

        void RenderSettings()
        {
            settingVals["sound"].text = game.sfx.soundOn ? "On" : "Off";
            settingVals["music"].text = game.sfx.musicOn ? "On" : "Off";
            settingVals["shake"].text = game.screenShake ? "On" : "Off";
            settingVals["zoom"].text = game.rig.zoomSetting == "auto" ? "Auto" : game.rig.zoomSetting + "x";
            settingVals["hud"].text = game.hud.showHud ? "On" : "Off";
            settingVals["help"].text = showHelp ? "On" : "Off";
            settingVals["arrows"].text = game.hud.showArrows ? "On" : "Off";
            settingVals["minimap"].text = game.hud.showMinimap ? "On" : "Off";
        }

        void RenderLevels()
        {
            levelList.Clear();
            var L = game.levels.levels;
            for (int i = 1; i < L.Length; i++)
            {
                int idx = i;
                if (game.LevelUnlocked(i)) Btn(levelList, L[i].name, () => { game.LoadLevel(idx); game.StartPlay(); });
                else
                {
                    var b = Btn(levelList, "", () => lockHint.text = "Locked: finish the tutorial first.", "locked");
                    var icon = new VisualElement(); icon.AddToClassList("lock-icon");
                    var lockTex = Resources.Load<Texture2D>("UI/lock");
                    if (lockTex != null) icon.style.backgroundImage = new StyleBackground(lockTex);
                    b.Add(icon);
                    b.Add(Lbl(L[i].name));
                    b.Add(Lbl("Locked", "small"));
                }
            }
            lockHint.text = game.prog.tutorialDone ? "" : "Finish the tutorial to unlock the levels.";
        }

        public void Show(string id)
        {
            current = id;
            foreach (var kv in panels) kv.Value.style.display = kv.Key == id ? DisplayStyle.Flex : DisplayStyle.None;
            if (id == "settings") RenderSettings();
            if (id == "levels") RenderLevels();
            if (id == "play") resumeBtn.style.display = game.started ? DisplayStyle.Flex : DisplayStyle.None;
            RebuildActions(panels[id]);
        }

        public void OpenMenu() { menu.style.display = DisplayStyle.Flex; done.style.display = DisplayStyle.None; Show("main"); }
        public void CloseAll() { menu.style.display = DisplayStyle.None; done.style.display = DisplayStyle.None; actions.Clear(); }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // level complete, displays after completing the current level. runs a check on the game after the player touched the flag when it spawns
        void BuildDone()
        {
            done = new VisualElement(); done.AddToClassList("done");
            done.style.backgroundImage = new StyleBackground(RadialDim());
            done.style.display = DisplayStyle.None;
            root.Add(done);
            donePanel = new VisualElement(); donePanel.AddToClassList("panel"); donePanel.AddToClassList("done-panel");
            done.Add(donePanel);
            doneKicker = Lbl("Level complete", "done-kicker"); donePanel.Add(doneKicker);
            doneTitle = Lbl("", "h2"); donePanel.Add(doneTitle);
            var stats = new VisualElement(); stats.AddToClassList("stats"); donePanel.Add(stats);
            var s1 = new VisualElement(); s1.AddToClassList("stat"); stats.Add(s1);
            s1.Add(Lbl("Time", "stat-name")); doneTime = Lbl("", "stat-val"); s1.Add(doneTime); doneBest = Lbl("", "stat-note"); s1.Add(doneBest);
            var s2 = new VisualElement(); s2.AddToClassList("stat"); s2.AddToClassList("last"); stats.Add(s2);
            s2.Add(Lbl("Deaths", "stat-name")); doneDeaths = Lbl("", "stat-val"); s2.Add(doneDeaths);
            doneNote = Lbl("", "sub"); donePanel.Add(doneNote);
            doneNext = Btn(donePanel, "Next level", NextLevel);
            Btn(donePanel, "Replay", Replay);
            Btn(donePanel, "Menu", ToMenu);
            doneHint = Lbl("", "hint"); donePanel.Add(doneHint);
        }

        bool HasNext => game.levelIdx + 1 < game.levels.levels.Length;
        void NextLevel() { if (HasNext) { game.LoadLevel(game.levelIdx + 1); game.StartPlay(); } }
        void Replay() { game.Respawn(true); game.StartPlay(); }
        void ToMenu() { game.started = false; game.OpenMenu(); }   // finished runs can't be "resumed"

        public void ShowDone(float prevBest)
        {
            var L = game.level;
            bool isBest = prevBest <= 0 || game.time < prevBest;
            doneKicker.text = game.levelIdx == 0 ? "Tutorial" : "Level complete";
            doneTitle.text = L.Name + " complete!";
            doneTime.text = game.time.ToString("0.00") + "s";
            doneBest.text = isBest ? (prevBest <= 0 ? "First clear" : "New best!") : "Best " + prevBest.ToString("0.00") + "s";
            doneDeaths.text = game.deaths.ToString();
            doneNote.text = HasNext ? "" : "You've beaten every level. Thanks for playing!";
            doneNote.style.display = HasNext ? DisplayStyle.None : DisplayStyle.Flex;
            doneNext.style.display = HasNext ? DisplayStyle.Flex : DisplayStyle.None;
            if (HasNext) doneNext.text = "Next level: " + game.levels.levels[game.levelIdx + 1].name;
            doneHint.text = (HasNext ? "Enter: next level" : "Enter: replay") + "  ·  R: replay  ·  Esc: menu";
            menu.style.display = DisplayStyle.None;
            done.style.display = DisplayStyle.Flex;
            donePanel.RemoveFromClassList("in");
            donePanel.schedule.Execute(() => donePanel.AddToClassList("in")).StartingIn(16);   // slide-in like the web card
            RebuildActions(donePanel);
        }

        // dark background on the level complete card
        static Texture2D RadialDim()
        {
            const int N = 64;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Color a = new Color(20 / 255f, 22 / 255f, 28 / 255f, .45f), b = new Color(10 / 255f, 11 / 255f, 15 / 255f, .85f);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float dx = (x + .5f) / N * 2 - 1, dy = (y + .5f) / N * 2 - 1;
                    t.SetPixel(x, y, Color.Lerp(a, b, Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / 1.414f)));
                }
            t.Apply();
            return t;
        }

        // keyboard
        void RebuildActions(VisualElement panel)
        {
            actions.Clear();
            panel.Query<Button>().ForEach(b => actions.Add(b));
            ClearSel(); selVisible = false;
        }
        void ClearSel() { foreach (var b in actions) b.RemoveFromClassList("sel"); }

        // called from ShotgunGame.Update while the menu or the level-complete card is open
        public void Keys()
        {
            if (game.state == GameState.Done)
            {
                if (GameInput.Pressed(K.Confirm) && !selVisible) { if (HasNext) NextLevel(); else Replay(); return; }
                if (GameInput.Pressed(K.Restart)) { Replay(); return; }
                if (GameInput.Pressed(K.Menu)) { ToMenu(); return; }
            }
            else if (GameInput.Pressed(K.Menu))
            {
                if (current == "levels") Show("play");
                else if (current != "main") Show("main");
                else if (game.started) game.StartPlay();
                return;
            }
            var visible = actions.FindAll(b => b.resolvedStyle.display != DisplayStyle.None);
            if (visible.Count == 0) return;
            int dir = (GameInput.Pressed(K.Down) ? 1 : 0) - (GameInput.Pressed(K.Up) ? 1 : 0);
            if (dir != 0)
            {
                int i = selVisible ? visible.FindIndex(b => b.ClassListContains("sel")) : -1;
                i = i < 0 ? 0 : (i + dir + visible.Count) % visible.Count;
                ClearSel(); visible[i].AddToClassList("sel"); selVisible = true;
            }
            if (GameInput.Pressed(K.Confirm) || GameInput.Pressed(K.Jump))
            {
                int i = selVisible ? visible.FindIndex(b => b.ClassListContains("sel")) : 0;
                if (i < 0) i = 0;
                Action act;
                if (btnAction.TryGetValue(visible[i], out act)) act();
            }
        }

        // in game sign bubble and controls hint
        public void Tick()
        {
            bool playing = game.state == GameState.Play;
            help.style.display = playing && showHelp ? DisplayStyle.Flex : DisplayStyle.None;

            // makes the nearest sign to the player displays the text box
            Sign near = null; float best = float.MaxValue;
            if (playing && !game.won && game.level != null)
                foreach (var sg in game.level.signs)
                {
                    var p = game.p;
                    float d = Mathf.Max(Mathf.Abs(p.x + p.w / 2 - (sg.x + 16)) / (Cfg.T * 6), Mathf.Abs(p.y + p.h - (sg.y + Cfg.T)) / (Cfg.T * 5));
                    if (d < best) { best = d; near = sg; }
                }
            float alpha = near == null ? 0 : Mathf.Clamp01((1.2f - best) * 2.5f);
            if (alpha <= 0) { sign.style.display = DisplayStyle.None; return; }
            sign.style.display = DisplayStyle.Flex;
            sign.text = near.text;
            sign.style.opacity = alpha;
            float W = root.resolvedStyle.width, bw = sign.resolvedStyle.width, bh = sign.resolvedStyle.height;
            if (float.IsNaN(bw)) bw = 0; if (float.IsNaN(bh)) bh = 0;
            var at = game.rig.ToGui(near.x + 16, near.y);
            sign.style.left = Mathf.Max(12, Mathf.Min(W - bw - 12, at.x - bw / 2));
            sign.style.top = Mathf.Max(80, at.y - bh - 18);
        }

        // settings
        void LoadSettings()
        {
            game.screenShake = PlayerPrefs.GetInt("shotgun.shake", 1) == 1;
            game.rig.zoomSetting = PlayerPrefs.GetString("shotgun.zoom", "auto");
            if (Array.IndexOf(Zooms, game.rig.zoomSetting) < 0) game.rig.zoomSetting = "auto";
            game.hud.showHud = PlayerPrefs.GetInt("shotgun.hud", 1) == 1;
            showHelp = PlayerPrefs.GetInt("shotgun.help", 1) == 1;
            game.hud.showArrows = PlayerPrefs.GetInt("shotgun.arrows", 1) == 1;
            game.hud.showMinimap = PlayerPrefs.GetInt("shotgun.minimap", 1) == 1;
        }
        void SaveSettings()
        {
            PlayerPrefs.SetInt("shotgun.shake", game.screenShake ? 1 : 0);
            PlayerPrefs.SetString("shotgun.zoom", game.rig.zoomSetting);
            PlayerPrefs.SetInt("shotgun.hud", game.hud.showHud ? 1 : 0);
            PlayerPrefs.SetInt("shotgun.help", showHelp ? 1 : 0);
            PlayerPrefs.SetInt("shotgun.arrows", game.hud.showArrows ? 1 : 0);
            PlayerPrefs.SetInt("shotgun.minimap", game.hud.showMinimap ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
