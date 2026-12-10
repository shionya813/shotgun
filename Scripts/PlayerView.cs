using UnityEngine;

namespace Shotgun
{
    public class PlayerView
    {
        readonly Transform root;
        readonly SpriteRenderer body, overlay, poison, gun, flash, sword;
        readonly Transform gunT, swordT, trailT;
        readonly Mesh trailMesh;
        readonly LineRenderer trailEdge;
        readonly Sprite[,,] frames = new Sprite[5, 9, 3];   // [tail][walk phase][flutter]
        readonly Sprite[] gunFrames = new Sprite[17];
        const int TrailSeg = 18;

        public PlayerView(Transform parent)
        {
            root = new GameObject("Hunter").transform;
            root.SetParent(parent, false);
            for (int t = 0; t < 5; t++) for (int w = 0; w < 9; w++) for (int f = 0; f < 3; f++)
                frames[t, w, f] = SpriteLib.Get($"hunter_t{t}_w{w}_f{f}");
            for (int i = 0; i < 17; i++) gunFrames[i] = SpriteLib.Get($"gun_{i:00}");

            body = SpriteLib.MakeRenderer("Body", root, frames[1, 0, 0], 10);
            overlay = SpriteLib.MakeRenderer("Overlay", body.transform, SpriteLib.Get("hunter_ghost"), 11);
            poison = SpriteLib.MakeRenderer("Poison", body.transform, SpriteLib.Get("hunter_ghost"), 11);
            gun = SpriteLib.MakeRenderer("Shotgun", root, gunFrames[16], 12);
            gunT = gun.transform;
            flash = SpriteLib.MakeRenderer("Flash", gunT, SpriteLib.Get("flash"), 13);
            flash.transform.localPosition = new Vector3(37f / Cfg.T, 2f / Cfg.T, 0);   // (37,-2) in gun space, y flipped

            sword = SpriteLib.MakeRenderer("Sabre", root, SpriteLib.Get("sword"), 13);
            swordT = sword.transform;

            var tgo = new GameObject("SwingTrail");
            tgo.transform.SetParent(root, false);
            trailT = tgo.transform;
            trailMesh = new Mesh { name = "swing trail" };
            trailMesh.MarkDynamic();
            tgo.AddComponent<MeshFilter>().sharedMesh = trailMesh;
            var mr = tgo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = SpriteLib.ShapeMat; mr.sortingOrder = 12;
            var ego = new GameObject("SwingEdge");
            ego.transform.SetParent(trailT, false);
            trailEdge = ego.AddComponent<LineRenderer>();
            trailEdge.sharedMaterial = SpriteLib.ShapeMat; trailEdge.useWorldSpace = false;
            trailEdge.widthMultiplier = 2f / Cfg.T; trailEdge.sortingOrder = 12; trailEdge.positionCount = TrailSeg + 1;
        }

        public void SetVisible(bool v) { root.gameObject.SetActive(v); }

        public void Sync(Player p, Vector2 mouse, float time)
        {
            float fx = p.CX, fy = p.y + p.h, shY = fy - Cfg.shoulder;

            //player's bodyframe
            float tail = Mathf.Clamp(p.vx * p.look / 90f + (p.grounded ? 0 : 2), -2, 6);
            int ti = Mathf.Clamp(Mathf.RoundToInt((tail + 2) / 2f), 0, 4);
            int wi = 0;
            if (p.walk != 0)
            {
                float ph = Mathf.Repeat(p.walk, Mathf.PI * 2);
                wi = 1 + (Mathf.RoundToInt(ph / (Mathf.PI / 4)) % 8);
            }
            int fi = Mathf.FloorToInt(time / 0.1163f) % 3;
            body.sprite = frames[ti, wi, fi];
            body.transform.position = Coord.ToWorld(fx, fy);
            body.transform.localScale = new Vector3(p.look, 1, 1);
            bool flicker = p.inv > 0 && Mathf.FloorToInt(p.inv * 16) % 2 == 1;   // flicker after a hit
            body.color = new Color(1, 1, 1, flicker ? .35f : 1f);

            //dashing (blue after images)
            overlay.enabled = p.dashT > 0;
            if (overlay.enabled) overlay.color = Coord.Hex("#9fd4ff", .5f);
            //when the player is poisoned
            poison.enabled = p.poisonT > 0;
            if (poison.enabled) poison.color = Coord.Hex("#7dff8a", .35f + .15f * Mathf.Sin(time * 1000f / 90f));

            bool swinging = p.swingT > 0; //player's gun responding to the mouse's direction
            gun.enabled = !swinging; flash.enabled = !swinging && p.flash > 0;
            sword.enabled = swinging;
            trailT.gameObject.SetActive(swinging);

            if (!swinging)
            {
                float a = Mathf.Atan2(mouse.y - shY, mouse.x - fx);
                gun.sprite = gunFrames[Mathf.Clamp(Mathf.RoundToInt(p.CycleT * 16), 0, 16)];
                gunT.position = Coord.ToWorld(fx, shY);
                gunT.rotation = Quaternion.Euler(0, 0, Coord.AngleDeg(a));
                gunT.localScale = new Vector3(1, Mathf.Cos(a) < 0 ? -1 : 1, 1);   // keep it upright when aiming left
            }
            else
            {
                float t = Mathf.Min(1, 1 - p.swingT / Cfg.swingTime);
                float a0 = p.BladeAngle(0), a = p.BladeAngle(t);
                swordT.position = Coord.ToWorld(fx, shY);
                swordT.rotation = Quaternion.Euler(0, 0, Coord.AngleDeg(a));
                swordT.localScale = new Vector3(1, Mathf.Cos(p.swingA) < 0 ? -1 : 1, 1);
                trailT.position = Coord.ToWorld(fx, shY);
                BuildTrail(a0, a, t);
            }
        }

        //sword swinging motion
        void BuildTrail(float a0, float a1, float t)
        {
            var verts = new Vector3[(TrailSeg + 1) * 2];
            var cols = new Color[verts.Length];
            var tris = new int[TrailSeg * 6];
            var fill = new Color(1f, 240f / 255f, 215f / 255f, 0.45f * (1 - t * 0.6f));
            float R = Cfg.swingReach / Cfg.T, r = 14f / Cfg.T, re = (Cfg.swingReach - 1) / Cfg.T;
            for (int i = 0; i <= TrailSeg; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)TrailSeg);
                float c = Mathf.Cos(a), s = -Mathf.Sin(a);   // game y down -> Unity y up
                verts[i * 2] = new Vector3(c * r, s * r, 0);
                verts[i * 2 + 1] = new Vector3(c * R, s * R, 0);
                cols[i * 2] = fill; cols[i * 2 + 1] = fill;
                trailEdge.SetPosition(i, new Vector3(c * re, s * re, 0));
                if (i < TrailSeg)
                {
                    int k = i * 6, v = i * 2;
                    tris[k] = v; tris[k + 1] = v + 1; tris[k + 2] = v + 2;
                    tris[k + 3] = v + 1; tris[k + 4] = v + 3; tris[k + 5] = v + 2;
                }
            }
            trailMesh.Clear();
            trailMesh.vertices = verts; trailMesh.colors = cols;
            trailMesh.triangles = tris;   //sprite shaders don't cull, so either sweep direction shows
            trailMesh.RecalculateBounds();
            var edge = new Color(1, 1, 1, 0.8f * (1 - t * 0.5f));
            trailEdge.startColor = edge; trailEdge.endColor = edge;
        }
    }
}
