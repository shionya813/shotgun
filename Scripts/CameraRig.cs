using UnityEngine;

namespace Shotgun
{
    public class CameraRig
    {
        public readonly Camera cam;
        public float camX, camY;                // top-left of the view, game px (like `cam` in the web game)
        public float zoom = 1, baseZoom = 1;    // screen px per game px (at 1080p-equivalent scale)
        public string zoomSetting = "auto";     // "auto", "1", "1.5", "2"
        readonly SpriteRenderer sky;

        public CameraRig()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.rotation = Quaternion.identity;
            sky = SpriteLib.MakeRenderer("Sky", cam.transform, SpriteLib.Pixel, -100);
            sky.transform.localPosition = new Vector3(0, 0, 10);
        }

        // hud scaling
        public static float UiScale => Mathf.Max(0.01f, Screen.height / 900f);
        public float ViewW => Screen.width / (zoom * UiScale);
        public float ViewH => Screen.height / (zoom * UiScale);

        public void UpdateBaseZoom()
        {
            float h = Screen.height / UiScale;
            float z;
            baseZoom = zoomSetting == "auto" ? Mathf.Max(1.3f, Mathf.Min(2.2f, h / 420f))
                     : (float.TryParse(zoomSetting, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out z) ? z : 1f);
        }

        public void SetSky(Color top, Color bottom)
        {
            sky.sprite = SpriteLib.MakeGradient(top, bottom);
            cam.backgroundColor = bottom;
        }

        public void SnapTo(float px, float py)
        {
            UpdateBaseZoom(); zoom = baseZoom;
            camX = px - ViewW / 2; camY = py - ViewH / 2;
        }

        // arena camera zoom when entering boss fights
        public void Follow(Player p, Level L, float dt, ArenaJson fightArena, float shake, bool shakeOn)
        {
            const float T = Cfg.T;
            UpdateBaseZoom();
            float zt = baseZoom;
            if (fightArena != null)
                zt = Mathf.Min(baseZoom, Screen.width / UiScale / ((fightArena.right - fightArena.left + 3) * T), Screen.height / UiScale / (15 * T));
            zoom += (zt - zoom) * Mathf.Min(1, 3 * dt);
            float vw = ViewW, vh = ViewH;
            float tx = p.x + p.w / 2 - vw / 2 + p.vx * 0.15f, ty = p.y + p.h / 2 - vh / 2;
            if (fightArena != null) { tx = (fightArena.left + fightArena.right + 1) / 2f * T - vw / 2; ty = fightArena.floorRow * T - vh * 0.8f; }
            camX += (tx - camX) * Mathf.Min(1, 6 * dt);
            camY += (ty - camY) * Mathf.Min(1, 6 * dt);
            camX = L.W * T < vw ? (L.W * T - vw) / 2 : Mathf.Max(0, Mathf.Min(camX, L.W * T - vw));
            camY = L.H * T < vh ? (L.H * T - vh) / 2 : Mathf.Max(-200, Mathf.Min(camY, L.H * T - vh));
            Apply(shakeOn ? shake : 0);
        }

        public void Apply(float shake = 0)
        {
            float vw = ViewW, vh = ViewH;
            float sx = (Random.value - .5f) * shake, sy = (Random.value - .5f) * shake;
            var c = Coord.ToWorld(camX + vw / 2 + sx, camY + vh / 2 + sy, -10);
            cam.transform.position = c;
            cam.orthographicSize = vh / Cfg.T / 2f;
            //gradient sprite
            sky.transform.localScale = new Vector3(vw / Cfg.T * 1.1f, vh / Cfg.T * 1.1f / 64f, 1);
        }

        // game px -> GUI px (OnGUI space, origin top-left, already divided by UiScale)
        public Vector2 ToGui(float x, float y) => new Vector2((x - camX) * zoom, (y - camY) * zoom);
        // screen (Input System, origin bottom-left, physical px) -> game px
        public Vector2 ScreenToGame(Vector2 s)
        {
            float u = UiScale;
            return new Vector2(s.x / u / zoom + camX, (Screen.height - s.y) / u / zoom + camY);
        }
    }
}
