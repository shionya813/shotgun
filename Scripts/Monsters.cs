using System.Collections.Generic;
using UnityEngine;

namespace Shotgun
{
    public static class EN
    {
        public const float spitterHp = 4, spitRange = 500, spitCharge = 0.45f, spitCooldown = 1.0f, spitSpeed = 390;
        public const float flyerHp = 3, flyerRange = 470, flyerShotCharge = 0.4f, flyerShotSpeed = 400, flyerSpread = 0.6f,
            flyerDiveTele = 0.5f, flyerDiveSpeed = 580, flyerDiveTime = 0.75f, flyerCooldown = 1.2f;
        public const int flyerShots = 4;
        public const float eyeHp = 6, eyeRange = 560, eyeCharge = 1.25f, eyeLock = 0.3f, eyeBeam = 0.35f, eyeCooldown = 2.0f, eyeBeamWidth = 10;
        public const float revHp = 8, revWalk = 70, revChase = 150, revReach = 46, revWindup = 0.42f, revStrike = 0.2f, revRecover = 0.45f,
            revDodgeSpeed = 430, revDodgeTime = 0.3f, revDodgeRange = 400, revStun = 2.2f, revTrapEvery = 3.2f, trapArm = 0.6f, trapRoot = 0.7f;
        public const int revMaxTraps = 3;
        public const float ghoulHp = 5, ghoulWalk = 60, ghoulChase = 165, ghoulReach = 36, ghoulWindup = 0.28f, ghoulSwipe = 0.15f, ghoulRecover = 0.32f;
        public const float parrySpeed = 1.7f;   // makes the parried projectiles increases it's speed
        public const int parryDamage = 4;       // makes the parried projectiles deal damage to the monster
        // skeleton minions (summoned by necromancer on boss level 3)
        public const float runnerHp = 3, runnerSpeed = 155, runnerJump = 820, runnerReach = 26, runnerWindup = 0.25f;
        public const float archerHp = 2, archerShootEvery = 1.8f, archerDraw = 0.5f, archerShotSpeed = 360;
    }

    // in game px of the platform's surfaces
    public class Plat { public float l, r, top; }
    public class ClimbSpot { public float x, score; public Plat pl; }

    public class Enemy
    {
        public char type;
        public float x, y, w, h, hp, flash, t, vx, vy, walk;
        public bool alive = true, hitDone, boss;
        public string state = "idle";
        public int face = -1, dir = -1;
        public float platL, platR, top;                    // ghoul / revenant platform
        public float homeX, homeY, flap, seed, tx, ty;     // bat
        public float look = Mathf.PI, aim = Mathf.PI, len; // eye
        public float trapT; public int traps;              // revenant
        // bosses
        public string name = "", last = "";
        public float maxHp, floor; public int phase = 1, combo, volley, chain, rings, left;
        public float runTo, dropT, goalX, fade = 1, bob, campT;
        public List<float> runes = new List<float>();
        public Plat plat;
        // skeleton minions
        public bool summon, grounded, bumped;
        public ClimbSpot climb; public float climbT, shootT; public Plat airPl;
        public AudioSource snd;
        public EnemyView view;
        public float CX => x + w / 2;
        public float CY => y + h / 2;
    }

    public class Bullet
    {
        public float x, y, vx, vy, life;
        public bool player, boss;
        public string kind = "";
        public SpriteRenderer outer, inner;
    }

    public class Trap // placed by revenants (green transparent enemy) in level 3 and evil bird boss (level 2 boss)
    {
        public float x, y, arm, t;
        public Enemy owner;
        public string state = "armed";
        public SpriteRenderer view;
    }

    public partial class Monsters
    {
        readonly ShotgunGame g;
        public readonly List<Enemy> enemies = new List<Enemy>();
        public readonly List<Bullet> bullets = new List<Bullet>();
        public readonly List<Trap> traps = new List<Trap>();
        readonly HashSet<Enemy> swingHit = new HashSet<Enemy>();
        readonly Transform root;

        Player P => g.p;
        Level L => g.level;

        public Monsters(ShotgunGame game, Transform parent)
        {
            g = game;
            root = new GameObject("Monsters").transform;
            root.SetParent(parent, false);
        }

        static float Approach(float v, float t, float a) => Coord.Approach(v, t, a);
        static float AngDiff(float a, float b) => Mathf.Abs(Mathf.Atan2(Mathf.Sin(a - b), Mathf.Cos(a - b)));
        static float Sign(float v) => v > 0 ? 1 : v < 0 ? -1 : 0;   // Math.sign (0 stays 0)
        static float Hypot(float x, float y) => Mathf.Sqrt(x * x + y * y);
        static Color Hex(string h, float a = 1) => Coord.Hex(h, a);
        float Now => Time.time;

        // monster spawning
        public void Reset()
        {
            foreach (var e in enemies) { if (e.snd != null) e.snd.Stop(); e.view?.Destroy(); }
            enemies.Clear();
            ClearShots();
            foreach (var sp in L.spawns)
            {
                var e = Make(sp);
                if (e == null) continue;
                e.view = new EnemyView(e, root);
                enemies.Add(e);
            }
        }

        // dying keeps the monsters as they are
        public void ClearShots()
        {
            foreach (var b in bullets) DestroyBullet(b); // destroys bullets upon player's death
            bullets.Clear();
            foreach (var tr in traps) if (tr.view != null) Object.Destroy(tr.view.gameObject);
            traps.Clear(); //destroys traps when the player is dead
            foreach (var e in enemies) if (e.type == 'R') e.traps = 0;
            ClearHazards();
        }

        Enemy Make(Spawn sp)
        {
            const float T = Cfg.T;
            if (sp.type == 'B' || sp.type == 'K' || sp.type == 'N') return MakeBoss(sp);
            if (sp.type == 'F')
                return new Enemy { type = 'F', x = sp.tx * T + 5, y = sp.ty * T + 8, w = 22, h = 16, hp = EN.flyerHp,
                    homeX = sp.tx * T + 16, homeY = sp.ty * T + 16, state = "hover", t = 0.5f + Random.value, face = -1,
                    flap = Random.value * 6, seed = Random.value * 6 };
            float top = (sp.ty + 1) * T;   //the platform the monsters stand on
            if (sp.type == 'L')
                return new Enemy { type = 'L', x = sp.tx * T + 3, y = top - 30, w = 26, h = 30, hp = EN.eyeHp,
                    state = "idle", t = 0.6f + Random.value * 0.6f, look = Mathf.PI, aim = Mathf.PI };
            if (sp.type == 'S')
                return new Enemy { type = 'S', x = sp.tx * T + 4, y = top - 24, w = 24, h = 24, hp = EN.spitterHp,
                    state = "idle", t = 0.3f + Random.value * 0.5f, face = -1 };
            if (sp.type != 'M' && sp.type != 'R') return null;
            // for ghoul and revenant enemies so that it never walks off the platform
            int l = sp.tx, r = sp.tx;
            while (L.Solid(l - 1, sp.ty + 1) && !L.Solid(l - 1, sp.ty)) l--;
            while (L.Solid(r + 1, sp.ty + 1) && !L.Solid(r + 1, sp.ty)) r++;
            if (sp.type == 'R')
                return new Enemy { type = 'R', x = sp.tx * T + 5, y = top - 34, w = 22, h = 34, hp = EN.revHp,
                    state = "patrol", dir = -1, platL = l * T, platR = (r + 1) * T, top = top, trapT = 1 + Random.value * 1.5f };
            return new Enemy { type = 'M', x = sp.tx * T + 6, y = top - 30, w = 20, h = 30, hp = EN.ghoulHp,
                state = "patrol", dir = -1, platL = l * T, platR = (r + 1) * T, top = top };
        }

        bool LineOfSight(float x1, float y1, float x2, float y2) //detecting player
        {
            float d = Hypot(x2 - x1, y2 - y1); int n = Mathf.CeilToInt(d / 8);
            for (int i = 1; i < n; i++)
                if (L.SolidAt(x1 + (x2 - x1) * i / n, y1 + (y2 - y1) * i / n)) return false;
            return true;
        }

        //damage
        public static Color DeathColor(char t)
        {
            switch (t)
            {
                case 'S': return Hex("#9dff6a"); case 'B': return Hex("#ff6b5e"); case 'K': return Hex("#ff9a3d");
                case 'F': return Hex("#c58bff"); case 'L': return Hex("#d9b8ff"); case 'R': return Hex("#5ff2e0");
                case 'N': return Hex("#7dff8a"); case 'Z': case 'A': return Hex("#e8e2c8");
            }
            return Hex("#b7c9a8");
        }

        public void HurtEnemy(Enemy e, float dirX)
        {
            if (!e.alive || (e.boss && e.state == "sleep")) return;
            if (e.type == 'R' && e.state != "stunned") { RevenantEvade(e); return; }
            if (e.type == 'N' && e.fade < 0.5f) return;   //determines the revenant's evasion state
            float def = e.type == 'K' ? BOSS2.enragedDefense : e.type == 'N' ? BOSS3.enragedDefense : BOSS.enragedDefense;
            e.hp -= (e.boss && e.phase == 2) ? 1 - def : 1; e.flash = 0.1f;
            for (int j = 0; j < 3; j++) g.fx.Spark(e.CX, e.CY, Hex("#ffd27a"));
            if (e.type == 'M') { e.vx += dirX * 70; if (e.state == "patrol") e.state = "chase"; }
            if (e.hp <= 0)
            {
                e.alive = false; P.shake = Mathf.Max(P.shake, 7); g.sfx.Play("monsterDeath");
                if (e.snd != null) { e.snd.Stop(); e.snd = null; }
                if (e.type == 'R') for (int i = traps.Count - 1; i >= 0; i--) if (traps[i].owner == e) RemoveTrap(i);
                var c = DeathColor(e.type); var dark = Hex("#5a2a3a");
                for (int j = 0; j < (e.boss ? 70 : 22); j++)
                    g.fx.Spark(e.CX + (Random.value - .5f) * e.w, e.CY + (Random.value - .5f) * e.h, j % 3 != 0 ? c : dark);
                e.view?.SetVisible(false);
                if (e.boss) OnBossDeath(e);
            }
        }

        void ParryHeal(float x, float y) //runs a check if the parry is success or not, also heals the player
        {
            if (P.hp >= Cfg.playerHp) return;
            P.hp = Mathf.Min(Cfg.playerHp, P.hp + (int)Cfg.parryHeal);
            g.fx.Text("+" + Cfg.parryHeal + " HEART", x, y - 30, -45, .9f);
            for (int i = 0; i < 8; i++) g.fx.Spark(P.CX, P.y + 8, Hex("#ff6b5e"));
        }

        //runs a check if the enemy is within the sword swing arc
        bool SwingCatches(Enemy e, float pad)
        {
            float sx = P.CX, sy = P.ShoulderY;
            float nx = Mathf.Max(e.x, Mathf.Min(sx, e.x + e.w)), ny = Mathf.Max(e.y, Mathf.Min(sy, e.y + e.h));
            float d = Hypot(nx - sx, ny - sy), ang = Mathf.Atan2(e.CY - sy, e.CX - sx);
            return d <= Cfg.swingReach + pad && (d < 12 || AngDiff(ang, P.swingA) <= Cfg.swingArc + 0.4f);
        }

        // player's shotgun pellets, also stops when it hits a wall, enemies or objects (projectils, traps)
        public bool PelletHits(float px, float py, float dx)
        {
            foreach (var e in enemies)
            {
                if (!e.alive || (e.type == 'R' && e.state == "dodge") || (e.type == 'N' && (e.fade < 0.5f || e.state == "sleep"))) continue;
                if (px > e.x && px < e.x + e.w && py > e.y && py < e.y + e.h) { HurtEnemy(e, dx); return true; }
            }
            for (int i = 0; i < traps.Count; i++) //destroys revenants traps
            {
                var tr = traps[i];
                if (tr.state == "armed" && Mathf.Abs(tr.x - px) < 13 && py > tr.y - 10 && py < tr.y + 4) { BreakTrap(i); return true; }
            }
            foreach (var m in mines) //destroys evil bird mines
                if ((m.x - px) * (m.x - px) + (m.y - py) * (m.y - py) < 144) { m.state = "armed"; m.fuse = 0; return true; }   // shooting a mine sets it off
            for (int i = 0; i < bullets.Count; i++)
            {
                var b = bullets[i];
                if ((b.x - px) * (b.x - px) + (b.y - py) * (b.y - py) < 100)
                {   //destroys enemies projectiles
                    for (int j = 0; j < 6; j++) g.fx.Spark(b.x, b.y, Hex("#9dff6a"));
                    DestroyBullet(b); bullets.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        public void OnSwingStart() { swingHit.Clear(); AlertRevenants(); }
        public void OnShoot() { AlertRevenants(); }

        //run check on frame of a swing, hits, parries, deflects
        public void SwingHits()
        {
            float sx = P.CX, sy = P.ShoulderY, R = Cfg.swingReach;
            // A revenant mid-strike caught by the blade is parried and stunned
            foreach (var e in enemies)
                if (e.alive && e.type == 'R' && e.state == "strike" && SwingCatches(e, 16)) { StunRevenant(e); swingHit.Add(e); }
            // Hit monsters inside the arc (each at most once per swing)
            foreach (var e in enemies)
            {
                if (!e.alive || swingHit.Contains(e) || (e.type == 'R' && e.state == "dodge")) continue;
                float nx = Mathf.Max(e.x, Mathf.Min(sx, e.x + e.w)), ny = Mathf.Max(e.y, Mathf.Min(sy, e.y + e.h));
                float d = Hypot(nx - sx, ny - sy);
                float ang = Mathf.Atan2(e.CY - sy, e.CX - sx);
                if (d <= R && (d < 10 || AngDiff(ang, P.swingA) <= Cfg.swingArc + 0.2f))
                {
                    swingHit.Add(e);
                    float kdir = Sign(e.CX - sx); if (kdir == 0) kdir = Mathf.Cos(P.swingA) >= 0 ? 1 : -1;
                    for (int i = 0; i < Cfg.swingDamage && e.alive; i++) HurtEnemy(e, kdir);
                    if (e.alive && e.type == 'M') { e.vx = kdir * Cfg.swingKnockback; e.state = "recover"; e.t = 0.3f; }   // shoved back, staggered
                    if (e.alive && (e.type == 'Z' || e.type == 'A')) { e.vx = kdir * Cfg.swingKnockback * 1.2f; e.vy = -180; if (e.type == 'Z') e.state = "stagger"; e.t = 0.3f; }
                    P.shake = Mathf.Max(P.shake, 5);
                }
            }
            // parrying a boss's lunge or bats dive attacks
            foreach (var e in enemies)
            {
                if (!e.alive) continue;
                if ((e.type == 'B' && e.state == "dash") || (e.type == 'K' && (e.state == "dive" || e.state == "charge"))) { if (SwingCatches(e, 14)) ParryBoss(e); }
                else if (e.type == 'F' && e.state == "dive" && SwingCatches(e, 10)) ParryFlyer(e);
            }
            // for homing skulls from necromancer boss (boss level 3), cannot be parried but heals the player
            for (int i = orbs.Count - 1; i >= 0; i--)
            {
                var o = orbs[i]; float d = Hypot(o.x - sx, o.y - sy);
                if (d <= R + 10 && (d < 12 || AngDiff(Mathf.Atan2(o.y - sy, o.x - sx), P.swingA) <= Cfg.swingArc + 0.3f))
                {
                    for (int j = 0; j < 12; j++) g.fx.Spark(o.x, o.y, j % 2 == 1 ? Hex("#7dff8a") : Color.white);
                    g.fx.Text("CUT", o.x, o.y - 12, -45, .6f);
                    ParryHeal(o.x, o.y); Object.Destroy(o.view.gameObject); orbs.RemoveAt(i); P.shake = Mathf.Max(P.shake, 5);
                }
            }
            // Parry: spit inside the arc gets knocked straight back at whoever spat it
            foreach (var b in bullets)
            {
                if (b.player) continue;
                float d = Hypot(b.x - sx, b.y - sy);
                if (d <= R + 10 && AngDiff(Mathf.Atan2(b.y - sy, b.x - sx), P.swingA) <= Cfg.swingArc + 0.3f)
                {
                    b.vx *= -EN.parrySpeed; b.vy *= -EN.parrySpeed; b.player = true; b.life = 3;
                    ColorBullet(b);
                    for (int i = 0; i < 12; i++) g.fx.Spark(b.x, b.y, i % 2 == 1 ? Hex("#ffd27a") : Color.white);
                    g.fx.Text("PARRY", b.x, b.y - 12, -50, .7f); g.sfx.Play("parry");
                    ParryHeal(b.x, b.y);
                    P.shake = Mathf.Max(P.shake, 7); g.freeze = 0.07f;
                }
            }
        }

        public void Step(float dt)
        {
            for (int i = enemies.Count - 1; i >= 0; i--)   // drop dead skeletons
                if (enemies[i].summon && !enemies[i].alive) { enemies[i].view?.Destroy(); enemies.RemoveAt(i); }
            float pcx = P.CX, pcy = P.y + P.h / 2;
            for (int i = 0; i < enemies.Count; i++)   // by index: the Necromancer adds skeletons mid-loop
            {
                var e = enemies[i];
                if (!e.alive) continue;
                e.flash = Mathf.Max(0, e.flash - dt);
                switch (e.type)
                {
                    case 'B': UpdateStalker(e, dt); break;
                    case 'K': UpdateBird(e, dt); break;
                    case 'N': UpdateNecro(e, dt); break;
                    case 'Z': case 'A': UpdateMinion(e, dt, pcx, pcy); break;
                    case 'F': UpdateFlyer(e, dt, pcx, pcy); break;
                    case 'L': UpdateEye(e, dt, pcx, pcy); break;
                    case 'R': UpdateRevenant(e, dt, pcx, pcy); break;
                    case 'S': UpdateSpitter(e, dt, pcx, pcy); break;
                    case 'M': UpdateGhoul(e, dt, pcx, pcy); break;
                }
            }
            UpdateBullets(dt);
            UpdateMines(dt);
            UpdateTraps(dt);
            UpdateNecroStuff(dt);
            UpdatePoison(dt);
        }

        void UpdateSpitter(Enemy e, float dt, float pcx, float pcy)
        {
            float ecx = e.CX;
            e.face = pcx < ecx ? -1 : 1;
            float mx = ecx + e.face * 8, my = e.y + 13;   // mouth
            bool sees = Hypot(pcx - mx, pcy - my) < EN.spitRange;   // senses you through walls (its spit passes through them)
            e.t -= dt;
            if (e.state == "idle" && e.t <= 0 && sees) { e.state = "charge"; e.t = EN.spitCharge; }
            else if (e.state == "charge" && e.t <= 0)
            {
                float a = Mathf.Atan2(pcy - my, pcx - mx);
                AddBullet(mx, my, Mathf.Cos(a) * EN.spitSpeed, Mathf.Sin(a) * EN.spitSpeed, 4, "");
                g.sfx.Play("enemyShot", mx, my);
                e.state = "idle"; e.t = EN.spitCooldown;
            }
        }

        bool OnPlatform(Enemy e) => P.grounded && Mathf.Abs(P.y + P.h - e.top) < 4 && P.x + P.w > e.platL && P.x < e.platR;

        void KeepOnPlatform(Enemy e)
        {
            if (e.x < e.platL) { e.x = e.platL; e.vx = 0; if (e.state == "patrol") e.dir = 1; }
            if (e.x + e.w > e.platR) { e.x = e.platR - e.w; e.vx = 0; if (e.state == "patrol") e.dir = -1; }
        }

        void UpdateGhoul(Enemy e, float dt, float pcx, float pcy)
        {
            float ecx = e.CX, ecy = e.CY;
            bool onPlat = OnPlatform(e);
            float dx = pcx - ecx;
            e.t -= dt;
            switch (e.state)
            {
                case "patrol":
                    e.vx = Approach(e.vx, e.dir * EN.ghoulWalk, 400 * dt);
                    if (onPlat) e.state = "chase";
                    break;
                case "chase":
                    if (!onPlat) e.state = "patrol";
                    else
                    {
                        if (dx != 0) e.dir = (int)Sign(dx);
                        e.vx = Approach(e.vx, e.dir * EN.ghoulChase, 900 * dt);
                        if (Mathf.Abs(dx) < EN.ghoulReach && Mathf.Abs(pcy - ecy) < 30) { e.state = "windup"; e.t = EN.ghoulWindup; }
                    }
                    break;
                case "windup":
                    e.vx = Approach(e.vx, 0, 1200 * dt);
                    if (e.t <= 0) { e.state = "swipe"; e.t = EN.ghoulSwipe; e.hitDone = false; e.vx = e.dir * 220; g.sfx.Play("smack", ecx, ecy); }
                    break;
                case "swipe":
                {
                    //claw hitbox in front of the ghoul
                    float hx = e.dir > 0 ? e.x + e.w - 4 : e.x - 26, hy = e.y + 2;
                    if (!e.hitDone && P.x + P.w > hx && P.x < hx + 30 && P.y + P.h > hy && P.y < hy + 26) { e.hitDone = true; P.Hurt(e.dir); }
                    if (e.t <= 0) { e.state = "recover"; e.t = EN.ghoulRecover; }
                    break;
                }
                case "recover":
                    e.vx = Approach(e.vx, 0, 900 * dt);
                    if (e.t <= 0) e.state = onPlat ? "chase" : "patrol";
                    break;
            }
            e.x += e.vx * dt;
            KeepOnPlatform(e);   //makes moving enemies turn around at the edges
            e.walk = Mathf.Abs(e.vx) > 10 ? e.walk + Mathf.Abs(e.vx) * dt * 0.09f : 0;
        }

        //bat
        void UpdateFlyer(Enemy e, float dt, float pcx, float pcy)
        {
            float ecx = e.CX, ecy = e.CY, now = Now;
            e.t -= dt; e.flap += dt * 14;
            bool inRange = Hypot(pcx - ecx, pcy - ecy) < EN.flyerRange;   // senses you through walls
            bool sees = inRange && LineOfSight(ecx, ecy, pcx, pcy);       // ...but only dives with a clear path
            if (e.state != "dive") e.face = pcx < ecx ? -1 : 1;
            switch (e.state)
            {
                case "hover":
                {
                    float tx = e.homeX + Mathf.Sin(now * 1.7f + e.seed) * 36, ty = e.homeY + Mathf.Sin(now * 2.3f + e.seed) * 14;
                    e.vx = Approach(e.vx, (tx - ecx) * 2.5f, 600 * dt); e.vy = Approach(e.vy, (ty - ecy) * 2.5f, 600 * dt);
                    if (e.t <= 0 && inRange)
                    {
                        if (sees && pcy > ecy - 20 && Random.value < 0.55f) { e.state = "diveTele"; e.t = EN.flyerDiveTele; }
                        else { e.state = "shotCharge"; e.t = EN.flyerShotCharge; }
                    }
                    break;
                }
                case "shotCharge":
                    e.vx = Approach(e.vx, 0, 600 * dt); e.vy = Approach(e.vy, 0, 600 * dt);
                    if (e.t <= 0)
                    {
                        //scatter shot
                        float bs = Mathf.Atan2(pcy - ecy, pcx - ecx);
                        for (int i = 0; i < EN.flyerShots; i++)
                        {
                            float a = bs + (i / (float)(EN.flyerShots - 1) - 0.5f) * EN.flyerSpread + (Random.value - 0.5f) * 0.12f;
                            float sp = EN.flyerShotSpeed * (0.85f + Random.value * 0.3f);
                            AddBullet(ecx, ecy, Mathf.Cos(a) * sp, Mathf.Sin(a) * sp, 4, "flyer");
                        }
                        g.sfx.Play("enemyShot", ecx, ecy);
                        e.state = "hover"; e.t = EN.flyerCooldown;
                    }
                    break;
                case "diveTele":
                    e.vx = Approach(e.vx, 0, 800 * dt); e.vy = Approach(e.vy, -50, 800 * dt);
                    if (e.t > 0.15f) { e.tx = pcx; e.ty = pcy; }
                    if (e.t <= 0)
                    {
                        float dx = e.tx - ecx, dy = e.ty - ecy, l = Hypot(dx, dy); if (l == 0) l = 1;
                        e.vx = dx / l * EN.flyerDiveSpeed; e.vy = dy / l * EN.flyerDiveSpeed;
                        e.state = "dive"; e.t = EN.flyerDiveTime; e.hitDone = false;
                        g.sfx.Stop(e.snd); e.snd = g.sfx.Play("batRah", ecx, ecy);   // kept on the bat so its death can cut it off
                    }
                    break;
                case "dive":
                    if (Random.value < 0.6f) g.fx.Square(ecx, ecy, 0, 0, .2f, Hex("#7a4fa8"), 3);
                    if (!e.hitDone && P.x + P.w > e.x && P.x < e.x + e.w && P.y + P.h > e.y && P.y < e.y + e.h)
                    {
                        if (P.swingT > 0 && SwingCatches(e, 10)) { ParryFlyer(e); return; }
                        e.hitDone = true; P.Hurt(Sign(e.vx) != 0 ? Sign(e.vx) : 1);
                    }
                    if (e.t <= 0 || L.SolidAt(ecx, ecy)) { e.state = "return"; e.vx *= .3f; e.vy *= .3f; }
                    break;
                case "return":
                {
                    float dx = e.homeX - ecx, dy = e.homeY - ecy, l = Hypot(dx, dy);
                    e.vx = Approach(e.vx, l > 0 ? dx / l * 240 : 0, 900 * dt); e.vy = Approach(e.vy, l > 0 ? dy / l * 240 : 0, 900 * dt);
                    if (l < 20) { e.state = "hover"; e.t = EN.flyerCooldown; }
                    break;
                }
            }
            e.x += e.vx * dt; e.y += e.vy * dt;
        }

        void ParryFlyer(Enemy e)
        {
            float cx = e.CX, cy = e.CY;
            for (int i = 0; i < 14; i++) g.fx.Spark(cx, cy, i % 2 == 1 ? Hex("#ffd27a") : Color.white);
            g.fx.Text("PARRY", cx, cy - 14, -50, .8f); g.sfx.Play("parry");
            ParryHeal(cx, cy);
            float d = Sign(e.vx) != 0 ? Sign(e.vx) : 1;
            for (int i = 0; i < EN.parryDamage && e.alive; i++) HurtEnemy(e, d);
            if (e.alive) { e.state = "return"; e.vx = -e.vx * .5f; e.vy = -e.vy * .5f; }
            P.shake = Mathf.Max(P.shake, 8); g.freeze = 0.08f;
        }

        // watcher eye
        // being within it's range, it will lock on to you before firing
        float BeamLength(float x, float y, float a)
        {
            float d = 0, dx = Mathf.Cos(a), dy = Mathf.Sin(a);
            while (d < 1100) { d += 6; if (L.SolidAt(x + dx * d, y + dy * d)) break; }
            return d;
        }
        bool BeamHitsPlayer(float x, float y, float a, float len)
        {
            float dx = Mathf.Cos(a), dy = Mathf.Sin(a), cx = P.CX;
            foreach (float py in new[] { P.y + 4, P.y + P.h / 2, P.y + P.h - 4 })
            {
                float t = Mathf.Max(0, Mathf.Min(len, (cx - x) * dx + (py - y) * dy));
                if (Hypot(cx - (x + dx * t), py - (y + dy * t)) < EN.eyeBeamWidth / 2 + 9) return true;
            }
            return false;
        }
        void UpdateEye(Enemy e, float dt, float pcx, float pcy)
        {
            float ex = e.CX, ey = e.y + 10;
            e.t -= dt;
            float toP = Mathf.Atan2(pcy - ey, pcx - ex);
            bool inRange = Hypot(pcx - ex, pcy - ey) < EN.eyeRange;
            if (e.state == "idle")
            {
                if (inRange) e.look = toP;
                if (e.t <= 0 && inRange && LineOfSight(ex, ey, pcx, pcy)) { e.state = "charge"; e.t = EN.eyeCharge; e.aim = toP; e.snd = g.sfx.Play("beamCharge", ex, ey); }
            }
            else if (e.state == "charge")
            {
                if (e.t > EN.eyeLock) e.aim = toP;   // tracks you, then locks for the last moment
                e.look = e.aim; e.len = BeamLength(ex, ey, e.aim);
                if (e.t <= 0)
                {
                    e.state = "fire"; e.t = EN.eyeBeam; e.hitDone = false; P.shake = Mathf.Max(P.shake, 5);
                    g.sfx.Stop(e.snd); e.snd = null; g.sfx.Play("beamFire", ex, ey);
                }
            }
            else if (e.state == "fire")
            {
                if (!e.hitDone && BeamHitsPlayer(ex, ey, e.aim, e.len)) { e.hitDone = true; P.Hurt(Mathf.Cos(e.aim) >= 0 ? 1 : -1); }
                if (e.t <= 0) { e.state = "idle"; e.t = EN.eyeCooldown; }
            }
        }

        //revenant
        //dodges the player's attack and places down traps. parrying it's attack will stun it.
        static bool RevenantFree(Enemy e) => e.state == "patrol" || e.state == "chase" || e.state == "recover" || e.state == "plant";
        void StartDodge(Enemy e)
        {
            float pcx = P.CX;
            float d = Sign(e.CX - pcx); if (d == 0) d = 1;
            if ((d > 0 && e.x + e.w + 110 > e.platR) || (d < 0 && e.x - 110 < e.platL)) d = -d;   // cornered: slip past you
            e.state = "dodge"; e.t = EN.revDodgeTime; e.vx = d * EN.revDodgeSpeed;
            float f = Sign(pcx - e.CX); if (f != 0) e.dir = (int)f;
        }
        void RevenantEvade(Enemy e)
        {
            if (e.state == "dodge") return;
            if (RevenantFree(e)) { StartDodge(e); return; }
            // windup / strike: it turns the hit aside
            g.sfx.Play("deflect", e.CX, e.CY);
            if (Random.value < 0.5f) g.fx.Text("BLOCKED", e.CX, e.y - 6, -40, .5f);
            for (int i = 0; i < 3; i++) g.fx.Spark(e.CX, e.CY, Hex("#5ff2e0"));
        }
        void AlertRevenants()
        {
            float pcx = P.CX, pcy = P.y + P.h / 2;
            foreach (var e in enemies)
            {
                if (!e.alive || e.type != 'R' || !RevenantFree(e)) continue;
                if (Hypot(e.CX - pcx, e.CY - pcy) < EN.revDodgeRange && LineOfSight(e.CX, e.CY, pcx, pcy)) StartDodge(e);
            }
        }
        void StunRevenant(Enemy e)
        {
            float away = Sign(e.CX - P.CX); if (away == 0) away = -e.dir;
            e.state = "stunned"; e.t = EN.revStun; e.vx = away * 220; e.hitDone = true;
            float cx = (e.CX + P.CX) / 2, cy = (e.CY + P.y + P.h / 2) / 2;
            for (int i = 0; i < 16; i++) g.fx.Spark(cx, cy, i % 2 == 1 ? Hex("#ffd27a") : Hex("#5ff2e0"));
            g.fx.Text("STUNNED", cx, cy - 18, -45, .9f); g.sfx.Play("parry");
            ParryHeal(cx, cy);
            P.shake = Mathf.Max(P.shake, 9); g.freeze = 0.1f;
        }
        bool TrapNear(float x, float top)
        {
            foreach (var tr in traps) if (Mathf.Abs(tr.x - x) < 44 && Mathf.Abs(tr.y - top) < 4) return true;
            return false;
        }
        void UpdateRevenant(Enemy e, float dt, float pcx, float pcy)
        {
            float ecx = e.CX, ecy = e.CY, dx = pcx - ecx;
            bool onPlat = OnPlatform(e);
            bool near = Mathf.Abs(dx) < 620 && Mathf.Abs(pcy - ecy) < 420;
            bool canPlant = near && e.trapT <= 0 && e.traps < EN.revMaxTraps && !TrapNear(ecx, e.top);
            e.t -= dt; e.trapT -= dt;
            switch (e.state)
            {
                case "patrol":
                    e.vx = Approach(e.vx, e.dir * EN.revWalk, 500 * dt);
                    if (onPlat) e.state = "chase"; else if (canPlant) Plant(e);
                    break;
                case "chase":
                    if (!onPlat) { e.state = "patrol"; break; }
                    if (dx != 0) e.dir = (int)Sign(dx);
                    e.vx = Approach(e.vx, e.dir * EN.revChase, 1000 * dt);
                    if (Mathf.Abs(dx) < EN.revReach && Mathf.Abs(pcy - ecy) < 34) { e.state = "windup"; e.t = EN.revWindup; }
                    else if (canPlant && Mathf.Abs(dx) > 150) Plant(e);
                    break;
                case "windup":
                    e.vx = Approach(e.vx, 0, 1400 * dt);
                    if (e.t <= 0) { e.state = "strike"; e.t = EN.revStrike; e.hitDone = false; e.vx = e.dir * 300; g.sfx.Play("smack", ecx, ecy); }
                    break;
                case "strike":
                {
                    float hx = e.dir > 0 ? e.x + e.w - 4 : e.x - 40;
                    if (!e.hitDone && P.x + P.w > hx && P.x < hx + 44 && P.y + P.h > e.y && P.y < e.y + 32)
                    {
                        if (P.swingT > 0 && SwingCatches(e, 16)) { StunRevenant(e); break; }
                        e.hitDone = true; P.Hurt(e.dir);
                    }
                    if (e.t <= 0) { e.state = "recover"; e.t = EN.revRecover; }
                    break;
                }
                case "recover":
                    e.vx = Approach(e.vx, 0, 1000 * dt);
                    if (e.t <= 0) e.state = onPlat ? "chase" : "patrol";
                    break;
                case "dodge":
                    if (Random.value < 0.8f) g.fx.Square(ecx + (Random.value - .5f) * 14, e.y + Random.value * e.h, 0, -20, .35f, Hex("#2c3b3a"), 4);
                    if (e.t <= 0) { e.state = "recover"; e.t = 0.15f; e.vx *= 0.3f; }
                    break;
                case "plant":
                    if (e.t <= 0)
                    {
                        var tr = new Trap { x = ecx, y = e.top, owner = e, arm = EN.trapArm };
                        tr.view = SpriteLib.MakeRenderer("trap", root, SpriteLib.Get("trap_open"), 3);
                        tr.view.transform.position = Coord.ToWorld(tr.x, tr.y);
                        traps.Add(tr);
                        e.traps++; e.trapT = EN.revTrapEvery; e.state = onPlat ? "chase" : "patrol";
                    }
                    break;
                case "stunned":
                    e.vx = Approach(e.vx, 0, 600 * dt);
                    if (e.t <= 0) { e.state = "recover"; e.t = 0.2f; }
                    break;
            }
            e.x += e.vx * dt;
            KeepOnPlatform(e);
            e.walk = Mathf.Abs(e.vx) > 10 && e.state != "dodge" ? e.walk + Mathf.Abs(e.vx) * dt * 0.08f : 0;
        }
        static void Plant(Enemy e) { e.state = "plant"; e.t = 0.5f; e.vx = 0; }

        //traps
        void BreakTrap(int i)
        {
            var tr = traps[i];
            for (int j = 0; j < 8; j++) g.fx.Spark(tr.x, tr.y - 3, Hex("#8a9a96"));
            RemoveTrap(i);
        }
        void RemoveTrap(int i)
        {
            var tr = traps[i];
            if (tr.owner != null) tr.owner.traps = Mathf.Max(0, tr.owner.traps - 1);
            if (tr.view != null) Object.Destroy(tr.view.gameObject);
            traps.RemoveAt(i);
        }
        void UpdateTraps(float dt)
        {
            float pcx = P.CX;
            for (int i = traps.Count - 1; i >= 0; i--)
            {
                var tr = traps[i];
                if (tr.state == "armed")
                {
                    tr.arm -= dt;
                    if (tr.arm <= 0 && !(P.dashInv > 0) && P.grounded && Mathf.Abs(pcx - tr.x) < 12 && Mathf.Abs(P.y + P.h - tr.y) < 3)
                    {
                        tr.state = "snap"; tr.t = EN.trapRoot + 0.3f;
                        P.rootT = EN.trapRoot; P.x = tr.x - P.w / 2; P.Hurt(0); P.vx = 0; P.vy = 0;
                        for (int j = 0; j < 10; j++) g.fx.Spark(tr.x, tr.y - 4, Hex("#ff6b5e"));
                        g.fx.Text("TRAPPED", tr.x, tr.y - 40, -40, .8f); g.sfx.Play("trapped");
                    }
                }
                else if ((tr.t -= dt) <= 0) RemoveTrap(i);
            }
        }

        //spit projectile
        Bullet AddBullet(float x, float y, float vx, float vy, float life, string kind)
        {
            var b = new Bullet { x = x, y = y, vx = vx, vy = vy, life = life, kind = kind };
            b.outer = SpriteLib.MakeRenderer("spit", root, SpriteLib.Circle, 15);
            b.inner = SpriteLib.MakeRenderer("core", b.outer.transform, SpriteLib.Circle, 16);
            b.outer.transform.localScale = Vector3.one * (16f / Cfg.T);    // radius 8
            b.inner.transform.localScale = Vector3.one * (9f / 16f);       // radius 4.5
            ColorBullet(b);
            bullets.Add(b);
            return b;
        }
        static void ColorBullet(Bullet b)
        {
            string o, i;
            if (b.player) { o = "#ffd27a"; i = "#ffe39a"; b.outer.color = Hex(o, .35f); }
            else if (b.boss) { o = "#ff5a46"; i = "#ff7a5c"; b.outer.color = Hex(o, .3f); }
            else if (b.kind == "bone") { o = "#e8e2c8"; i = "#f4efdc"; b.outer.color = Hex(o, .3f); }
            else if (b.kind == "flyer") { o = "#c58bff"; i = "#d9b8ff"; b.outer.color = Hex(o, .32f); }
            else if (b.kind == "feather") { o = "#ffaa5a"; i = "#ffd9a8"; b.outer.color = Hex(o, .3f); }
            else { o = "#9dff6a"; i = "#b6ff7a"; b.outer.color = Hex(o, .3f); }
            b.inner.color = Hex(i);
        }
        static Color TrailColor(Bullet b) => b.player ? Hex("#ffd27a") : b.boss ? Hex("#ff6b5e") : b.kind == "bone" ? Hex("#bdb59a")
            : b.kind == "flyer" ? Hex("#9a6bd1") : b.kind == "feather" ? Hex("#e0a060") : Hex("#6fd14a");
        static void DestroyBullet(Bullet b) { if (b.outer != null) Object.Destroy(b.outer.gameObject); }

        void UpdateBullets(float dt)
        {
            for (int k = bullets.Count - 1; k >= 0; k--)
            {
                if (k >= bullets.Count) continue;   //a boss killed by a parried shot clears every shot
                var b = bullets[k];
                b.x += b.vx * dt; b.y += b.vy * dt; b.life -= dt;
                if (Random.value < 0.5f) g.fx.Square(b.x, b.y, 0, 0, .2f, TrailColor(b), 3);
                bool remove = false;
                //enemy shots pass through platforms and walls
                if (b.player && L.SolidAt(b.x, b.y)) { for (int j = 0; j < 5; j++) g.fx.Spark(b.x, b.y, Hex("#ffd27a")); remove = true; }
                else if (b.player)
                {
                    foreach (var en in enemies)
                    {
                        if (en.alive && b.x > en.x - 4 && b.x < en.x + en.w + 4 && b.y > en.y - 4 && b.y < en.y + en.h + 4)
                        {
                            float d = Sign(b.vx) != 0 ? Sign(b.vx) : 1;
                            for (int i = 0; i < EN.parryDamage && en.alive; i++) HurtEnemy(en, d);
                            remove = true; break;
                        }
                    }
                }
                else if (!(P.dashInv > 0) && b.x > P.x - 5 && b.x < P.x + P.w + 5 && b.y > P.y - 5 && b.y < P.y + P.h + 5)
                { P.Hurt(Sign(b.vx) != 0 ? Sign(b.vx) : 1); remove = true; }
                if (remove || b.life <= 0)
                {
                    if (k < bullets.Count && bullets[k] == b) { DestroyBullet(b); bullets.RemoveAt(k); }
                    continue;
                }
                b.outer.transform.position = Coord.ToWorld(b.x, b.y);
            }
        }

        //drawing
        public void Sync()
        {
            foreach (var e in enemies) if (e.alive) e.view.Sync(e, P);
            SyncHazards();
            foreach (var tr in traps)
            {
                bool near = Mathf.Abs(P.CX - tr.x) < 90 && Mathf.Abs(P.y + P.h - tr.y) < 60;
                float a = tr.state == "snap" ? 1 : tr.arm > 0 ? 0.25f : near ? 0.95f : 0.22f;
                tr.view.sprite = SpriteLib.Get(tr.state == "snap" ? "trap_snap" : near && tr.arm <= 0 ? "trap_near" : "trap_open");
                tr.view.color = new Color(1, 1, 1, a);
            }
        }

        //offscreen indications for when the enemies are about to attack you (arrows turn red)
        public static bool WindingUp(Enemy e)
        {
            switch (e.type)
            {
                case 'S': return e.state == "charge";
                case 'M': return e.state == "windup" || e.state == "swipe";
                case 'F': return e.state == "shotCharge" || e.state == "diveTele" || e.state == "dive";
                case 'L': return e.state == "charge" || e.state == "fire";
                case 'R': return e.state == "windup" || e.state == "strike";
                case 'Z': return e.state == "wind" || e.state == "hit";
                case 'A': return e.state == "draw";
                case 'B': return e.state == "dashTele" || e.state == "dash" || e.state == "comboWind" || e.state == "comboSlash" || e.state == "fanCharge" || e.state == "burstCharge";
                case 'K': return e.state == "diveTele" || e.state == "dive" || e.state == "chargeTele" || e.state == "charge" || e.state == "bombRun" || e.state == "featherCharge";
                case 'N': return e.state == "summonCast" || e.state == "homingCast" || e.state == "acidCast";
            }
            return false;
        }
        public static Color ArrowColor(char t)
        {
            switch (t)
            {
                case 'S': return Hex("#9dff6a"); case 'M': return Hex("#c9d6bd"); case 'F': return Hex("#c58bff");
                case 'L': return Hex("#e0a8ff"); case 'B': return Hex("#ff3b30"); case 'K': return Hex("#ff9a3d");
                case 'R': return Hex("#5ff2e0"); case 'N': return Hex("#7dff8a");
                case 'Z': case 'A': return Hex("#e8e2c8");
            }
            return Color.white;
        }
    }

    //monster sprites
    public class EnemyView
    {
        readonly GameObject go;
        readonly SpriteRenderer body;
        // watcher eye
        readonly SpriteRenderer iris, pupil, glow, plantBar;
        readonly LineRenderer aimLine;
        readonly LineRenderer[] beam;
        // bosses
        readonly SpriteRenderer rage, shadow;
        readonly LineRenderer tele, burst;
        readonly List<LineRenderer> runeRings = new List<LineRenderer>();
        readonly List<SpriteRenderer> runeBars = new List<SpriteRenderer>();
        // skeletons rising out of the ground
        readonly SpriteMask riseMask;

        static string Frame(Enemy e)
        {
            switch (e.type)
            {
                case 'S':
                {
                    float k = e.state == "charge" ? Mathf.Clamp01(1 - e.t / EN.spitCharge) : 0;
                    return "s_c" + Mathf.RoundToInt(k * 4);
                }
                case 'M':
                    if (e.state == "windup") return "m_windup";
                    if (e.state == "swipe") return "m_swipe";
                    return "m_w" + WalkIdx(e.walk);
                case 'F':
                {
                    int fi = Mathf.RoundToInt(Mathf.Repeat(e.flap, Mathf.PI * 2) / (Mathf.PI * 2 / 6)) % 6;
                    if (e.state == "dive") return "f_dive";
                    if (e.state == "diveTele") return "f_hot" + fi;
                    if (e.state == "shotCharge") return "f_charge" + Mathf.Clamp(Mathf.FloorToInt((1 - e.t / EN.flyerShotCharge) * 4), 0, 3);
                    return "f_flap" + fi;
                }
                case 'L': return "eye_base";
                case 'R':
                    if (e.state == "windup" || e.state == "strike" || e.state == "stunned" || e.state == "plant") return "r_" + e.state;
                    return "r_w" + WalkIdx(e.walk);
                case 'B':
                    switch (e.state)
                    {
                        case "dashTele": case "dash": case "comboWind": case "comboSlash": case "roar":
                        case "fanCharge": case "burstCharge": case "stunned": return "b_" + e.state;
                    }
                    return "b_w" + WalkIdx(e.walk);
                case 'K':
                    if (e.state == "dive") return "k_dive";
                    if (e.state == "stunned") return "k_stunned";
                    if (e.state == "charge" || e.state == "diveTele" || e.state == "stuck") return "k_fold";
                    return "k_flap" + Mathf.RoundToInt(Mathf.Repeat(e.flap, Mathf.PI * 2) / (Mathf.PI * 2 / 6)) % 6;
                case 'N':
                    if (e.state == "summonCast" || e.state == "homingCast" || e.state == "acidCast" || e.state == "wake") return "n_" + e.state;
                    return "n_idle";
                case 'Z':
                    if (e.state == "wind") return "z_wind";
                    if (e.state == "hit") return "z_hit";
                    return "z_w" + WalkIdx(e.walk);
                case 'A':
                    if (e.state == "draw") return "a_draw" + Mathf.Clamp(Mathf.FloorToInt((1 - Mathf.Max(0, e.t) / EN.archerDraw) * 4), 0, 3);
                    return "a_w" + WalkIdx(e.walk);
            }
            return "s_c0";
        }
        static int WalkIdx(float walk) => walk == 0 ? 0 : 1 + Mathf.RoundToInt(Mathf.Repeat(walk, Mathf.PI * 2) / (Mathf.PI / 4)) % 8;

        //bird lunging pose and white afterimages
        public Sprite BodySprite(Enemy e, bool white)
        {
            string f = e.type == 'K' && (e.state == "dive" || e.state == "charge") ? "k_dive" : Frame(e);
            return SpriteLib.Get(white ? f + "_w" : f);
        }

        public EnemyView(Enemy e, Transform parent)
        {
            go = new GameObject("monster " + e.type);
            go.transform.SetParent(parent, false);
            body = SpriteLib.MakeRenderer("body", go.transform, SpriteLib.Get(Frame(e)), e.boss ? 6 : 5);
            if (e.type == 'L')
            {
                glow = SpriteLib.MakeRenderer("glow", go.transform, SpriteLib.Glow, 4);
                glow.transform.localScale = Vector3.one * (52f / Cfg.T);   // radius 26
                iris = SpriteLib.MakeRenderer("iris", go.transform, SpriteLib.Circle, 6);
                pupil = SpriteLib.MakeRenderer("pupil", go.transform, SpriteLib.Circle, 7);
                pupil.color = Coord.Hex("#120c18");
                aimLine = Line("aim", 4, SpriteLib.ShapeMat);
                beam = new[] { Line("beam glow", 4, SpriteLib.ShapeMat), Line("beam", 4, SpriteLib.ShapeMat), Line("beam core", 4, SpriteLib.ShapeMat) };
                beam[0].widthMultiplier = (EN.eyeBeamWidth + 12) / Cfg.T;
                beam[1].widthMultiplier = EN.eyeBeamWidth / Cfg.T;
                beam[2].widthMultiplier = 3f / Cfg.T;
            }
            if (e.type == 'R')
            {
                plantBar = SpriteLib.MakeRenderer("plant", go.transform, SpriteLib.Pixel, 4);
                plantBar.color = Coord.Hex("#5ff2e0", .5f);
            }
            if (e.boss)
            {
                rage = SpriteLib.MakeRenderer("enrage glow", go.transform, SpriteLib.Glow, 4);
                rage.enabled = false;
                tele = Line("telegraph", 7, SpriteLib.DashMat);
                tele.textureMode = LineTextureMode.Tile; tele.widthMultiplier = 2f / Cfg.T;
                if (e.type == 'B')
                {
                    burst = Line("burst ring", 7, SpriteLib.ShapeMat);
                    burst.loop = true; burst.positionCount = 40; burst.widthMultiplier = 3f / Cfg.T;
                    burst.startColor = burst.endColor = new Color(1, 90 / 255f, 70 / 255f, .6f);
                }
                if (e.type == 'N')
                {
                    shadow = SpriteLib.MakeRenderer("shadow", go.transform, SpriteLib.Circle, 4);
                    shadow.transform.localScale = new Vector3(24f / Cfg.T, 6f / Cfg.T, 1);
                }
            }
            if (e.summon && e.state == "rise")
            {   //only the part above ground shows while it claws its way up
                var mgo = new GameObject("ground mask"); mgo.transform.SetParent(go.transform, false);
                riseMask = mgo.AddComponent<SpriteMask>();
                riseMask.sprite = SpriteLib.PixelTopLeft;
                riseMask.transform.position = Coord.ToWorld(e.x - 20, e.y - 30);
                riseMask.transform.localScale = new Vector3(e.w + 40, e.h + 30, 1);
                body.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            }
        }

        LineRenderer Line(string name, int order, Material mat)
        {
            var o = new GameObject(name); o.transform.SetParent(go.transform, false);
            var lr = o.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat; lr.useWorldSpace = true; lr.positionCount = 2;
            lr.sortingOrder = order; lr.numCapVertices = 4; lr.enabled = false;
            return lr;
        }

        public void SetVisible(bool v) { if (go != null) go.SetActive(v); }
        public void Destroy() { if (go != null) Object.Destroy(go); }

        public void Sync(Enemy e, Player p)
        {
            string f = Frame(e);
            body.sprite = SpriteLib.Get(e.flash > 0 ? f + "_w" : f);
            body.color = new Color(1, 1, 1, e.type == 'R' && e.state == "dodge" ? .35f : e.type == 'N' ? e.fade : 1f);
            float now = Time.time;
            switch (e.type)
            {
                case 'S':
                {
                    float bob = Mathf.Sin(now * 1000f / 300f + e.x) * 1;
                    body.transform.position = Coord.ToWorld(e.CX, e.y + e.h + bob);
                    body.transform.localScale = new Vector3(e.face, 1, 1);
                    break;
                }
                case 'M': case 'R': case 'B': case 'N': case 'Z': case 'A':
                    body.transform.position = Coord.ToWorld(e.CX, e.y + e.h);
                    body.transform.localScale = new Vector3(e.dir, 1, 1);
                    if (plantBar != null)
                    {
                        plantBar.enabled = e.state == "plant";
                        plantBar.transform.position = Coord.ToWorld(e.CX, e.top - 1);
                        plantBar.transform.localScale = new Vector3(16, 2, 1);
                    }
                    break;
                case 'F':
                {
                    float jit = e.state == "diveTele" ? (Random.value - .5f) * 3 : 0;
                    body.transform.position = Coord.ToWorld(e.CX + jit, e.CY);
                    body.transform.localScale = new Vector3(e.face, 1, 1);
                    break;
                }
                case 'K':
                    body.transform.position = Coord.ToWorld(e.CX, e.CY);
                    body.transform.localScale = new Vector3(e.dir, 1, 1);
                    break;
                case 'L': SyncEye(e, now); break;
            }
            if (riseMask != null)
            {
                if (e.state == "rise")
                {   //climbs up out of the floor
                    float k = 1 - Mathf.Max(0, e.t) / 0.6f;
                    body.transform.position = Coord.ToWorld(e.CX, e.y + e.h + (1 - k) * e.h);
                    riseMask.transform.position = Coord.ToWorld(e.x - 20, e.y - 30);
                }
                else { body.maskInteraction = SpriteMaskInteraction.None; Object.Destroy(riseMask.gameObject); }
            }
            if (e.boss) SyncBoss(e, now);
        }

        void SyncBoss(Enemy e, float now)
        {
            float cx = e.CX, cy = e.CY;
            bool P2 = e.phase == 2;
            //enrage aura
            rage.enabled = P2 && e.state != "sleep";
            if (rage.enabled)
            {
                float r = (e.type == 'K' ? 48 : 40) + Mathf.Sin(now * (e.type == 'N' ? 7 : 8)) * 4;
                rage.transform.position = Coord.ToWorld(cx, cy);
                rage.transform.localScale = Vector3.one * (r * 2 / Cfg.T);
                rage.color = e.type == 'B' ? new Color(1, 59 / 255f, 48 / 255f, .28f) : e.type == 'K' ? new Color(1, 140 / 255f, 50 / 255f, .28f) : new Color(125 / 255f, 1, 138 / 255f, .25f * e.fade);
            }
            //telegraph line red = lunge/dive, yellow = charge
            bool tl = (e.type == 'B' && e.state == "dashTele") || (e.type == 'K' && (e.state == "diveTele" || e.state == "chargeTele"));
            tele.enabled = tl;
            if (tl)
            {
                var col = e.type == 'B' ? Coord.Hex("#ff3b30") : e.state == "chargeTele" ? Coord.Hex("#ffd23a") : Coord.Hex("#ff6a2a");
                col.a = .35f + .35f * Mathf.Sin(now * 30);
                tele.startColor = tele.endColor = col;
                tele.SetPosition(0, Coord.ToWorld(cx, cy)); tele.SetPosition(1, Coord.ToWorld(e.tx, e.ty));
            }
            //burst ring tightening around the stalker
            if (burst != null)
            {
                burst.enabled = e.state == "burstCharge";
                if (burst.enabled)
                {
                    float r = 20 + 60 * Mathf.Max(0, e.t / 0.75f);
                    for (int i = 0; i < 40; i++) { float a = i / 40f * Mathf.PI * 2; burst.SetPosition(i, Coord.ToWorld(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r)); }
                }
            }
            if (e.type == 'N')
            {
                //ground shadow
                shadow.transform.position = Coord.ToWorld(cx, e.y + e.h + 6 - e.bob);
                shadow.color = new Color(0, 0, 0, .35f * e.fade);
                SyncRunes(e);
            }
        }

        //summoning runes on the floor (necromancer minion summon)
        void SyncRunes(Enemy e)
        {
            float k = 1 - Mathf.Max(0, e.t) / (e.phase == 2 ? BOSS3.summonCast2 : BOSS3.summonCast);
            while (runeRings.Count < e.runes.Count)
            {
                var lr = Line("rune", 3, SpriteLib.ShapeMat); lr.loop = true; lr.positionCount = 24; lr.widthMultiplier = 2f / Cfg.T;
                runeRings.Add(lr);
                runeBars.Add(SpriteLib.MakeRenderer("rune beam", go.transform, SpriteLib.Pixel, 3));
            }
            for (int i = 0; i < runeRings.Count; i++)
            {
                bool on = i < e.runes.Count && e.state == "summonCast";
                runeRings[i].enabled = on; runeBars[i].enabled = on;
                if (!on) continue;
                float x = e.runes[i], y = e.floor - 2, rx = 10 + 8 * k, ry = 3 + 2 * k;
                runeRings[i].startColor = runeRings[i].endColor = new Color(125 / 255f, 1, 138 / 255f, .4f + .5f * k);
                for (int j = 0; j < 24; j++) { float a = j / 24f * Mathf.PI * 2; runeRings[i].SetPosition(j, Coord.ToWorld(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry)); }
                runeBars[i].color = new Color(125 / 255f, 1, 138 / 255f, .15f + .25f * k);
                runeBars[i].transform.position = Coord.ToWorld(x, e.floor - 15 * k);
                runeBars[i].transform.localScale = new Vector3(3, Mathf.Max(0.01f, 30 * k), 1);
            }
        }

        void SyncEye(Enemy e, float now)
        {
            float ex = e.CX, ey = e.y + 10;
            float charge = e.state == "charge" ? 1 - e.t / EN.eyeCharge : e.state == "fire" ? 1 : 0;
            body.transform.position = Coord.ToWorld(ex, ey);
            glow.transform.position = Coord.ToWorld(ex, ey);
            glow.enabled = charge > 0;
            glow.color = new Color(200 / 255f, 120 / 255f, 1f, .55f * charge);
            float lx = Mathf.Cos(e.look) * 4, ly = Mathf.Sin(e.look) * 4;
            iris.transform.position = Coord.ToWorld(ex + lx, ey + ly);
            iris.transform.localScale = Vector3.one * (10f / Cfg.T);   // radius 5
            iris.color = e.flash > 0 ? Color.white : charge > 0 ? new Color((150 + 105 * charge) / 255f, (70 + 90 * charge) / 255f, 1f) : Coord.Hex("#7a3fd1");
            pupil.transform.position = Coord.ToWorld(ex + lx * 1.15f, ey + ly * 1.15f);
            pupil.transform.localScale = Vector3.one * (Mathf.Max(0.2f, 2 * (2.2f - charge)) / Cfg.T);
            pupil.enabled = 2.2f - charge > 0.1f;

            Vector3 a = Coord.ToWorld(ex, ey), b = Coord.ToWorld(ex + Mathf.Cos(e.aim) * e.len, ey + Mathf.Sin(e.aim) * e.len);
            //aim line while charging: faint while tracking, flashing once it locks
            aimLine.enabled = e.state == "charge";
            if (aimLine.enabled)
            {
                bool locked = e.t <= EN.eyeLock;
                var c = locked ? new Color(1, 120 / 255f, 1, .55f + .45f * Mathf.Sin(now * 45)) : new Color(200 / 255f, 150 / 255f, 1, .12f + .4f * charge);
                aimLine.startColor = aimLine.endColor = c;
                aimLine.widthMultiplier = (locked ? 2.5f : 1f) / Cfg.T;
                aimLine.SetPosition(0, a); aimLine.SetPosition(1, b);
            }
            bool fire = e.state == "fire";
            float fl = .8f + .2f * Mathf.Sin(now * 80);
            var cols = new[] { new Color(190 / 255f, 110 / 255f, 1, .35f * fl), new Color(230 / 255f, 190 / 255f, 1, .8f * fl), Color.white };
            for (int i = 0; i < 3; i++)
            {
                beam[i].enabled = fire;
                if (!fire) continue;
                beam[i].startColor = beam[i].endColor = cols[i];
                beam[i].SetPosition(0, a); beam[i].SetPosition(1, b);
            }
        }
    }
}
