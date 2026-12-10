// Particles, pellet tracers, dash afterimages and floating text, like `parts` and `shots` in the web game.
using System.Collections.Generic;
using UnityEngine;

namespace Shotgun
{
    public class Fx : MonoBehaviour
    {
        class Part
        {
            public float x, y, vx, vy, life, max, g, s, alphaMul = 1f;
            public Color c;
            public bool ghost, flip;
            public string text;
            public SpriteRenderer sr;
        }
        class Shot { public float x1, y1, x2, y2, life; public LineRenderer lr; }

        readonly List<Part> parts = new List<Part>();
        readonly List<Shot> shots = new List<Shot>();
        readonly Stack<SpriteRenderer> freeSr = new Stack<SpriteRenderer>();
        readonly Stack<LineRenderer> freeLr = new Stack<LineRenderer>();

        SpriteRenderer GetSr()
        {
            var sr = freeSr.Count > 0 ? freeSr.Pop() : SpriteLib.MakeRenderer("fx", transform, SpriteLib.Pixel, 20);
            sr.gameObject.SetActive(true);
            return sr;
        }
        void Release(SpriteRenderer sr) { if (sr == null) return; sr.gameObject.SetActive(false); freeSr.Push(sr); }

        // Square particle. g > 0: falls with gravity; otherwise drifts and slows down.
        public void Square(float x, float y, float vx, float vy, float life, Color c, float size, float g = 0f)
        {
            var q = new Part { x = x, y = y, vx = vx, vy = vy, life = life, max = life, c = c, s = size, g = g };
            q.sr = GetSr(); q.sr.sprite = SpriteLib.Pixel; q.sr.sortingOrder = 20;
            q.sr.transform.localScale = new Vector3(size, size, 1);
            parts.Add(q);
        }
        public void Spark(float x, float y, Color c) =>
            Square(x, y, (Random.value - .5f) * 300f, (Random.value - .5f) * 300f, .25f, c, 2f);

        // Dash afterimage: the hunter's silhouette, fading out where it was left
        public void Ghost(float footX, float footY, int face, Color c)
        {
            var q = new Part { x = footX, y = footY, life = .18f, max = .18f, c = c, ghost = true, flip = face < 0, alphaMul = .45f };
            q.sr = GetSr(); q.sr.sprite = SpriteLib.Get("hunter_ghost"); q.sr.sortingOrder = 9;
            q.sr.transform.localScale = new Vector3(face, 1, 1);
            parts.Add(q);
        }

        // Afterimage of any sprite (boss lunges), fading out over `life`
        public void SpriteGhost(Sprite s, float x, float y, int face, Color c, float life, float alphaMul)
        {
            var q = new Part { x = x, y = y, life = life, max = life, c = c, ghost = true, alphaMul = alphaMul };
            q.sr = GetSr(); q.sr.sprite = s; q.sr.sortingOrder = 4;
            q.sr.transform.localScale = new Vector3(face, 1, 1);
            parts.Add(q);
        }

        public void Text(string text, float x, float y, float vy, float life) =>
            parts.Add(new Part { text = text, x = x, y = y, vy = vy, life = life, max = life });

        public void Tracer(float x1, float y1, float x2, float y2)
        {
            LineRenderer lr;
            if (freeLr.Count > 0) lr = freeLr.Pop();
            else
            {
                var go = new GameObject("tracer"); go.transform.SetParent(transform, false);
                lr = go.AddComponent<LineRenderer>();
                lr.sharedMaterial = SpriteLib.ShapeMat; lr.positionCount = 2; lr.useWorldSpace = true;
                lr.widthMultiplier = 2f / Cfg.T; lr.sortingOrder = 19; lr.numCapVertices = 0;
            }
            lr.gameObject.SetActive(true);
            lr.SetPosition(0, Coord.ToWorld(x1, y1)); lr.SetPosition(1, Coord.ToWorld(x2, y2));
            shots.Add(new Shot { x1 = x1, y1 = y1, x2 = x2, y2 = y2, life = 0.09f, lr = lr });
        }

        public void Clear()
        {
            foreach (var q in parts) Release(q.sr);
            parts.Clear();
            foreach (var s in shots) { s.lr.gameObject.SetActive(false); freeLr.Push(s.lr); }
            shots.Clear();
        }

        public void Step(float dt)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i];
                s.life -= dt;
                if (s.life <= 0) { s.lr.gameObject.SetActive(false); freeLr.Push(s.lr); shots.RemoveAt(i); continue; }
                var c = new Color(1f, 220f / 255f, 140f / 255f, s.life / 0.09f);
                s.lr.startColor = c; s.lr.endColor = c;
            }
            float damp = Mathf.Pow(0.92f, dt * 60f);   // the web game slowed particles by 0.92 per frame at 60 fps
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                var q = parts[i];
                if (q.g > 0) q.vy += q.g * dt; else { q.vx *= damp; q.vy *= damp; }
                q.x += q.vx * dt; q.y += q.vy * dt;
                q.life -= dt;
                if (q.life <= 0) { Release(q.sr); parts.RemoveAt(i); continue; }
                if (q.sr != null)
                {
                    q.sr.transform.position = Coord.ToWorld(q.x, q.y, 0);
                    var c = q.c; c.a *= q.life / q.max * q.alphaMul; q.sr.color = c;
                }
            }
        }

        // Floating text is drawn by the HUD (screen space)
        public IEnumerable<(string text, float x, float y, float alpha)> Texts()
        {
            foreach (var q in parts) if (q.text != null) yield return (q.text, q.x, q.y, q.life / q.max);
        }
    }
}
