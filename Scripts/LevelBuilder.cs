// Turns a parsed Level into GameObjects: a Tilemap for the ground, sprites for spikes, signs,

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Shotgun
{
    public class LevelBuilder
    {
        GameObject root;
        SpriteRenderer flag;
        readonly System.Collections.Generic.List<SpriteRenderer> gate = new System.Collections.Generic.List<SpriteRenderer>();
        Sprite flagSprite, flagWonSprite, lanternOff, lanternOn;

        public void Build(Level L, Transform parent)
        {
            Clear();
            root = new GameObject("Level - " + L.Name);
            root.transform.SetParent(parent, false);
            flagSprite = SpriteLib.Get("flag"); flagWonSprite = SpriteLib.Get("flag_won");
            lanternOff = SpriteLib.Get("lantern_0"); lanternOn = SpriteLib.Get("lantern_1");

            // plain ground tiles and a version with a lighter top
            var grid = new GameObject("Grid").AddComponent<Grid>();
            grid.transform.SetParent(root.transform, false);
            grid.cellSize = Vector3.one;
            var tmGo = new GameObject("Ground");
            tmGo.transform.SetParent(grid.transform, false);
            var tm = tmGo.AddComponent<Tilemap>();
            var tr = tmGo.AddComponent<TilemapRenderer>();
            tr.sharedMaterial = SpriteLib.SpriteMat; tr.sortingOrder = 0;

            Color body = L.Col("tile"), top = L.Col("top");
            var plain = MakeTile(SpriteLib.MakeTile(body, top, false));
            var topped = MakeTile(SpriteLib.MakeTile(body, top, true));

            var cells = new List<Vector3Int>();
            var tiles = new List<TileBase>();
            var spikes = new GameObject("Spikes").transform; spikes.SetParent(root.transform, false);
            var spikeSprite = SpriteLib.Get("spikes");
            for (int ty = 0; ty < L.H; ty++)
                for (int tx = 0; tx < L.W; tx++)
                {
                    char c = L.Tile(tx, ty);
                    if (c == '#')
                    {
                        cells.Add(new Vector3Int(tx, -ty - 1, 0));
                        tiles.Add(L.Solid(tx, ty - 1) && ty > 0 ? plain : topped);
                    }
                    else if (c == '^')
                    {
                        var sr = SpriteLib.MakeRenderer("spike", spikes, spikeSprite, 1);
                        sr.transform.position = Coord.ToWorld(tx * Cfg.T, ty * Cfg.T);   // props pivot at the tile's top-left
                    }
                }
            tm.SetTiles(cells.ToArray(), tiles.ToArray());

            foreach (var s in L.signs)
            {
                var sr = SpriteLib.MakeRenderer("sign", root.transform, SpriteLib.Get("sign"), 1);
                sr.transform.position = Coord.ToWorld(s.x, s.y);
            }
            foreach (var c in L.checkpoints)
            {
                c.view = SpriteLib.MakeRenderer("lantern", root.transform, lanternOff, 1);
                c.view.transform.position = Coord.ToWorld(c.x, c.y);
            }
            flag = SpriteLib.MakeRenderer("flag", root.transform, flagSprite, 2);
            flag.transform.position = Coord.ToWorld(L.goal.x, L.goal.y);

            // boss's area iron gate (only visible when entered)
            gate.Clear();
            if (L.HasArena)
            {
                var gs = SpriteLib.GateTile;
                for (int r = L.src.arena.gateTop; r <= L.src.arena.gateBottom; r++)
                {
                    var sr = SpriteLib.MakeRenderer("gate", root.transform, gs, 1);
                    sr.transform.position = Coord.ToWorld(L.src.arena.gateCol * Cfg.T, r * Cfg.T);
                    sr.enabled = false;
                    gate.Add(sr);
                }
            }
        }

        public void SetGate(bool closed) { foreach (var g in gate) if (g != null) g.enabled = closed; }

        static Tile MakeTile(Sprite s)
        {
            var t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = s; t.colliderType = Tile.ColliderType.None;
            return t;
        }

        public void SetFlag(bool visible, bool won)
        {
            if (flag == null) return;
            flag.enabled = visible;
            flag.sprite = won ? flagWonSprite : flagSprite;
        }

        public void SyncCheckpoints(Level L)
        {
            foreach (var c in L.checkpoints) if (c.view != null) c.view.sprite = c.lit ? lanternOn : lanternOff;
        }

        public void Clear()
        {
            if (root != null) Object.Destroy(root);
            root = null; flag = null;
        }
    }
}
