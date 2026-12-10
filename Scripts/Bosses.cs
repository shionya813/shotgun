using System.Collections.Generic;
using UnityEngine;

namespace Shotgun
{
    public static class BOSS   // The Grave Stalker
    {
        public const string name = "The Grave Stalker";
        public const float hp = 130, dashSpeed = 740, dashTime = 0.48f, dashTele = 0.65f, comboWind = 0.45f;
        public const int comboHits = 2, fanCount = 5;
        public const float fanSpread = 0.9f, spitSpeed = 370;
        public const float dashSpeed2 = 900, dashTele2 = 0.38f, dashChainTele = 0.26f, comboWind2 = 0.24f;
        public const int dashChain2 = 3, comboHits2 = 4, fanCount2 = 9, fanVolleys2 = 3, burstCount = 20, burstRings = 2;
        public const float burstSpeed = 260, recover2 = 0.3f, enragedDefense = 0.5f, parryStun = 1.4f, idle = 0.8f, idle2 = 0.25f;
        public const int parryDamage = 6;
    }
    public static class BOSS2   // Evil Bird
    {
        public const string name = "Evil Bird";
        public const float hp = 140, diveTele = 0.7f, diveSpeed = 820, stuckTime = 0.75f;
        public const float chargeTele = 0.6f, chargeSpeed = 880, chargeTele2 = 0.4f, chargeSpeed2 = 1040, chargeOvershoot = 140;
        public const int hoverRows = 8, mineCount = 4, featherCount = 5;
        public const float mineFuse = 1.6f, mineRadius = 64, runSpeed = 340, featherSpread = 0.8f, featherSpeed = 380, idle = 0.9f;
        public const float diveTele2 = 0.45f, diveSpeed2 = 980, chainTele = 0.3f, runSpeed2 = 440, idle2 = 0.4f;
        public const int diveChain2 = 2, impactMines2 = 2, mineCount2 = 7, featherVolleys2 = 2;
        public const float parryStun = 1.4f, enragedDefense = 0.5f;
        public const int parryDamage = 6;
    }
    public static class BOSS3   // The Necromancer
    {
        public const string name = "The Necromancer";
        public const float hp = 200, glideSpeed = 95, summonCast = 0.9f, archerChance = 0.4f;
        public const int summonCount = 3, summonCap = 7, homingCount = 3, acidFlasks = 1;
        public const float homingCast = 0.7f, orbSpeed = 190, orbTurn = 2.4f, orbLife = 4.5f;
        public const float acidCast = 0.55f, puddleLife = 5, puddleWidth = 84, blinkChance = 0.25f, idle = 1.0f, chaseBlinkAfter = 1.5f;
        public const float summonCast2 = 0.7f, blinkChance2 = 0.45f, idle2 = 0.55f, enragedDefense = 0.5f;
        public const int summonCount2 = 5, summonCap2 = 10, homingCount2 = 5, acidFlasks2 = 3;
        public const float poisonTick = 1.0f, poisonFirst = 0.5f, poisonLinger = 1.5f;
    }

    public class Mine { public float x, y, vy, fuse, max, r; public string state; public MineView view; }
    public class Orb { public float x, y, vx, vy, life; public SpriteRenderer view; }
    public class Flask { public float x, y, vx, vy, g, spin; public SpriteRenderer view; }
    public class Puddle { public float x, y, w, life, max; public SpriteRenderer view; public SpriteRenderer[] bubbles; }

    public partial class Monsters
    {
        public readonly List<Mine> mines = new List<Mine>();
        public readonly List<Orb> orbs = new List<Orb>();
        public readonly List<Flask> flasks = new List<Flask>();
        public readonly List<Puddle> puddles = new List<Puddle>();

        ArenaJson A => L.src.arena;

        Enemy MakeBoss(Spawn sp)
        {
            const float T = Cfg.T;
            if (!L.HasArena) return null;
            if (sp.type == 'B')
            {
                float floor = (sp.ty + 1) * T;
                return new Enemy { type = 'B', boss = true, name = BOSS.name, maxHp = BOSS.hp, x = sp.tx * T - 6, y = floor - 56, w = 44, h = 56,
                    hp = BOSS.hp, floor = floor, state = "sleep", dir = -1 };
            }
            if (sp.type == 'N')
            {
                float floor = A.floorRow * T;
                return new Enemy { type = 'N', boss = true, name = BOSS3.name, maxHp = BOSS3.hp, x = sp.tx * T, y = floor - 52, w = 30, h = 46,
                    hp = BOSS3.hp, floor = floor, state = "sleep", dir = -1, goalX = sp.tx * T, fade = 1 };
            }
            // K
            return new Enemy { type = 'K', boss = true, name = BOSS2.name, maxHp = BOSS2.hp, x = sp.tx * T - 10, y = sp.ty * T, w = 52, h = 40,
                hp = BOSS2.hp, floor = A.floorRow * T, state = "sleep", dir = -1 };
        }

        // Called when the hunter dies: the boss (if still alive) starts over, hazards and summons vanish
        public void OnDeathRespawn()
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (!e.boss || !e.alive) continue;
                var sp = L.spawns.Find(s => s.type == e.type);
                if (e.snd != null) e.snd.Stop();
                e.view?.Destroy();
                var n = MakeBoss(sp);
                n.view = new EnemyView(n, root);
                enemies[i] = n;
            }
            if (!enemies.Exists(e => e.boss && !e.alive)) g.SetGate(false);
            ClearShots();
            for (int i = enemies.Count - 1; i >= 0; i--)
                if (enemies[i].summon) { enemies[i].view?.Destroy(); enemies.RemoveAt(i); }   // summoned minions vanish
        }

        void ClearHazards()
        {
            foreach (var m in mines) m.view?.Destroy(); mines.Clear();
            foreach (var o in orbs) if (o.view != null) Object.Destroy(o.view.gameObject); orbs.Clear();
            foreach (var f in flasks) if (f.view != null) Object.Destroy(f.view.gameObject); flasks.Clear();
            foreach (var pd in puddles) if (pd.view != null) Object.Destroy(pd.view.gameObject); puddles.Clear();
            P.poisonT = 0;
        }

        void WakeBoss(Enemy e, string music, string label, float shake)
        {
            g.SetGate(true); g.bossAwake = true; P.shake = shake;
            g.sfx.PlayMusic(music, false);   // straight from the level music into the boss theme
            g.fx.Text(label.ToUpperInvariant(), e.CX, e.y - 16, -25, 1.6f);
        }

        void Enrage(Enemy e)
        {
            e.phase = 2; P.shake = 14;
            g.fx.Text("ENRAGED", e.CX, e.y - 16, -30, 1.2f); g.sfx.Play("enrage");
        }

        void OnBossDeath(Enemy e)
        {
            P.shake = 20; g.bossAwake = false; g.goalOn = true;
            foreach (var b in bullets) DestroyBullet(b); bullets.Clear();
            foreach (var m in mines) m.view?.Destroy(); mines.Clear();
            g.LevelMusic(true);   // boss theme off, level music back
            if (e.type == 'N')
            {
                foreach (var o in orbs) if (o.view != null) Object.Destroy(o.view.gameObject); orbs.Clear();
                foreach (var f in flasks) if (f.view != null) Object.Destroy(f.view.gameObject); flasks.Clear();
                foreach (var pd in puddles) if (pd.view != null) Object.Destroy(pd.view.gameObject); puddles.Clear();
                foreach (var m in enemies)
                    if (m.summon && m.alive)
                    {
                        m.alive = false; m.view?.SetVisible(false);
                        for (int q = 0; q < 8; q++) g.fx.Spark(m.CX, m.CY, Hex("#e8e2c8"));
                    }
            }
            string txt = e.type == 'K' ? "EVIL BIRD FALLS" : e.type == 'N' ? "THE NECROMANCER FALLS" : "THE STALKER FALLS";
            g.fx.Text(txt, e.CX, e.y - 10, -20, 2.2f);
            var goal = L.goal;
            for (int j = 0; j < 30; j++) g.fx.Spark(goal.x + 16, goal.y + 10, Hex(j % 2 == 1 ? "#7be0a8" : "#ffd27a"));
            g.ShowFlag();
        }

        bool Overlap(float x, float y, float w, float h) => P.x + P.w > x && P.x < x + w && P.y + P.h > y && P.y < y + h;

        // evil bird stun timer when parrying it
        void ParryBoss(Enemy e)
        {
            bool bird = e.type == 'K';
            float away = Sign(e.CX - P.CX); if (away == 0) away = -e.dir;
            e.state = "stunned"; e.t = bird ? BOSS2.parryStun : BOSS.parryStun;
            e.vx = away * (bird ? 200 : 340); e.vy = bird ? 0 : -260; e.hitDone = true; e.chain = 0;
            int dmg = bird ? BOSS2.parryDamage : BOSS.parryDamage;
            for (int i = 0; i < dmg && e.alive; i++) HurtEnemy(e, away);
            float cx = (e.CX + P.CX) / 2, cy = (e.CY + P.y + P.h / 2) / 2;
            for (int i = 0; i < 20; i++) g.fx.Spark(cx, cy, i % 2 == 1 ? Hex("#ffd27a") : Color.white);
            g.fx.Text("PARRY", cx, cy - 16, -50, .8f); g.sfx.Play("parry");
            ParryHeal(cx, cy);
            P.vx = -away * 180; P.shake = Mathf.Max(P.shake, 12); g.freeze = 0.12f;
        }

        //grave stalker attacks
        // Lunge dash (red line, then it hurls itself at you, even into the air), claw combo, spit fan;
        // enraged: faster, chained lunges, longer combos, more spit, and a double ring burst.
        void StalkerPick(Enemy e)
        {
            bool P2 = e.phase == 2;
            float d = Mathf.Abs(P.CX - e.CX);
            var opts = new List<string> { "dash", "dash", "fan" };
            if (d < 160) opts.AddRange(new[] { "combo", "combo", "combo" });
            if (P2) opts.AddRange(new[] { "burst", "dash" });
            if (opts.Exists(o => o != e.last)) opts.RemoveAll(o => o == e.last);
            string a = opts[Random.Range(0, opts.Count)];
            e.last = a;
            if (a == "dash") { e.state = "dashTele"; e.t = P2 ? BOSS.dashTele2 : BOSS.dashTele; e.chain = P2 ? BOSS.dashChain2 : 1; }
            if (a == "combo") { e.state = "comboWind"; e.t = P2 ? BOSS.comboWind2 : BOSS.comboWind; e.combo = 0; }
            if (a == "fan") { e.state = "fanCharge"; e.t = P2 ? 0.45f : 0.6f; e.volley = P2 ? BOSS.fanVolleys2 : 1; }
            if (a == "burst") { e.state = "burstCharge"; e.t = 0.75f; e.rings = BOSS.burstRings; }
        }
        void BossSpit(float x, float y, float a, float sp)
        {
            var b = AddBullet(x, y, Mathf.Cos(a) * sp, Mathf.Sin(a) * sp, 5, "");
            b.boss = true; ColorBullet(b);
            g.sfx.Play("enemyShot", x, y);
        }

        void UpdateStalker(Enemy e, float dt)
        {
            const float T = Cfg.T;
            bool P2 = e.phase == 2;
            float pcx = P.CX, pcy = P.y + P.h / 2, ecx = e.CX;
            System.Action face = () => { e.dir = pcx < ecx ? -1 : 1; };
            bool wasGrounded = e.y + e.h >= e.floor - 0.5f;
            e.t -= dt;
            switch (e.state)
            {
                case "sleep":
                    if (pcx > (A.left + 3) * T) { e.state = "roar"; e.t = 1.2f; WakeBoss(e, "stalker", BOSS.name, 14); face(); }
                    break;
                case "roar": e.vx = Approach(e.vx, 0, 900 * dt); if (e.t <= 0) { e.state = "idle"; e.t = 0.4f; } break;
                case "idle":
                    face(); e.vx = Approach(e.vx, Mathf.Abs(pcx - ecx) > 100 ? e.dir * 80 : 0, 600 * dt);
                    if (e.t <= 0 && wasGrounded) StalkerPick(e);
                    break;
                case "dashTele":
                    e.vx = Approach(e.vx, 0, 1200 * dt);
                    if (e.t > 0.18f) { e.tx = pcx; e.ty = pcy; face(); }   // stops tracking just before it leaps: dodge late
                    if (e.t <= 0)
                    {
                        float dx = e.tx - ecx, dy = e.ty - e.CY, l = Hypot(dx, dy); if (l == 0) l = 1;
                        float sp = P2 ? BOSS.dashSpeed2 : BOSS.dashSpeed;
                        e.vx = dx / l * sp; e.vy = dy / l * sp;
                        e.state = "dash"; e.t = BOSS.dashTime; e.hitDone = false; P.shake = 6;
                        g.sfx.Stop(e.snd); e.snd = g.sfx.Play("charge", e.CX, e.CY);   // each lunge cuts off the last one's sound
                    }
                    break;
                case "dash":
                    g.fx.SpriteGhost(e.view.BodySprite(e, true), e.CX, e.y + e.h, e.dir, Hex("#ff5a46"), .22f, 1f);
                    if (!e.hitDone && Overlap(e.x + 4, e.y + 6, e.w - 8, e.h - 6))
                    {
                        if (P.swingT > 0 && SwingCatches(e, 14)) { ParryBoss(e); break; }   // blade up at the moment of impact
                        e.hitDone = true; P.Hurt(Sign(e.vx) != 0 ? Sign(e.vx) : e.dir);
                    }
                    if (e.t <= 0)
                    {
                        e.vx *= 0.25f; e.vy = Mathf.Min(0, e.vy) * 0.2f;
                        if (--e.chain > 0) { e.state = "dashTele"; e.t = BOSS.dashChainTele; }   // enraged: lunge again
                        else { e.state = "recover"; e.t = P2 ? BOSS.recover2 : 0.65f; }
                    }
                    break;
                case "stunned": e.vx = Approach(e.vx, 0, 500 * dt); if (e.t <= 0) { e.state = "idle"; e.t = 0.3f; } break;
                case "recover": e.vx = Approach(e.vx, 0, 700 * dt); if (e.t <= 0) { e.state = "idle"; e.t = P2 ? BOSS.idle2 : BOSS.idle; } break;
                case "comboWind":
                    e.vx = Approach(e.vx, 0, 1400 * dt);
                    if (e.t <= 0) { e.state = "comboSlash"; e.t = 0.2f; e.vx = e.dir * 480; e.hitDone = false; g.sfx.Play("smack", ecx, e.CY); }
                    break;
                case "comboSlash":
                {
                    float hx = e.dir > 0 ? e.x + e.w - 8 : e.x - 50;
                    if (!e.hitDone && Overlap(hx, e.y + 4, 58, 52)) { e.hitDone = true; P.Hurt(e.dir); }
                    if (e.t <= 0)
                    {
                        e.combo++;
                        if (e.combo < (P2 ? BOSS.comboHits2 : BOSS.comboHits)) { face(); e.state = "comboWind"; e.t = 0.24f; }
                        else { e.state = "recover"; e.t = P2 ? BOSS.recover2 : 0.6f; }
                    }
                    break;
                }
                case "fanCharge":
                    face(); e.vx = Approach(e.vx, 0, 1200 * dt);
                    if (e.t <= 0)
                    {
                        float mx = ecx + e.dir * 20, my = e.y + 16; int n = P2 ? BOSS.fanCount2 : BOSS.fanCount;
                        float bs = Mathf.Atan2(pcy - my, pcx - mx);
                        for (int i = 0; i < n; i++) BossSpit(mx, my, bs + (i / (float)(n - 1) - 0.5f) * BOSS.fanSpread, BOSS.spitSpeed);
                        P.shake = 4;
                        if (--e.volley > 0) e.t = 0.38f; else { e.state = "idle"; e.t = P2 ? BOSS.idle2 : BOSS.idle; }
                    }
                    break;
                case "burstCharge":
                    e.vx = Approach(e.vx, 0, 1200 * dt);
                    if (e.t <= 0)
                    {
                        float off = Random.value * Mathf.PI;
                        for (int i = 0; i < BOSS.burstCount; i++) BossSpit(ecx, e.CY, off + i / (float)BOSS.burstCount * Mathf.PI * 2, BOSS.burstSpeed);
                        P.shake = 8;
                        if (--e.rings > 0) e.t = 0.32f; else { e.state = "recover"; e.t = BOSS.recover2; }
                    }
                    break;
            }
            // Motion: gravity except mid-dash, kept inside the arena
            if (e.state != "dash") e.vy += Cfg.gravity * dt;
            e.x += e.vx * dt; e.y += e.vy * dt;
            float L0 = A.left * T, R0 = (A.right + 1) * T - e.w;
            if (e.x < L0) { e.x = L0; e.vx = 0; }
            if (e.x > R0) { e.x = R0; e.vx = 0; }
            if (e.y < 3 * T) { e.y = 3 * T; e.vy = Mathf.Max(0, e.vy); }
            if (e.y + e.h > e.floor)
            {
                if (!wasGrounded && e.vy > 400) { P.shake = Mathf.Max(P.shake, 7); for (int i = 0; i < 10; i++) g.fx.Spark(ecx, e.floor - 2, Hex("#8a8f9c")); }
                e.y = e.floor - e.h; e.vy = 0;
            }
            e.walk = Mathf.Abs(e.vx) > 20 && e.y + e.h >= e.floor - 0.5f ? e.walk + Mathf.Abs(e.vx) * dt * 0.05f : 0;
            // Enrage at half health
            if (e.phase == 1 && e.state != "sleep" && e.hp <= BOSS.hp / 2) { Enrage(e); e.state = "roar"; e.t = 0.9f; }
        }

        // ======================= EVIL BIRD =======================
        // Dive (red line; slams the floor and gets stuck), charge (yellow line; straight at you), bombing run
        // dropping mines, feather fan. Enraged: chained faster dives that drop mines on impact, longer runs.
        void BirdPick(Enemy e)
        {
            const float T = Cfg.T;
            bool P2 = e.phase == 2;
            var opts = new List<string> { "dive", "dive", "charge", "charge", "mines", "feathers" };
            if (P2) opts.AddRange(new[] { "dive", "charge", "mines" });
            if (opts.Exists(o => o != e.last)) opts.RemoveAll(o => o == e.last);
            string a = opts[Random.Range(0, opts.Count)]; e.last = a;
            float ecx = e.CX, mid = (A.left + A.right + 1) / 2f * T;
            if (a == "dive") { e.state = "diveTele"; e.t = P2 ? BOSS2.diveTele2 : BOSS2.diveTele; e.chain = P2 ? BOSS2.diveChain2 : 1; }
            if (a == "charge") { e.state = "chargeTele"; e.t = P2 ? BOSS2.chargeTele2 : BOSS2.chargeTele; e.chain = 1; }
            if (a == "mines")
            {
                e.state = "bombRun"; e.left = P2 ? BOSS2.mineCount2 : BOSS2.mineCount; e.dropT = 0.25f;
                e.runTo = ecx < mid ? (A.right - 1) * T : (A.left + 2) * T;
            }
            if (a == "feathers") { e.state = "featherCharge"; e.t = 0.5f; e.volley = P2 ? BOSS2.featherVolleys2 : 1; }
        }

        void UpdateBird(Enemy e, float dt)
        {
            const float T = Cfg.T;
            bool P2 = e.phase == 2; float now = Now;
            float pcx = P.CX, pcy = P.y + P.h / 2, ecx = e.CX, ecy = e.CY;
            float hoverY = (A.floorRow - BOSS2.hoverRows) * T;
            System.Action<float, float, float> flyTo = (tx, ty, sp) =>
            {
                float dx = tx - ecx, dy = ty - ecy, l = Hypot(dx, dy), k = Mathf.Min(1, l / 50);
                e.vx = Approach(e.vx, l > 0 ? dx / l * sp * k : 0, 1000 * dt); e.vy = Approach(e.vy, l > 0 ? dy / l * sp * k : 0, 1000 * dt);
            };
            e.t -= dt;
            e.flap += dt * (e.state == "dive" || e.state == "charge" || e.state == "stuck" || e.state == "stunned" ? 0 : 9);
            switch (e.state)
            {
                case "sleep":
                    e.vx = 0; e.vy = Mathf.Sin(now * 2) * 18;
                    if (pcx > (A.left + 3) * T)
                    {
                        e.state = "roar"; e.t = 1.2f; e.dir = pcx < ecx ? -1 : 1;
                        if (!g.bossIntroPlayed) { g.bossIntroPlayed = true; g.sfx.Play("birdIntro"); }
                        WakeBoss(e, "evilBird", BOSS2.name, 14);
                    }
                    break;
                case "roar": e.vx = Approach(e.vx, 0, 900 * dt); e.vy = Approach(e.vy, 0, 900 * dt); if (e.t <= 0) { e.state = "idle"; e.t = 0.5f; } break;
                case "idle":
                    e.dir = pcx < ecx ? -1 : 1;
                    flyTo(pcx + Mathf.Sin(now * 1.3f) * 130, hoverY + Mathf.Sin(now * 2.1f) * 16, 260);
                    if (e.t <= 0) BirdPick(e);
                    break;
                case "diveTele":
                    e.vx = Approach(e.vx, 0, 900 * dt); e.vy = Approach(e.vy, -60, 900 * dt);
                    // aims at the floor directly under you, so it slams the ground whether you're standing or in the air
                    if (e.t > 0.18f) { e.tx = pcx; e.ty = e.floor; e.dir = pcx < ecx ? -1 : 1; }
                    if (e.t <= 0)
                    {
                        float dx = e.tx - ecx, dy = Mathf.Max(40, e.ty - (e.y + e.h)), l = Hypot(dx, dy); if (l == 0) l = 1;
                        float sp = P2 ? BOSS2.diveSpeed2 : BOSS2.diveSpeed;
                        e.vx = dx / l * sp; e.vy = dy / l * sp; e.state = "dive"; e.t = 3; e.hitDone = false; P.shake = 5;
                        g.sfx.Stop(e.snd); e.snd = g.sfx.Play("birdDive", ecx, ecy);   // a new dive cuts off the last screech
                    }
                    break;
                case "dive":
                case "charge":
                    g.fx.SpriteGhost(e.view.BodySprite(e, true), e.CX, e.CY, e.dir, Hex("#ff9a3d"), .2f, 1f);
                    if (!e.hitDone && Overlap(e.x + 6, e.y + 4, e.w - 12, e.h - 4))
                    {
                        if (P.swingT > 0 && SwingCatches(e, 14)) { ParryBoss(e); break; }
                        e.hitDone = true; P.Hurt(Sign(e.vx) != 0 ? Sign(e.vx) : e.dir);
                    }
                    if (e.t <= 0)
                    {
                        if (e.state == "dive") { e.state = "rise"; e.vx *= .3f; e.vy = 0; }
                        else { e.state = "rise"; e.vx *= .25f; e.vy *= .25f; }
                    }
                    break;
                case "chargeTele":
                    // hangs back, wings spread; a yellow line tracks you until just before it launches
                    e.vx = Approach(e.vx, 0, 900 * dt); e.vy = Approach(e.vy, 0, 900 * dt);
                    if (e.t > 0.18f) { e.tx = pcx; e.ty = pcy; e.dir = pcx < ecx ? -1 : 1; }
                    if (e.t <= 0)
                    {
                        float dx = e.tx - ecx, dy = e.ty - ecy, l = Hypot(dx, dy); if (l == 0) l = 1;
                        float sp = P2 ? BOSS2.chargeSpeed2 : BOSS2.chargeSpeed;
                        e.vx = dx / l * sp; e.vy = dy / l * sp; e.state = "charge"; e.t = (l + BOSS2.chargeOvershoot) / sp; e.hitDone = false; P.shake = 5;
                        g.sfx.Stop(e.snd); e.snd = g.sfx.Play("birdDive", ecx, ecy);
                    }
                    break;
                case "stuck": e.vx = 0; e.vy = 0; if (e.t <= 0) e.state = "rise"; break;
                case "stunned": e.vx = Approach(e.vx, 0, 500 * dt); e.vy += Cfg.gravity * dt; if (e.t <= 0) { e.state = "rise"; e.chain = 0; } break;
                case "rise":
                    flyTo(ecx + (pcx - ecx) * 0.3f, hoverY, 440);
                    if (Mathf.Abs(ecy - hoverY) < 14)
                    {
                        if (--e.chain > 0) { e.state = "diveTele"; e.t = BOSS2.chainTele; }
                        else { e.state = "idle"; e.t = P2 ? BOSS2.idle2 : BOSS2.idle; }
                    }
                    break;
                case "bombRun":
                {
                    float sp = P2 ? BOSS2.runSpeed2 : BOSS2.runSpeed, dx = e.runTo - ecx;
                    if (dx != 0) e.dir = (int)Sign(dx);
                    flyTo(e.runTo, hoverY - 20, sp);
                    e.dropT -= dt;
                    if (e.left > 0 && e.dropT <= 0)
                    {
                        DropMine(ecx, e.y + e.h, false); e.left--;
                        e.dropT = Mathf.Abs((A.right - A.left - 3) * T) / sp / ((P2 ? BOSS2.mineCount2 : BOSS2.mineCount) + 0.5f);
                    }
                    if (Mathf.Abs(dx) < 24) { e.state = "idle"; e.t = P2 ? BOSS2.idle2 : BOSS2.idle; }
                    break;
                }
                case "featherCharge":
                    e.dir = pcx < ecx ? -1 : 1; e.vx = Approach(e.vx, 0, 900 * dt); e.vy = Approach(e.vy, 0, 900 * dt);
                    if (e.t <= 0)
                    {
                        float mx = ecx + e.dir * 18, my = ecy, bs = Mathf.Atan2(pcy - my, pcx - mx);
                        for (int i = 0; i < BOSS2.featherCount; i++)
                        {
                            float a = bs + (i / (float)(BOSS2.featherCount - 1) - 0.5f) * BOSS2.featherSpread;
                            AddBullet(mx, my, Mathf.Cos(a) * BOSS2.featherSpeed, Mathf.Sin(a) * BOSS2.featherSpeed, 4, "feather");
                        }
                        g.sfx.Play("enemyShot", mx, my);
                        P.shake = 3;
                        if (--e.volley > 0) e.t = 0.35f; else { e.state = "idle"; e.t = P2 ? BOSS2.idle2 : BOSS2.idle; }
                    }
                    break;
            }
            e.x += e.vx * dt; e.y += e.vy * dt;
            float L0 = A.left * T, R0 = (A.right + 1) * T - e.w;
            if (e.x < L0) { e.x = L0; e.vx = 0; if (e.state == "dive" || e.state == "charge") { e.state = "rise"; e.vy = 0; } }
            if (e.x > R0) { e.x = R0; e.vx = 0; if (e.state == "dive" || e.state == "charge") { e.state = "rise"; e.vy = 0; } }
            if (e.y < 2 * T) { e.y = 2 * T; e.vy = Mathf.Max(0, e.vy); }
            if (e.y + e.h >= e.floor)
            {
                e.y = e.floor - e.h;
                if (e.state == "dive")
                {   // slams into the floor
                    e.state = "stuck"; e.t = BOSS2.stuckTime; e.vx = 0; e.vy = 0; P.shake = Mathf.Max(P.shake, 10);
                    for (int i = 0; i < 14; i++) g.fx.Spark(e.CX, e.floor - 2, Hex("#8a8f9c"));
                    if (P2) for (int i = 0; i < BOSS2.impactMines2; i++) DropMine(e.CX + (i % 2 == 1 ? 1 : -1) * (70 + 40 * (i / 2)), e.floor - 6, true);
                }
                else { if (e.state == "charge") { e.state = "rise"; e.vx *= .3f; } e.vy = Mathf.Min(0, e.vy); }
            }
            if (e.phase == 1 && e.state != "sleep" && e.hp <= BOSS2.hp / 2)
            {
                Enrage(e);
                if (e.state != "stunned") { e.state = "roar"; e.t = 0.9f; }
            }
        }

        // ---------------- mines ----------------
        // They fall, land and arm. The ring shows the blast radius; when the fuse runs out, boom. Shooting one sets it off.
        void DropMine(float x, float y, bool armed)
        {
            var m = new Mine { x = x, y = y, state = armed ? "armed" : "fall", fuse = BOSS2.mineFuse, max = BOSS2.mineFuse, r = BOSS2.mineRadius };
            m.view = new MineView(root);
            mines.Add(m);
        }
        void UpdateMines(float dt)
        {
            const float T = Cfg.T;
            for (int i = mines.Count - 1; i >= 0; i--)
            {
                var m = mines[i];
                bool gone = false;
                if (m.state == "fall")
                {
                    m.vy = Mathf.Min(m.vy + Cfg.gravity * dt, 900); m.y += m.vy * dt;
                    int ty = Mathf.FloorToInt((m.y + 6) / T);
                    if (L.Solid(Mathf.FloorToInt(m.x / T), ty)) { m.y = ty * T - 6; m.state = "armed"; }
                    if (m.y > L.H * T) gone = true;
                }
                else
                {
                    m.fuse -= dt;
                    if (m.fuse <= 0)
                    {
                        for (int k = 0; k < 26; k++)
                        {
                            float a = k / 26f * Mathf.PI * 2;
                            g.fx.Square(m.x, m.y, Mathf.Cos(a) * m.r * 4, Mathf.Sin(a) * m.r * 4, .3f, Hex(k % 2 == 1 ? "#ff9a3d" : "#ffd27a"), 4);
                        }
                        P.shake = Mathf.Max(P.shake, 7);
                        g.sfx.Play("mineExplode", m.x, m.y);
                        float pcx = P.CX, pcy = P.y + P.h / 2;
                        if (Hypot(pcx - m.x, pcy - m.y) < m.r + 10) P.Hurt(Sign(pcx - m.x) != 0 ? Sign(pcx - m.x) : 1);
                        gone = true;
                    }
                }
                if (gone) { m.view?.Destroy(); mines.RemoveAt(i); }
            }
        }

        // ======================= THE NECROMANCER =======================
        // Glides and blinks around its arena (and up onto your platform if you camp there). Summons skeletons,
        // fires homing skulls (cut them with the sword to heal), throws acid flasks that leave poison puddles.
        int AliveSummons() { int n = 0; foreach (var m in enemies) if (m.summon && m.alive) n++; return n; }

        void NecroPick(Enemy e)
        {
            const float T = Cfg.T;
            bool P2 = e.phase == 2; int alive = AliveSummons(), cap = P2 ? BOSS3.summonCap2 : BOSS3.summonCap;
            var opts = new List<string> { "homing", "acid", "acid", "homing" };
            if (alive < cap) opts.AddRange(new[] { "summon", "summon" });
            if (opts.Exists(o => o != e.last)) opts.RemoveAll(o => o == e.last);
            string a = opts[Random.Range(0, opts.Count)]; e.last = a;
            if (a == "summon")
            {
                e.state = "summonCast"; e.t = P2 ? BOSS3.summonCast2 : BOSS3.summonCast; g.sfx.Play("summon");
                int n = Mathf.Min(cap - alive, P2 ? BOSS3.summonCount2 : BOSS3.summonCount); float pcx = P.CX;
                e.runes.Clear();
                for (int i = 0; i < n; i++)
                {
                    float x; int tries = 0;
                    do { x = (A.left + 1.5f + Random.value * (A.right - A.left - 2)) * T; } while (Mathf.Abs(x - pcx) < 110 && ++tries < 12);
                    e.runes.Add(x);
                }
            }
            if (a == "homing") { e.state = "homingCast"; e.t = BOSS3.homingCast; }
            if (a == "acid") { e.state = "acidCast"; e.t = BOSS3.acidCast; }
        }

        void SpawnMinion(float x, float floorY, bool archer)
        {
            float w = archer ? 16 : 18, h = archer ? 26 : 24;
            var m = new Enemy { type = archer ? 'A' : 'Z', summon = true, x = x - w / 2, y = floorY - h, w = w, h = h, grounded = true,
                hp = archer ? EN.archerHp : EN.runnerHp, state = "rise", t = 0.6f, dir = 1, shootT = 1 + Random.value };
            m.view = new EnemyView(m, root);
            enemies.Add(m);
        }

        void UpdateNecro(Enemy e, float dt)
        {
            const float T = Cfg.T;
            bool P2 = e.phase == 2; float now = Now;
            float pcx = P.CX, ecx = e.CX;
            float staffX = ecx + e.dir * 14, staffY = e.y + 2;
            e.t -= dt; e.bob = Mathf.Sin(now * 2.2f) * 3;
            System.Action<float> glideTo = sp => { e.vx = Approach(e.vx, Sign(e.goalX - ecx) * (Mathf.Abs(e.goalX - ecx) > 8 ? sp : 0), 400 * dt); };
            System.Action newGoal = () =>
            {
                float l = e.plat != null ? e.plat.l + 4 : (A.left + 2) * T, r = e.plat != null ? e.plat.r - 4 : (A.right - 1) * T;
                e.goalX = l + Random.value * Mathf.Max(1, r - l);
            };
            // Which platform (if any) is the hunter standing on, above the arena floor?
            Plat pPlat = P.grounded && P.y + P.h < e.floor - 4 ? PlatformAt(pcx, P.y + P.h) : null;
            e.campT = pPlat != null && (e.plat == null || e.plat.top != pPlat.top || e.plat.l != pPlat.l) ? e.campT + dt : 0;
            if (e.state != "sleep" && e.state != "blinkOut") e.dir = pcx < ecx ? -1 : 1;
            switch (e.state)
            {
                case "sleep":
                    if (pcx > (A.left + 3) * T) { e.state = "wake"; e.t = 1.2f; WakeBoss(e, "necro", BOSS3.name, 12); }
                    break;
                case "wake": if (e.t <= 0) { e.state = "idle"; e.t = 0.6f; newGoal(); } break;
                case "idle":
                    glideTo(BOSS3.glideSpeed);
                    if (Mathf.Abs(e.goalX - ecx) < 10) newGoal();
                    if (e.t <= 0)
                    {
                        if (e.campT > BOSS3.chaseBlinkAfter || Random.value < (P2 ? BOSS3.blinkChance2 : BOSS3.blinkChance)) { e.state = "blinkOut"; e.t = 0.35f; }
                        else NecroPick(e);
                    }
                    break;
                case "blinkOut":
                    e.vx = 0; e.fade = Mathf.Max(0, e.t / 0.35f);
                    if (e.t <= 0)
                    {
                        float x; int tries = 0;
                        if (pPlat != null && pPlat.r - pPlat.l >= 3 * T)
                        {   // you're up on a platform: it appears up there with you, at the end farthest from you
                            e.plat = pPlat;
                            x = pcx - pPlat.l > pPlat.r - pcx ? pPlat.l + e.w / 2 + 2 : pPlat.r - e.w / 2 - 2;
                        }
                        else
                        {   // back down to the arena floor, somewhere away from you
                            e.plat = null;
                            do { x = (A.left + 2 + Random.value * (A.right - A.left - 4)) * T; } while (Mathf.Abs(x - pcx) < 200 && ++tries < 15);
                        }
                        e.campT = 0;
                        e.x = x - e.w / 2; e.goalX = x; e.state = "blinkIn"; e.t = 0.35f;
                        for (int i = 0; i < 14; i++) g.fx.Spark(x, e.CY, Hex("#7dff8a"));
                    }
                    break;
                case "blinkIn": e.vx = 0; e.fade = 1 - Mathf.Max(0, e.t / 0.35f); if (e.t <= 0) { e.fade = 1; e.state = "idle"; e.t = 0.3f; } break;
                case "summonCast":
                    e.vx = Approach(e.vx, 0, 600 * dt);
                    if (e.t <= 0)
                    {
                        foreach (float x in e.runes) SpawnMinion(x, A.floorRow * T, Random.value < BOSS3.archerChance);
                        e.runes.Clear(); e.state = "idle"; e.t = P2 ? BOSS3.idle2 : BOSS3.idle;
                    }
                    break;
                case "homingCast":
                    e.vx = Approach(e.vx, 0, 600 * dt);
                    if (e.t <= 0)
                    {
                        int n = P2 ? BOSS3.homingCount2 : BOSS3.homingCount;
                        for (int i = 0; i < n; i++)
                        {
                            float a = -Mathf.PI / 2 + (i / (float)Mathf.Max(1, n - 1) - 0.5f) * 2.2f;   // fan out upward, then curve in
                            var o = new Orb { x = staffX, y = staffY, vx = Mathf.Cos(a) * BOSS3.orbSpeed, vy = Mathf.Sin(a) * BOSS3.orbSpeed, life = BOSS3.orbLife };
                            o.view = SpriteLib.MakeRenderer("skull", root, SpriteLib.Get("orb"), 15);
                            orbs.Add(o);
                        }
                        g.sfx.Play("enemyShot", staffX, staffY);
                        P.shake = 4; e.state = "idle"; e.t = P2 ? BOSS3.idle2 : BOSS3.idle;
                    }
                    break;
                case "acidCast":
                    e.vx = Approach(e.vx, 0, 600 * dt);
                    if (e.t <= 0)
                    {
                        int n = P2 ? BOSS3.acidFlasks2 : BOSS3.acidFlasks; const float gr = 1400;
                        for (int i = 0; i < n; i++)
                        {
                            float tx = pcx + (i - (n - 1) / 2f) * 70 + P.vx * 0.4f, tt = 0.85f + i * 0.08f;   // leads you a little
                            float dx = tx - staffX, dy = (P.y + P.h) - staffY;
                            var f = new Flask { x = staffX, y = staffY, vx = dx / tt, vy = (dy - 0.5f * gr * tt * tt) / tt, g = gr };
                            f.view = SpriteLib.MakeRenderer("flask", root, SpriteLib.Get("flask"), 15);
                            flasks.Add(f);
                        }
                        g.sfx.Play("acidThrow", staffX, staffY);
                        e.state = "idle"; e.t = P2 ? BOSS3.idle2 : BOSS3.idle;
                    }
                    break;
            }
            e.x += e.vx * dt;
            float L0 = A.left * T, R0 = (A.right + 1) * T - e.w;
            e.x = Mathf.Max(L0, Mathf.Min(R0, e.x));
            if (e.plat != null) e.x = Mathf.Max(e.plat.l, Mathf.Min(e.plat.r - e.w, e.x));
            e.y = (e.plat != null ? e.plat.top : e.floor) - e.h - 6 + e.bob;   // hovers just above whatever it's over
            if (e.phase == 1 && e.state != "sleep" && e.hp <= BOSS3.hp / 2)
            {
                Enrage(e);
                if (e.state == "idle")
                {
                    e.state = "summonCast"; e.t = 0.6f; g.sfx.Play("summon"); e.runes.Clear();
                    int n = Mathf.Min(BOSS3.summonCap2 - AliveSummons(), 2);
                    for (int i = 0; i < n; i++) e.runes.Add((A.left + 3 + i * (A.right - A.left - 6)) * T);
                }
            }
        }

        // The platform whose top surface is at feetY under x: its left/right edges and top
        Plat PlatformAt(float x, float feetY)
        {
            const float T = Cfg.T;
            int ty = Mathf.RoundToInt(feetY / T), tx = Mathf.FloorToInt(x / T);
            if (!L.Solid(tx, ty) || L.Solid(tx, ty - 1)) return null;
            int l = tx, r = tx;
            while (L.Solid(l - 1, ty) && !L.Solid(l - 1, ty - 1)) l--;
            while (L.Solid(r + 1, ty) && !L.Solid(r + 1, ty - 1)) r++;
            return new Plat { l = l * T, r = (r + 1) * T, top = ty * T };
        }

        // Where should a climbing minion jump from? Looks at platform tops 1-5 tiles above its feet within ~9 tiles
        // and returns an edge spot (on its current ground, clear overhead) plus the platform to land on.
        ClimbSpot ClimbTarget(Enemy e, float pcx)
        {
            const float T = Cfg.T;
            int feetRow = Mathf.RoundToInt((e.y + e.h) / T), ct = Mathf.FloorToInt(e.CX / T);
            var seen = new HashSet<string>();
            ClimbSpot best = null;
            for (int row = feetRow - 1; row >= feetRow - 5; row--)
                for (int c = ct - 9; c <= ct + 9; c++)
                {
                    if (!L.Solid(c, row) || L.Solid(c, row - 1)) continue;
                    var pl = PlatformAt(c * T + 16, row * T); if (pl == null) continue;
                    string key = pl.l + ":" + pl.top; if (!seen.Add(key)) continue;
                    foreach (float sx in new[] { pl.l - 12, pl.r + 12 })
                    {
                        int st = Mathf.FloorToInt(sx / T);
                        if (!L.Solid(st, feetRow) || L.Solid(st, feetRow - 1)) continue;   // must be standable at its own level
                        bool clear = true;
                        for (int r = feetRow - 1; r >= row - 2 && clear; r--) if (L.Solid(st, r)) clear = false;   // room to jump past the top
                        if (!clear) continue;
                        float nearP = Mathf.Max(pl.l, Mathf.Min(pl.r, pcx));
                        float score = Mathf.Abs(nearP - pcx) + Mathf.Abs(row * T - (P.y + P.h)) * 0.8f + Mathf.Abs(sx - e.CX) * 0.3f;
                        if (best == null || score < best.score) best = new ClimbSpot { x = sx, pl = pl, score = score };
                    }
                }
            return best;
        }

        // Homing skulls, acid flasks and the puddles they leave
        void UpdateNecroStuff(float dt)
        {
            const float T = Cfg.T;
            float pcx = P.CX, pcy = P.y + P.h / 2;
            for (int i = orbs.Count - 1; i >= 0; i--)
            {
                var o = orbs[i];
                float want = Mathf.Atan2(pcy - o.y, pcx - o.x), cur = Mathf.Atan2(o.vy, o.vx);
                float d = Mathf.Atan2(Mathf.Sin(want - cur), Mathf.Cos(want - cur));
                float turn = BOSS3.orbTurn * dt, na = cur + Mathf.Max(-turn, Mathf.Min(turn, d));
                o.vx = Mathf.Cos(na) * BOSS3.orbSpeed; o.vy = Mathf.Sin(na) * BOSS3.orbSpeed;
                o.x += o.vx * dt; o.y += o.vy * dt; o.life -= dt;
                if (Random.value < 0.6f) g.fx.Square(o.x, o.y, 0, 0, .3f, Hex("#3fa04a"), 3);
                bool gone = o.life <= 0;   // homing skulls pass through platforms too
                if (!gone && !(P.dashInv > 0) && o.x > P.x - 5 && o.x < P.x + P.w + 5 && o.y > P.y - 5 && o.y < P.y + P.h + 5)
                { P.Hurt(Sign(o.vx) != 0 ? Sign(o.vx) : 1); gone = true; }
                if (gone) { for (int j = 0; j < 6; j++) g.fx.Spark(o.x, o.y, Hex("#7dff8a")); Object.Destroy(o.view.gameObject); orbs.RemoveAt(i); }
            }
            for (int i = flasks.Count - 1; i >= 0; i--)
            {
                var f = flasks[i];
                f.vy += f.g * dt; f.x += f.vx * dt; f.y += f.vy * dt; f.spin += dt * 12;
                bool hitP = !(P.dashInv > 0) && f.x > P.x - 4 && f.x < P.x + P.w + 4 && f.y > P.y - 4 && f.y < P.y + P.h + 4;
                int tx = Mathf.FloorToInt(f.x / T), ty = Mathf.FloorToInt(f.y / T);
                if (hitP || L.Solid(tx, ty) || f.y > L.H * T)
                {
                    if (hitP) P.Hurt(Sign(f.vx) != 0 ? Sign(f.vx) : 1);
                    // find the ground under the splash and leave a puddle there
                    int gy = ty; while (gy < L.H && !L.Solid(tx, gy)) gy++;
                    while (gy > 0 && L.Solid(tx, gy - 1)) gy--;
                    if (gy < L.H) AddPuddle(f.x, gy * T);
                    for (int j = 0; j < 14; j++)
                        g.fx.Square(f.x, Mathf.Min(f.y, gy * T - 2), (Random.value - .5f) * 260, -Random.value * 220, .5f, Hex(j % 2 == 1 ? "#7dff8a" : "#3fa04a"), 3, 900);
                    Object.Destroy(f.view.gameObject); flasks.RemoveAt(i);
                }
            }
            for (int i = puddles.Count - 1; i >= 0; i--)
                if ((puddles[i].life -= dt) <= 0) { Object.Destroy(puddles[i].view.gameObject); puddles.RemoveAt(i); }
        }

        void AddPuddle(float x, float y)
        {
            var pd = new Puddle { x = x, y = y, w = BOSS3.puddleWidth, life = BOSS3.puddleLife, max = BOSS3.puddleLife };
            pd.view = SpriteLib.MakeRenderer("acid", root, SpriteLib.Get("puddle"), 2);
            pd.view.transform.position = Coord.ToWorld(x, y);
            pd.bubbles = new SpriteRenderer[4];
            for (int i = 0; i < 4; i++) pd.bubbles[i] = SpriteLib.MakeRenderer("bubble", pd.view.transform, SpriteLib.Circle, 3);
            puddles.Add(pd);
        }

        // Standing in acid poisons you: a heart every second, lingering a moment after you step out
        void UpdatePoison(float dt)
        {
            float pcx = P.CX;
            bool inAcid = false;
            if (!(P.dashInv > 0) && P.grounded)
                foreach (var pd in puddles) if (Mathf.Abs(pcx - pd.x) < pd.w / 2 && Mathf.Abs(P.y + P.h - pd.y) < 4) { inAcid = true; break; }
            if (inAcid && !P.wasInAcid) g.sfx.Play("poisonStep");   // stepping in, not every frame you stand there
            P.wasInAcid = inAcid;
            if (inAcid) { if (!(P.poisonT > 0)) P.poisonTick = BOSS3.poisonFirst; P.poisonT = BOSS3.poisonLinger; }
            if (P.poisonT > 0)
            {
                P.poisonT -= dt; P.poisonTick -= dt;
                if (Random.value < 0.3f) g.fx.Square(P.x + Random.value * P.w, P.y + Random.value * P.h, 0, -30, .4f, Hex("#7dff8a"), 2);
                if (P.poisonTick <= 0 && !g.won && !P.dying)
                {
                    P.poisonTick = BOSS3.poisonTick; P.hp--;
                    g.fx.Text("POISON", pcx, P.y - 10, -40, .7f);
                    for (int j = 0; j < 8; j++) g.fx.Spark(pcx, P.y + P.h / 2, Hex("#7dff8a"));
                    if (P.hp <= 0) P.dying = true;
                }
            }
        }

        // ======================= SKELETONS =======================
        // Runners chase you and jump (over walls, onto ledges, across gaps). Archers keep their distance and
        // shoot bone shards, which you can parry like spit.
        void BodyCollide(Enemy e, float dx, float dy)
        {
            const float T = Cfg.T;
            e.x += dx; e.y += dy;
            int x0 = Mathf.FloorToInt(e.x / T), x1 = Mathf.FloorToInt((e.x + e.w - 0.01f) / T);
            int y0 = Mathf.FloorToInt(e.y / T), y1 = Mathf.FloorToInt((e.y + e.h - 0.01f) / T);
            for (int ty = y0; ty <= y1; ty++)
                for (int tx = x0; tx <= x1; tx++)
                {
                    if (!L.Solid(tx, ty)) continue;
                    if (dx > 0) { e.x = tx * T - e.w; e.vx = 0; e.bumped = true; }
                    if (dx < 0) { e.x = (tx + 1) * T; e.vx = 0; e.bumped = true; }
                    if (dy > 0) { e.y = ty * T - e.h; e.vy = 0; e.grounded = true; }
                    if (dy < 0) { e.y = (ty + 1) * T; e.vy = 0; }
                    return;
                }
        }
        void MoveBody(Enemy e, float dt)
        {
            e.vy = Mathf.Min(e.vy + Cfg.gravity * dt, Cfg.maxFall); e.grounded = false; e.bumped = false;
            int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(e.vx), Mathf.Abs(e.vy)) * dt / 8));
            for (int i = 0; i < n; i++) { BodyCollide(e, e.vx * dt / n, 0); BodyCollide(e, 0, e.vy * dt / n); }
            if (e.y > L.H * Cfg.T + 100) e.alive = false;
        }

        void UpdateMinion(Enemy e, float dt, float pcx, float pcy)
        {
            const float T = Cfg.T;
            float ecx = e.CX, ecy = e.CY, dx = pcx - ecx, dy = pcy - ecy;
            e.t -= dt;
            if (e.state == "rise")
            {
                if (Random.value < 0.9f)   // dirt kicked up while it claws out of the ground
                {
                    float k = 1 - Mathf.Max(0, e.t) / 0.6f;
                    g.fx.Square(e.x + Random.value * e.w, e.y + e.h - (1 - k) * e.h, (Random.value - .5f) * 60, -60, .25f, Hex("#5a6a5a"), 2);
                }
                if (e.t <= 0) e.state = e.type == 'Z' ? "run" : "aim";
                return;
            }
            float front = e.dir > 0 ? e.x + e.w + 4 : e.x - 4;
            bool wallAhead = L.SolidAt(front, e.y + e.h / 2);
            bool gapAhead = !L.SolidAt(front, e.y + e.h + 4);
            System.Action jump = () => { if (e.grounded) { e.vy = -EN.runnerJump; e.grounded = false; } };
            if (e.type == 'Z')
            {
                switch (e.state)
                {
                    case "run":
                    {
                        // Climbing: if you're above it, it picks a platform within jump height, runs to an edge
                        // with clear space overhead, and jumps up.
                        bool above = P.grounded && (e.y + e.h) - (P.y + P.h) > 40;
                        if (e.grounded)
                        {
                            e.climbT -= dt;
                            if (!above) e.climb = null;
                            else if (e.climbT <= 0) { e.climb = ClimbTarget(e, pcx); e.climbT = 0.3f; }
                        }
                        float tx = e.climb != null ? e.climb.x : pcx;
                        // at its spot only once its whole body is clear of the platform (or it'd hit its head)
                        bool clearAbove = true;
                        for (int r = Mathf.FloorToInt((e.y - 1) / T); r >= Mathf.FloorToInt(e.y / T) - 3 && clearAbove; r--)
                            for (int c = Mathf.FloorToInt(e.x / T); c <= Mathf.FloorToInt((e.x + e.w - 0.01f) / T); c++)
                                if (L.Solid(c, r)) { clearAbove = false; break; }
                        bool atSpot = e.climb != null && clearAbove && Mathf.Abs(tx - ecx) < 14 && (e.x + e.w <= e.climb.pl.l - 1 || e.x >= e.climb.pl.r + 1);
                        if (e.grounded)
                        {
                            float s = Sign(tx - ecx); if (s == 0) s = Sign(dx); if (s != 0) e.dir = (int)s;
                            // ease into its jump spot instead of overshooting it
                            float want = atSpot ? 0 : e.climb != null
                                ? Sign(tx - ecx) * Mathf.Min(EN.runnerSpeed, Mathf.Abs(tx - ecx) * 6 + (Mathf.Abs(tx - ecx) > 2 ? 20 : 0))
                                : e.dir * EN.runnerSpeed;
                            e.vx = Approach(e.vx, want, 1400 * dt);
                        }
                        else if (e.airPl != null ? e.y + e.h < e.airPl.top - 2 : e.vy > -430)
                        {
                            // once its feet clear the platform top, steer onto it (or, on a normal jump, toward you)
                            float aim = e.airPl != null ? Mathf.Max(e.airPl.l + 12, Mathf.Min(e.airPl.r - 12, pcx)) : pcx;
                            float s = Sign(aim - ecx); if (s != 0) e.dir = (int)s;
                            e.vx = Approach(e.vx, e.dir * EN.runnerSpeed, 1400 * dt);
                        }
                        if (e.grounded)
                        {
                            if (atSpot) { e.airPl = e.climb.pl; e.climb = null; e.climbT = 0; jump(); e.vx = 0; }   // straight up first
                            else if (wallAhead || e.bumped || (gapAhead && dy < 60)) { e.airPl = null; jump(); }
                        }
                        if (Mathf.Abs(dx) < EN.runnerReach && Mathf.Abs(dy) < 28) { e.state = "wind"; e.t = EN.runnerWindup; }
                        break;
                    }
                    case "wind":
                        e.vx = Approach(e.vx, 0, 1200 * dt);
                        if (e.t <= 0) { e.state = "hit"; e.t = 0.15f; e.hitDone = false; e.vx = e.dir * 200; g.sfx.Play("smack", ecx, ecy); }
                        break;
                    case "hit":
                    {
                        float hx = e.dir > 0 ? e.x + e.w - 2 : e.x - 20;
                        if (!e.hitDone && P.x + P.w > hx && P.x < hx + 22 && P.y + P.h > e.y && P.y < e.y + e.h) { e.hitDone = true; P.Hurt(e.dir); }
                        if (e.t <= 0) { e.state = "cool"; e.t = 0.45f; }
                        break;
                    }
                    case "cool": e.vx = Approach(e.vx, 0, 900 * dt); if (e.t <= 0) e.state = "run"; break;
                    case "stagger": if (e.t <= 0) e.state = "run"; break;
                }
            }
            else
            {
                if (dx != 0) e.dir = (int)Sign(dx);
                float dist = Mathf.Abs(dx), want = dist < 170 ? -e.dir : dist > 320 ? e.dir : 0;   // keep its distance
                if (e.state == "aim")
                {
                    e.vx = Approach(e.vx, want * 110, 700 * dt);
                    if (e.grounded && want != 0 && (wallAhead || e.bumped)) jump();
                    e.shootT -= dt;
                    if (e.shootT <= 0) { e.state = "draw"; e.t = EN.archerDraw; }   // shoots through walls too
                }
                else if (e.state == "draw")
                {
                    e.vx = Approach(e.vx, 0, 900 * dt);
                    if (e.t <= 0)
                    {
                        float a = Mathf.Atan2(pcy - (e.y + 8), pcx - ecx);
                        AddBullet(ecx, e.y + 8, Mathf.Cos(a) * EN.archerShotSpeed, Mathf.Sin(a) * EN.archerShotSpeed, 4, "bone");
                        g.sfx.Play("enemyShot", ecx, e.y + 8);
                        e.state = "aim"; e.shootT = EN.archerShootEvery;
                    }
                }
            }
            MoveBody(e, dt);
            e.walk = Mathf.Abs(e.vx) > 15 && e.grounded ? e.walk + Mathf.Abs(e.vx) * dt * 0.1f : 0;
        }

        // ---------------- drawing the hazards ----------------
        void SyncHazards()
        {
            float now = Now;
            foreach (var m in mines) m.view.Sync(m, now);
            foreach (var o in orbs) o.view.transform.position = Coord.ToWorld(o.x, o.y);
            foreach (var f in flasks)
            {
                f.view.transform.position = Coord.ToWorld(f.x, f.y);
                f.view.transform.rotation = Quaternion.Euler(0, 0, Coord.AngleDeg(f.spin));
            }
            foreach (var pd in puddles)
            {
                float a = Mathf.Min(1, pd.life / 0.6f);
                pd.view.color = new Color(1, 1, 1, a);
                for (int i = 0; i < 4; i++)
                {   // bubbles
                    float ph = Mathf.Repeat(now * 1.3f + i * 0.37f, 1), bx = pd.x + (i - 1.5f) * pd.w / 5;
                    var b = pd.bubbles[i];
                    b.transform.position = Coord.ToWorld(bx, pd.y - 3 - ph * 10);
                    b.transform.localScale = Vector3.one * ((1.5f + ph * 1.5f) * 2 / Cfg.T);
                    b.color = new Color(182 / 255f, 1, 191 / 255f, (1 - ph) * a);
                }
            }
        }
    }

    // A mine: spiked body, blinking light, and its blast ring once armed
    public class MineView
    {
        readonly GameObject go;
        readonly SpriteRenderer body, light, fill;
        readonly SpriteRenderer[] spikes = new SpriteRenderer[6];
        readonly LineRenderer ring;

        public MineView(Transform parent)
        {
            go = new GameObject("mine"); go.transform.SetParent(parent, false);
            fill = SpriteLib.MakeRenderer("blast", go.transform, SpriteLib.Circle, 2);
            ring = go.AddComponent<LineRenderer>();
            ring.sharedMaterial = SpriteLib.DashMat; ring.textureMode = LineTextureMode.Tile; ring.loop = true;
            ring.useWorldSpace = true; ring.positionCount = 40; ring.widthMultiplier = 2f / Cfg.T; ring.sortingOrder = 2;
            for (int i = 0; i < 6; i++) { spikes[i] = SpriteLib.MakeRenderer("spike", go.transform, SpriteLib.Pixel, 14); spikes[i].color = Coord.Hex("#2a2328"); spikes[i].transform.localScale = new Vector3(3, 3, 1); }
            body = SpriteLib.MakeRenderer("body", go.transform, SpriteLib.Circle, 14);
            body.color = Coord.Hex("#2a2328"); body.transform.localScale = Vector3.one * (12f / Cfg.T);
            light = SpriteLib.MakeRenderer("light", go.transform, SpriteLib.Circle, 15);
            light.transform.localScale = Vector3.one * (5f / Cfg.T);
        }
        public void Destroy() { if (go != null) Object.Destroy(go); }

        public void Sync(Mine m, float now)
        {
            bool armed = m.state == "armed";
            float k = 1 - Mathf.Max(0, m.fuse) / m.max;   // ring fills in as the fuse burns
            fill.enabled = armed; ring.enabled = armed;
            if (armed)
            {
                fill.transform.position = Coord.ToWorld(m.x, m.y);
                fill.transform.localScale = Vector3.one * (m.r * 2 / Cfg.T);
                fill.color = new Color(1, 120 / 255f, 60 / 255f, .06f + .16f * k);
                var c = new Color(1, 150 / 255f, 80 / 255f, .45f + .4f * k);
                ring.startColor = ring.endColor = c;
                for (int i = 0; i < 40; i++)
                {
                    float a = i / 40f * Mathf.PI * 2;
                    ring.SetPosition(i, Coord.ToWorld(m.x + Mathf.Cos(a) * m.r, m.y + Mathf.Sin(a) * m.r));
                }
            }
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2 + now;
                spikes[i].transform.position = Coord.ToWorld(m.x + Mathf.Cos(a) * 7, m.y + Mathf.Sin(a) * 7);
            }
            body.transform.position = Coord.ToWorld(m.x, m.y);
            float rate = armed ? 4 + 18 * k : 3;
            light.transform.position = Coord.ToWorld(m.x, m.y - 1);
            light.color = Mathf.Sin(now * rate * Mathf.PI) > 0 ? Coord.Hex("#ff5a3d") : Coord.Hex("#5a2a22");
        }
    }
}
