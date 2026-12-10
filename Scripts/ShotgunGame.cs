using UnityEngine;

namespace Shotgun
{
    public enum GameState { Menu, Play, Done }

    [DefaultExecutionOrder(-100)]
    public class ShotgunGame : MonoBehaviour
    {
        [Tooltip("Skip the main menu and drop straight into Start Level (handy while testing)")]
        public bool skipMenu = false;
        [Tooltip("Level used by Skip Menu: 0 Tutorial, 1-3 the levels")]
        public int startLevel = 0;
        public bool screenShake = true;

        [System.NonSerialized] public LevelFile levels;
        [System.NonSerialized] public Level level;
        [HideInInspector] public int levelIdx;
        [System.NonSerialized] public Player p;
        [HideInInspector] public Fx fx;
        [HideInInspector] public Sfx sfx;
        [System.NonSerialized] public CameraRig rig;
        [HideInInspector] public AudioSource shotgunSnd;

        public GameState state = GameState.Menu;
        public bool started;             //a run is in progress
        public bool won;
        public float time;
        public int deaths;
        public Vector2 start;            //marks respawn point on the checkpoint
        public bool goalOn = true;
        public bool bossAwake;           //a boss fight is on (changes the camera)
        public bool gateClosed;
        public bool bossIntroPlayed;     //audio that plays when you enter evil bird boss fight
        public float freeze;             //frame freeze after parry
        [System.NonSerialized] public Progress prog;

        PlayerView view;
        LevelBuilder builder;
        [System.NonSerialized] public Hud hud;
        [System.NonSerialized] public MenuUI menu;
        [System.NonSerialized] public Monsters monsters;
        float wonTimer = -1;

        void Awake()
        {
            Application.targetFrameRate = Mathf.Max(60, (int)Screen.currentResolution.refreshRateRatio.value);
            SpriteLib.Load();
            levels = Level.LoadAll();
            prog = Progress.Load();

            fx = new GameObject("Fx").AddComponent<Fx>(); fx.transform.SetParent(transform, false);
            sfx = new GameObject("Audio").AddComponent<Sfx>(); sfx.transform.SetParent(transform, false);
            rig = new CameraRig();
            p = new Player(this);
            sfx.listener = () => new Vector2(p.CX, p.y + p.h / 2);
            view = new PlayerView(transform);
            monsters = new Monsters(this, transform);
            builder = new LevelBuilder();
            hud = gameObject.AddComponent<Hud>();
            hud.game = this;
            menu = gameObject.AddComponent<MenuUI>();
            menu.game = this;
            menu.Build();
        }

        void Start()
        {
            if (levels == null || levels.levels == null || levels.levels.Length == 0 || !SpriteLib.Loaded)
            {
                Debug.LogError("Shotgun: the game files are missing. Make sure Assets/ShotgunPort/Resources exists " +
                               "(Levels, Sprites, Audio, Fonts) - re-import the full ShotgunPort folder from the stage 1 zip.");
                enabled = false; hud.enabled = false; menu.enabled = false;
                return;
            }
            int first = skipMenu ? Mathf.Clamp(startLevel, 0, levels.levels.Length - 1) : Mathf.Min(1, levels.levels.Length - 1);
            LoadLevel(first);
            if (skipMenu) StartPlay(); else OpenMenu();
        }

        public Vector2 MouseGame => rig.ScreenToGame(GameInput.MousePos);

        //flow of the level
        public void LoadLevel(int i)
        {
            if (levels.levels.Length == 0) return;
            levelIdx = i;
            bossIntroPlayed = false; gateClosed = false; bossAwake = false;
            level = new Level(levels.levels[i]);
            builder.Build(level, transform);
            rig.SetSky(level.Col("bg0"), level.Col("bg1"));
            sfx.Preload(level.src.levelMusic); sfx.Preload(level.src.bossMusic);
            fx.Clear();
            Respawn(true);
            rig.SnapTo(p.x, p.y);
            LevelMusic(false);
        }

        public void LevelMusic(bool keepPlace)
        {
            var k = level.src.levelMusic;
            if (!string.IsNullOrEmpty(k)) sfx.PlayMusic(k, keepPlace); else sfx.StopMusic();
        }

        public void Respawn(bool full)
        {
            if (full)
            {
                bossIntroPlayed = false;
                start = level.levelStart;
                foreach (var c in level.checkpoints) c.lit = false;
                goalOn = !level.HasArena;   //level flag (drops when the boss is dead)
                monsters.Reset();
                SetGate(false);
            }
            else monsters.OnDeathRespawn();   //dying in boss area will it start over
            if (bossAwake) LevelMusic(true);   //dying mid fight during boss will resume the stage music
            bossAwake = false;
            p.Reset(start);
            if (full) { deaths = 0; time = 0; won = false; wonTimer = -1; }
            builder.SyncCheckpoints(level);
            builder.SetFlag(goalOn, won);
        }

        void FinishDeath()
        {
            p.dying = false;
            sfx.Play("death");
            for (int i = 0; i < 24; i++) fx.Spark(p.CX, p.y + p.h / 2, Coord.Hex("#ff6b5e"));
            p.shake = 14; deaths++;
            Respawn(false);
        }

        public void StartPlay()
        {
            state = GameState.Play; started = true;
            menu.CloseAll();
            sfx.PlayMode();
            Cursor.visible = false;
        }
        public void OpenMenu()
        {
            state = GameState.Menu;
            sfx.MenuMode();
            Cursor.visible = true;
            menu.OpenMenu();
        }
        void ShowDone()
        {
            state = GameState.Done;
            Cursor.visible = true;
            menu.ShowDone(prog.RecordTime(levelIdx, time));
        }
        public bool LevelUnlocked(int i) => i == 0 || prog.tutorialDone;

        //frame loop
        void Update()
        {
            if (level == null) return;
            float dt = Mathf.Min(1f / 30f, Time.deltaTime);
            if (state != GameState.Play)
            {
                menu.Keys();
                menu.Tick();
                rig.Apply();
                return;
            }

            //key presses will react immediately
            if (GameInput.Pressed(K.Menu)) { OpenMenu(); return; }
            if (GameInput.Pressed(K.Restart)) Respawn(true);
            if (GameInput.Pressed(K.Minimap)) { hud.showMinimap = !hud.showMinimap; PlayerPrefs.SetInt("shotgun.minimap", hud.showMinimap ? 1 : 0); }
            var mouse = MouseGame;
            if (GameInput.Pressed(K.Dash)) p.Dash();
            if (GameInput.Pressed(K.Sword)) p.Swing(mouse);
            if (GameInput.ShootPressed) p.Shoot(mouse);
            bool jump = GameInput.Pressed(K.Jump);

            if (freeze > 0) freeze -= dt;
            else
            {
                if (!won) time += dt;
                p.Step(dt, jump, mouse);
                StepWorld(dt);
                if (p.dying) FinishDeath();
            }
            fx.Step(dt);
            rig.Follow(p, level, dt, bossAwake && level.HasArena ? level.src.arena : null, p.shake, screenShake);
            view.Sync(p, MouseGame, Time.time);
            monsters.Sync();

            menu.Tick();
            if (wonTimer >= 0 && (wonTimer -= dt) < 0) ShowDone();   // let the flag sparkle first
        }

        //checkpoints and goal
        void StepWorld(float dt)
        {
            const float T = Cfg.T;
            foreach (var c in level.checkpoints)
            {
                //tall trigger (being above the checkpoint will still make it count)
                if (!c.lit && p.x + p.w > c.x && p.x < c.x + T && p.y + p.h > c.y - T * 8 && p.y < c.y + T)
                {
                    foreach (var o in level.checkpoints) o.lit = false;
                    c.lit = true; start = new Vector2(c.x + 6, c.y + 4);
                    for (int i = 0; i < 16; i++) fx.Spark(c.x + 16, c.y - 4, Coord.Hex("#ffd27a"));
                    fx.Text("CHECKPOINT", c.x + 16, c.y - 22, -40, .9f);
                    builder.SyncCheckpoints(level);
                }
            }
            var g = level.goal;
            if (!won && goalOn && p.x + p.w > g.x + 8 && p.x < g.x + T - 8 && p.y + p.h > g.y && p.y < g.y + T)
            {
                won = true;
                for (int i = 0; i < 40; i++) fx.Spark(g.x + 16, g.y + 10, Coord.Hex(i % 2 == 1 ? "#7be0a8" : "#ffd27a"));
                builder.SetFlag(true, true);
                wonTimer = 0.75f;
                if (levelIdx == 0 && !prog.tutorialDone)
                {
                    prog.tutorialDone = true; prog.Save();
                    fx.Text("LEVELS UNLOCKED", g.x + 16, g.y - 30, -30, 2);
                }
            }
        }

        //boss area gate (if the player enters the gate will spawn to prevent them from exiting, the gate will reopen when the player is dead)
        public void SetGate(bool closed)
        {
            if (level == null || !level.HasArena) return;
            var A = level.src.arena;
            for (int r = A.gateTop; r <= A.gateBottom; r++) level.SetTile(A.gateCol, r, closed ? '#' : '.');
            gateClosed = closed;
            builder.SetGate(closed);
        }
        public void ShowFlag() => builder.SetFlag(goalOn, won);

        //hooks the player calls into the monsters
        public bool PelletHits(float px, float py, float dirX) => monsters.PelletHits(px, py, dirX);
        public void SwingHits(Player pl) => monsters.SwingHits();
        public void OnSwingStart() => monsters.OnSwingStart();
        public void OnShoot() => monsters.OnShoot();
        public void StepMonsters(float dt) => monsters.Step(dt);
    }

    //saved progress
    [System.Serializable]
    public class Progress
    {
        public bool tutorialDone;
        public float[] best = new float[0];

        public static Progress Load()
        {
            var s = PlayerPrefs.GetString("shotgun-progress", "");
            Progress pr = null;
            if (!string.IsNullOrEmpty(s)) { try { pr = JsonUtility.FromJson<Progress>(s); } catch { } }
            return pr ?? new Progress();
        }
        public void Save() { PlayerPrefs.SetString("shotgun-progress", JsonUtility.ToJson(this)); PlayerPrefs.Save(); }

        //returns to previous best time cleared
        public float RecordTime(int level, float t)
        {
            if (best.Length <= level) System.Array.Resize(ref best, level + 1);
            float prev = best[level];
            if (prev <= 0 || t < prev) { best[level] = Mathf.Round(t * 100) / 100f; Save(); }
            return prev;
        }
    }
}
