// Level maps exported from the browser version (Resources/Levels/levels.json).
// Map characters: '#' solid, '^' spikes, 'P' start, 'G' goal, 'C' checkpoint, '1'-'9' sign,
// monsters: S spitter, M ghoul, F bat, L watcher eye, R revenant, B Grave Stalker, K Evil Bird, N Necromancer.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shotgun
{
    [Serializable] public class PaletteJson { public string bg0, bg1, tile, top; }
    [Serializable] public class ArenaJson { public int left, right, floorRow, gateCol, gateTop, gateBottom; }
    [Serializable] public class SignJson { public string key, text; }
    [Serializable]
    public class LevelJson
    {
        public string name, levelMusic, bossMusic;
        public PaletteJson palette;
        public bool hasArena;
        public ArenaJson arena;
        public SignJson[] signs;
        public string[] rows;
    }
    [Serializable] public class LevelFile { public LevelJson[] levels; }

    public struct Spawn { public char type; public int tx, ty; }
    public class Checkpoint { public float x, y; public bool lit; public SpriteRenderer view; }
    public class Sign { public float x, y; public string text; }

    // One parsed level, the same way parseLevel() did it in the web game.
    public class Level
    {
        public readonly LevelJson src;
        public readonly int W, H;
        readonly char[,] map;
        public Vector2 levelStart, goal;
        public readonly List<Spawn> spawns = new List<Spawn>();
        public readonly List<Sign> signs = new List<Sign>();
        public readonly List<Checkpoint> checkpoints = new List<Checkpoint>();

        public string Name => src.name;
        public bool HasArena => src.hasArena;

        public Level(LevelJson L)
        {
            src = L;
            H = L.rows.Length;
            W = 0; foreach (var r in L.rows) W = Mathf.Max(W, r.Length);
            map = new char[W, H];
            var signText = new Dictionary<char, string>();
            if (L.signs != null) foreach (var s in L.signs) if (!string.IsNullOrEmpty(s.key)) signText[s.key[0]] = s.text;

            const float T = Cfg.T;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    char c = x < L.rows[y].Length ? L.rows[y][x] : '.';
                    map[x, y] = c;
                    if (c == '#' || c == '^' || c == '.') continue;
                    if (c == 'P') levelStart = new Vector2(x * T + 6, y * T + 4);
                    else if (c == 'G') goal = new Vector2(x * T, y * T);
                    else if ("SMBFLKRN".IndexOf(c) >= 0) spawns.Add(new Spawn { type = c, tx = x, ty = y });
                    else if (c == 'C') checkpoints.Add(new Checkpoint { x = x * T, y = y * T });
                    else if (signText.ContainsKey(c)) signs.Add(new Sign { x = x * T, y = y * T, text = signText[c] });
                    map[x, y] = '.';
                }
            // A boss level's flag sits in the middle of the arena (it only appears once the boss is dead)
            if (L.hasArena && L.arena != null)
                goal = new Vector2(Mathf.Floor((L.arena.left + L.arena.right) / 2f) * T, (L.arena.floorRow - 1) * T);
        }

        // Outside the map sideways counts as wall; above/below counts as air (same as the web game)
        public char Tile(int tx, int ty)
        {
            if (tx < 0 || tx >= W) return '#';
            if (ty < 0 || ty >= H) return '.';
            return map[tx, ty];
        }
        public bool Solid(int tx, int ty) => Tile(tx, ty) == '#';
        public void SetTile(int tx, int ty, char c) { if (tx >= 0 && tx < W && ty >= 0 && ty < H) map[tx, ty] = c; }
        public bool SolidAt(float px, float py) => Solid(Mathf.FloorToInt(px / Cfg.T), Mathf.FloorToInt(py / Cfg.T));

        public Color Col(string which)
        {
            var p = src.palette;
            string h = which == "bg0" ? p.bg0 : which == "bg1" ? p.bg1 : which == "tile" ? p.tile : p.top;
            return Coord.Hex(h);
        }

        public static LevelFile LoadAll()
        {
            var ta = Resources.Load<TextAsset>("Levels/levels");
            if (ta == null) { Debug.LogError("Shotgun: Resources/Levels/levels.json not found"); return new LevelFile { levels = new LevelJson[0] }; }
            return JsonUtility.FromJson<LevelFile>(ta.text);
        }
    }
}
