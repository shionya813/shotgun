// The in-game HUD, drawn the way the web game drew it on its canvas: boost dots, hearts, dash stocks,
// level/time/deaths, floating words (CHECKPOINT), and the crosshair with its lever ring.
// Menus, the level-complete card and sign bubbles live in MenuUI (UI Toolkit).
using UnityEngine;

namespace Shotgun
{
    public class Hud : MonoBehaviour
    {
        public ShotgunGame game;
        public bool showHud = true;
        public bool showArrows = true;
        public bool showMinimap = true;

        GUIStyle label, small, popup, bang, bossName;
        Texture2D whiteTex, triTex, miniTex;
        string miniKey = "";

        static Color Off => Hex("#3a3f4b");
        static Color TextOn => Hex("#e8e6df");
        static Color TextOff => Hex("#6b7080");
        static Color Hex(string h, float a = 1) => Coord.Hex(h, a);

        void Styles()
        {
            if (label != null) return;
            var f = SpriteLib.font;
            whiteTex = Texture2D.whiteTexture;
            label = new GUIStyle(GUI.skin.label) { font = f, fontSize = 14, padding = new RectOffset(0, 0, 0, 0) };
            label.normal.textColor = TextOn;
            small = new GUIStyle(label) { fontSize = 13 };
            popup = new GUIStyle(label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            popup.normal.textColor = Hex("#ffd27a");
            bang = new GUIStyle(label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            bang.normal.textColor = Color.white;
            bossName = new GUIStyle(label) { fontSize = 18, alignment = TextAnchor.LowerCenter };
            bossName.normal.textColor = Hex("#f1e4c8");
            // arrow head pointing right, filling its rect
            const int N = 32;
            triTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float fx = (x + .5f) / N, fy = Mathf.Abs((y + .5f) / N - .5f) * 2;   // 0 at the centre line
                    float edge = (1 - fx) - fy;                                          // >0 inside the triangle
                    triTex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(edge * N * .5f + .5f)));
                }
            triTex.Apply();
        }

        void Disc(float cx, float cy, float r, Color c, float frac = 1f)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(cx - r, cy - r, r * 2, r * 2), SpriteLib.Arc(0, 1, frac));
        }
        void Ring(float cx, float cy, float r, float width, Color c, float frac = 1f)
        {
            float ro = r + width / 2;
            GUI.color = c;
            GUI.DrawTexture(new Rect(cx - ro, cy - ro, ro * 2, ro * 2), SpriteLib.Arc((r - width / 2) / ro, 1, frac));
        }
        void Bar(float x, float y, float w, float h, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(x, y, w, h), whiteTex); }
        // canvas-style text: x is the left edge, `baseline` the text baseline
        void Text(float x, float baseline, string s, GUIStyle st, Color c)
        {
            GUI.color = Color.white;
            var old = st.normal.textColor; st.normal.textColor = c;
            GUI.Label(new Rect(x, baseline - st.fontSize, 600, st.fontSize * 1.5f), s, st);
            st.normal.textColor = old;
        }

        void OnGUI()
        {
            if (game == null || game.level == null || game.state == GameState.Menu) return;
            Styles();
            float u = CameraRig.UiScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(u, u, 1));
            var p = game.p;
            DrawBossBar();
            if (showHud) DrawHud(p);
            if (showArrows) DrawIndicators(p);
            if (showMinimap) DrawMinimap(p);
            DrawPopups();
            if (game.state == GameState.Play) DrawCrosshair(p);
            GUI.color = Color.white;
        }

        void DrawHud(Player p)
        {
            // Boost dots: one per boost left, each sized by how strong it is
            int nB = Cfg.boostStrength.Length, usedB = nB - p.boosts;
            for (int i = 0; i < nB; i++)
                Disc(24 + i * 19, 29, 3 + 6 * Cfg.boostStrength[i], i >= usedB ? Hex("#e0503f") : Off);
            Text(24 + nB * 19 - 4, 34, "Boost", small, p.boosts > 0 ? TextOn : TextOff);
            // Hearts
            for (int i = 0; i < Cfg.playerHp; i++)
            {
                GUI.color = i < p.hp ? Hex("#e0503f") : Off;
                GUI.DrawTexture(new Rect(24 + i * 22 - 10, 58 - 10, 20, 18), SpriteLib.Heart());
            }
            // Dash stocks: full blue = ready; the next one fills in as it recharges
            float dX = 24 + nB * 19 + 50;
            for (int i = 0; i < Cfg.dashStocks; i++)
            {
                float x = dX + i * 20;
                Disc(x, 29, 7, Off);
                if (i < p.dashes) Disc(x, 29, 7, p.dashCool > 0 ? Hex("#3f7fb3") : Hex("#5fb8ff"));
                else if (i == p.dashes) Disc(x, 29, 7, Hex("#5fb8ff"), p.dashRegen / Cfg.dashRecharge);
            }
            Text(dX + Cfg.dashStocks * 20 - 4, 34, "Dash", small, p.dashes > 0 ? TextOn : TextOff);
            Text(dX + Cfg.dashStocks * 20 + 46, 35, $"{game.level.Name}   {game.time:0.00}s   deaths {game.deaths}", label, TextOn);
        }

        // Monsters you can't see get an arrow on the edge of the screen pointing at them, in their colour.
        // When one starts winding up an attack, its arrow turns red, grows, pulses and shows "!".
        const float IndRange = 950;   // world px: farther monsters get no arrow
        void DrawIndicators(Player p)
        {
            float W = Screen.width / CameraRig.UiScale, H = Screen.height / CameraRig.UiScale;
            float now = Time.time, pcx = p.CX, pcy = p.y + p.h / 2;
            float top = (showHud || showMinimap) ? 118 : 22, bot = H - (game.bossAwake ? 74 : 22), lft = 22, rgt = W - 22;
            float cx = W / 2, cy = H / 2;
            var hot = Hex("#ff4637");
            foreach (var e in game.monsters.enemies)
            {
                if (!e.alive || (e.boss && e.state == "sleep") || e.state == "rise") continue;
                float ex = e.CX, ey = e.CY, dist = Mathf.Sqrt((ex - pcx) * (ex - pcx) + (ey - pcy) * (ey - pcy));
                if (!e.boss && dist > IndRange) continue;
                var s = game.rig.ToGui(ex, ey);
                if (s.x > -8 && s.x < W + 8 && s.y > -8 && s.y < H + 8) continue;   // on screen: no arrow
                // where the line from the screen centre to the monster crosses the edge box
                float dx = s.x - cx, dy = s.y - cy;
                float kx = dx > 0 ? (rgt - cx) / dx : dx < 0 ? (lft - cx) / dx : float.PositiveInfinity;
                float ky = dy > 0 ? (bot - cy) / dy : dy < 0 ? (top - cy) / dy : float.PositiveInfinity;
                float k = Mathf.Min(kx, ky);
                float ax = cx + dx * k, ay = cy + dy * k, ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                bool warn = Monsters.WindingUp(e);
                float fade = e.boss ? 1 : Mathf.Max(0.35f, Mathf.Min(1, 1.25f - dist / IndRange));
                float alpha = warn ? 1 : fade * 0.85f;
                float pulse = warn ? 1 + 0.18f * Mathf.Sin(now * 22) : 1, r = (e.boss ? 13 : 10) * (warn ? 1.35f : 1) * pulse;
                var col = Monsters.ArrowColor(e.type);
                if (warn)
                {   // expanding warning ring
                    float ph = Mathf.Repeat(now * 2.5f, 1);
                    Ring(ax, ay, r + 4 + ph * 14, 2, new Color(1, 70 / 255f, 55 / 255f, 1 - ph));
                }
                // arrow tip points at the monster
                var m = GUI.matrix;
                var piv = new Vector3(ax, ay, 0);   // rotate about the marker centre (in scaled GUI space)
                GUI.matrix = m * Matrix4x4.TRS(piv, Quaternion.Euler(0, 0, ang), Vector3.one) * Matrix4x4.TRS(-piv, Quaternion.identity, Vector3.one);
                GUI.color = A(warn ? hot : col, alpha);
                GUI.DrawTexture(new Rect(ax + r - 1, ay - 6, 10, 12), triTex);
                GUI.matrix = m;
                Disc(ax, ay, r, A(warn ? hot : new Color(16 / 255f, 14 / 255f, 20 / 255f, .85f), alpha));
                Ring(ax, ay, r, 2, A(warn ? Hex("#ffd9d4") : col, alpha));
                if (warn)
                {
                    bang.fontSize = Mathf.RoundToInt(r * 1.3f);
                    GUI.color = Color.white;
                    GUI.Label(new Rect(ax - r, ay - r + 1, r * 2, r * 2), "!", bang);
                }
                else Disc(ax, ay, e.boss ? 5 : 3.5f, A(col, alpha));
            }
            GUI.color = Color.white;
        }
        static Color A(Color c, float a) { c.a *= a; return c; }

        // Boss health bar along the bottom, with the enrage mark at half
        void DrawBossBar()
        {
            if (!game.bossAwake) return;
            Enemy boss = null;
            foreach (var e in game.monsters.enemies) if (e.boss && e.alive) { boss = e; break; }
            if (boss == null) return;
            float W = Screen.width / CameraRig.UiScale, H = Screen.height / CameraRig.UiScale;
            float bw = Mathf.Min(460, W - 60), bx = (W - bw) / 2, by = H - 58;
            Bar(bx - 4, by - 4, bw + 8, 22, new Color(20 / 255f, 14 / 255f, 14 / 255f, .85f));
            Bar(bx, by, bw, 14, Hex("#3a1f1f"));
            Bar(bx, by, bw * Mathf.Max(0, boss.hp) / boss.maxHp, 14, boss.phase == 2 ? Hex("#ff3b30") : Hex("#c0392b"));
            Bar(bx + bw / 2 - 1, by, 2, 14, new Color(1, 1, 1, .25f));
            GUI.color = Color.white;
            GUI.Label(new Rect(0, by - 34, W, 26), boss.name, bossName);
        }

        // ---------- minimap ----------
        // The level's tiles painted once into a 1-pixel-per-tile texture (rebuilt when the level or the gate
        // changes), scrolled with you in the corner. The strip under it is the whole level.
        void BuildMini()
        {
            var L = game.level;
            string key = game.levelIdx + ":" + game.gateClosed + ":" + L.W;
            if (key == miniKey && miniTex != null) return;
            miniKey = key;
            if (miniTex != null) Destroy(miniTex);
            miniTex = new Texture2D(L.W, L.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Color top = L.Col("top"), inner = Hex("#5a6274"), spike = Hex("#b04a4a"), none = Color.clear;
            var px = new Color[L.W * L.H];
            for (int y = 0; y < L.H; y++)
                for (int x = 0; x < L.W; x++)
                {
                    char t = L.Tile(x, y);
                    px[(L.H - 1 - y) * L.W + x] = t == '#' ? (L.Solid(x, y - 1) ? inner : top) : t == '^' ? spike : none;
                }
            miniTex.SetPixels(px); miniTex.Apply();
        }

        void Frame(float x, float y, float w, float h, Color c)
        {
            Bar(x, y, w, 1, c); Bar(x, y + h - 1, w, 1, c); Bar(x, y, 1, h, c); Bar(x + w - 1, y, 1, h, c);
        }

        void DrawMinimap(Player p)
        {
            BuildMini();
            const float T = Cfg.T;
            var L = game.level;
            float Wd = Screen.width / CameraRig.UiScale;
            float s = Wd < 760 ? 2 : 3;                                   // pixels per tile
            float pw = Mathf.Min(270, Mathf.Max(150, Wd * 0.26f));
            float wT = Mathf.Min(L.W, Mathf.Floor(pw / s)), ph = L.H * s;
            float px = Wd - pw - 14, py = Wd < 760 ? 78 : 14;
            float ptx = p.CX / T, pty = (p.y + p.h / 2) / T;
            float x0 = Mathf.Max(0, Mathf.Min(L.W - wT, ptx - wT / 2));
            System.Func<float, float> X = tx => (tx - x0) * s;
            System.Func<float, float> Y = ty => ty * s;
            System.Func<float, bool> inView = tx => tx >= x0 && tx <= x0 + wT;
            // panel
            Bar(px - 4, py - 4, pw + 8, ph + 22, new Color(10 / 255f, 10 / 255f, 16 / 255f, .7f));
            Frame(px - 5, py - 5, pw + 10, ph + 24, new Color(201 / 255f, 161 / 255f, 74 / 255f, .6f));
            GUI.BeginGroup(new Rect(px, py, pw, ph));   // clips everything inside to the map
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, wT * s, ph), miniTex, new Rect(x0 / L.W, 0, wT / L.W, 1));
            // what's on screen right now
            var rig = game.rig;
            Frame(X(rig.camX / T), Y(rig.camY / T), rig.ViewW / T * s, rig.ViewH / T * s, new Color(1, 1, 1, .25f));
            // checkpoints, goal
            foreach (var c in L.checkpoints)
                if (inView(c.x / T)) Bar(X(c.x / T + .3f), Y(c.y / T), s + 1, s * 1.5f, c.lit ? Hex("#ffd27a") : Hex("#6b6f7c"));
            if (game.goalOn && inView(L.goal.x / T)) Bar(X(L.goal.x / T + .2f), Y(L.goal.y / T - .5f), s + 2, s * 2, Hex("#7be0a8"));
            // monsters
            foreach (var e in game.monsters.enemies)
            {
                if (!e.alive) continue;
                float ex = e.CX / T, ey = e.CY / T;
                if (!inView(ex)) continue;
                Disc(X(ex), Y(ey), e.boss ? s * 1.6f : s * 0.75f, Monsters.ArrowColor(e.type));
            }
            // the hunter: white dot with a pulsing ring
            float pulse = Mathf.Repeat(Time.time / 0.6f, 1);
            Ring(X(ptx), Y(pty), s + pulse * s * 3, 1.5f, new Color(1, 1, 1, 1 - pulse));
            Disc(X(ptx), Y(pty), s * 0.9f + 1, Color.white);
            GUI.EndGroup();
            // whole-level progress strip
            float sy = py + ph + 8, k = pw / L.W;
            Bar(px, sy, pw, 4, new Color(1, 1, 1, .12f));
            Bar(px + x0 * k, sy - 1, wT * k, 6, new Color(1, 1, 1, .3f));   // the slice shown above
            if (L.HasArena) { var A = L.src.arena; Bar(px + A.left * k, sy, (A.right - A.left + 1) * k, 4, new Color(1, 80 / 255f, 60 / 255f, .55f)); }
            foreach (var c in L.checkpoints) Bar(px + (c.x / T) * k - 1, sy - 2, 2, 8, c.lit ? Hex("#ffd27a") : Hex("#6b6f7c"));
            if (game.goalOn) Bar(px + (L.goal.x / T) * k - 1.5f, sy - 3, 3, 10, Hex("#7be0a8"));
            Disc(px + ptx * k, sy + 2, 3.5f, Color.white);
            GUI.color = Color.white;
        }

        // Floating words (CHECKPOINT, LEVELS UNLOCKED), drawn at their spot in the world
        void DrawPopups()
        {
            foreach (var t in game.fx.Texts())
            {
                var g = game.rig.ToGui(t.x, t.y);
                popup.fontSize = Mathf.Max(8, Mathf.RoundToInt(11 * game.rig.zoom));
                GUI.color = new Color(1, 1, 1, t.alpha);
                GUI.Label(new Rect(g.x - 200, g.y - popup.fontSize, 400, popup.fontSize * 1.4f), t.text, popup);
            }
            GUI.color = Color.white;
        }

        // While the lever is cycling the crosshair dims and a ring fills back up
        void DrawCrosshair(Player p)
        {
            var ms = GameInput.MousePos;
            float u = CameraRig.UiScale, mx = ms.x / u, my = (Screen.height - ms.y) / u;
            bool ready = p.cool <= 0;
            var gold = Hex("#ffd27a");
            if (!ready) Ring(mx, my, 17, 3, gold, p.CycleT);
            var c = ready ? gold : Hex("#ffd27a", .35f);
            Ring(mx, my, 8, 2, c);
            Bar(mx - 13, my - 1, 9, 2, c); Bar(mx + 4, my - 1, 9, 2, c);
            Bar(mx - 1, my - 13, 2, 9, c); Bar(mx - 1, my + 4, 2, 9, c);
        }
    }
}
