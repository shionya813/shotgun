//loads the sprite sheet
using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using Unity.Scripting.LifecycleManagement;

namespace Shotgun
{
    [Serializable] public class FrameJson { public string name; public int x, y, w, h; public float px, py; }
    [Serializable] public class SheetJson { public float ppu; public int sheetW, sheetH; public FrameJson[] frames; }

    //caches are reset on entering the game
    [AutoStaticsCleanup]
    public static partial class SpriteLib
    {
        static Dictionary<string, Sprite> sprites;
        static Material spriteMat, shapeMat, dashMat;
        static Sprite pixel, pixelTL, circle, glow;
        public static Font font;
        public static bool Loaded => sprites != null && sprites.Count > 0;

        public static Material SpriteMat
        {
            get
            {
                if (spriteMat == null)
                {
                    var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (sh == null) sh = Shader.Find("Sprites/Default");
                    if (sh != null) spriteMat = new Material(sh) { name = "Shotgun Sprite Unlit" };
                    else
                    {
                    
                        var tmp = new GameObject("tmp").AddComponent<SpriteRenderer>();
                        spriteMat = new Material(tmp.sharedMaterial);
                        Object.Destroy(tmp.gameObject);
                    }
                }
                return spriteMat;
            }
        }
        
        public static Material ShapeMat
        {
            get
            {
                if (shapeMat == null)
                {
                    shapeMat = new Material(SpriteMat) { name = "Shotgun Shape Unlit" };
                    shapeMat.mainTexture = Texture2D.whiteTexture;
                }
                return shapeMat;
            }
        }

        //dashed lines
        public static Material DashMat
        {
            get
            {
                if (dashMat == null)
                {
                    var t = new Texture2D(14, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
                    for (int x = 0; x < 14; x++) t.SetPixel(x, 0, x < 8 ? Color.white : Color.clear);
                    t.Apply();
                    dashMat = new Material(SpriteMat) { name = "Shotgun Dashed Line" };
                    dashMat.mainTexture = t;
                    dashMat.mainTextureScale = new Vector2(Cfg.T / 14f, 1);   // the texture repeats once per world unit (32 game px)
                }
                return dashMat;
            }
        }

        public static void Load()
        {
            if (sprites != null) return;
            sprites = new Dictionary<string, Sprite>();
            font = Resources.Load<Font>("Fonts/Stratum2");
            LoadSheet("sheet");      // hunter, gun, sabre, props
            LoadSheet("monsters");   // stage 2 monsters (+ white hit-flash versions, suffix _w)
            LoadSheet("bosses");     // stage 3 bosses, skeletons, skulls, flasks, acid
        }

        static void LoadSheet(string name)
        {
            var tex = Resources.Load<Texture2D>("Sprites/" + name);
            var js = Resources.Load<TextAsset>("Sprites/" + name + "_frames");
            if (tex == null || js == null) { Debug.LogError($"Shotgun: Resources/Sprites/{name}.png or {name}_frames.json missing"); return; }
            var sheet = JsonUtility.FromJson<SheetJson>(js.text);
            float sx = sheet.sheetW > 0 ? (float)tex.width / sheet.sheetW : 1f;
            float sy = sheet.sheetH > 0 ? (float)tex.height / sheet.sheetH : 1f;
            foreach (var f in sheet.frames)
            {
                var r = new Rect(f.x * sx, f.y * sy, f.w * sx, f.h * sy);
                var s = Sprite.Create(tex, r, new Vector2(f.px, f.py), sheet.ppu * sx, 0, SpriteMeshType.FullRect);
                s.name = f.name;
                sprites[f.name] = s;
            }
        }

        public static Sprite Get(string name)
        {
            Load();
            Sprite s;
            if (sprites != null && sprites.TryGetValue(name, out s)) return s;
            Debug.LogWarning("Shotgun: missing sprite " + name);
            return Pixel;
        }

        public static Sprite Pixel
        {
            get
            {
                if (pixel == null)
                {
                    var t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                    t.SetPixel(0, 0, Color.white); t.Apply();
                    pixel = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), Cfg.T);
                }
                return pixel;
            }
        }

        //iron gate bars for the boss arena
        static Sprite gateTile;
        public static Sprite GateTile
        {
            get
            {
                if (gateTile == null)
                {
                    const int N = 32;
                    var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                    Color bg = Coord.Hex("#1d1f26"), bar = Coord.Hex("#5b606c");
                    for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                        {
                            int fromTop = N - 1 - y;
                            bool vbar = x >= 3 && (x - 3) % 8 < 3, hbar = fromTop >= 12 && fromTop < 15;
                            t.SetPixel(x, y, vbar || hbar ? bar : bg);
                        }
                    t.Apply();
                    gateTile = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0, 1), N);
                }
                return gateTile;
            }
        }

        public static Sprite PixelTopLeft
        {
            get
            {
                if (pixelTL == null) pixelTL = Sprite.Create(Pixel.texture, new Rect(0, 0, 1, 1), new Vector2(0, 1), Cfg.T);
                return pixelTL;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (circle == null) circle = Sprite.Create(Arc(0, 1, 1, 64), new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 64);
                return circle;
            }
        }
        //white radial glow fading to clear at the edge
        public static Sprite Glow
        {
            get
            {
                if (glow == null)
                {
                    const int N = 64;
                    var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                    for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                        {
                            float dx = (x + .5f) / N * 2 - 1, dy = (y + .5f) / N * 2 - 1, r = Mathf.Sqrt(dx * dx + dy * dy);
                            t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - (r - 4f / 26f) / (1 - 4f / 26f))));
                        }
                    t.Apply();
                    glow = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(.5f, .5f), N);
                }
                return glow;
            }
        }

        //solid tile with an optional lighter strip along its top edge
        public static Sprite MakeTile(Color body, Color top, bool withTop)
        {
            const int N = 32;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    px[y * N + x] = (withTop && y >= N - 4) ? top : body;   //row 0 is the bottom
            t.SetPixels(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
        }

        //vertical gradient for the sky (top colour a, bottom colour b)
        public static Sprite MakeGradient(Color a, Color b)
        {
            const int N = 64;
            var t = new Texture2D(1, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < N; y++) t.SetPixel(0, y, Color.Lerp(b, a, y / (N - 1f)));
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, 1, N), new Vector2(0.5f, 0.5f), 1);
        }

        public static SpriteRenderer MakeRenderer(string name, Transform parent, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite; sr.sortingOrder = order; sr.sharedMaterial = SpriteMat;
            return sr;
        }

        //hud
        static readonly Dictionary<string, Texture2D> guiTex = new Dictionary<string, Texture2D>();

        //Antialiased disc/ring/pie: inner radius ri, outer ro (fractions of half size),
        //filled clockwise from 12 o'clock up to `frac` of a full turn.
        public static Texture2D Arc(float ri, float ro, float frac, int size = 64)
        {
            frac = Mathf.Clamp01(Mathf.Round(frac * 48f) / 48f);
            string key = "arc" + ri + "_" + ro + "_" + frac + "_" + size;
            Texture2D t;
            if (guiTex.TryGetValue(key, out t) && t != null) return t;
            t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float h = size / 2f, aa = 1.2f / h;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - h) / h, dy = (y + 0.5f - h) / h;   // dy up
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((ro - r) / aa + 0.5f) * (ri > 0 ? Mathf.Clamp01((r - ri) / aa + 0.5f) : 1f);
                    if (frac < 1f)
                    {
                        float ang = Mathf.Atan2(dx, dy); if (ang < 0) ang += Mathf.PI * 2;   // clockwise from up
                        if (ang > frac * Mathf.PI * 2) a = 0;
                    }
                    px[y * size + x] = new Color(1, 1, 1, a);
                }
            t.SetPixels(px); t.Apply();
            guiTex[key] = t;
            return t;
        }

//heart ui
        public static Texture2D Heart()
        {
            Texture2D t;
            if (guiTex.TryGetValue("heart", out t) && t != null) return t;
            const int N = 64;
            t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    // classic implicit heart: (x²+y²-1)³ - x²y³ <= 0
                    float fx = (x + 0.5f - N / 2f) / (N * 0.4f), fy = (y + 0.5f - N * 0.45f) / (N * 0.4f);
                    float v = Mathf.Pow(fx * fx + fy * fy - 1, 3) - fx * fx * fy * fy * fy;
                    px[y * N + x] = new Color(1, 1, 1, Mathf.Clamp01(-v * 40f));
                }
            t.SetPixels(px); t.Apply();
            guiTex["heart"] = t;
            return t;
        }
    }
}
