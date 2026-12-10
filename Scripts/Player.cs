using UnityEngine;

namespace Shotgun
{
    public class Player
    {
        public float x, y, vx, vy;
        public readonly float w = Cfg.playerW, h = Cfg.playerH;
        public bool grounded, ejected = true, dying;
        public float coyote, cool, walk;
        public int face = 1, look = 1;
        public int boosts = Cfg.boostStrength.Length, dashes = Cfg.dashStocks, hp = Cfg.playerHp;
        public float dashRegen, dashT, dashCool, dashDx, dashDy, inv, dashInv, rootT;
        public float swingT, swingCool, swingA;
        public float flash;           //muzzle flash timer
        public float poisonT, poisonTick; public bool wasInAcid;   // acid poison (Necromancer)
        public float shake;           //screen shake amount

        readonly ShotgunGame game;
        Level L => game.level;

        public Player(ShotgunGame g) { game = g; }

        public float CX => x + w / 2;
        public float ShoulderY => y + h - Cfg.shoulder;
        public float CycleT => cool > 0 ? 1 - cool / Cfg.leverTime : 1;   //0 right after a shot 1 when ready

        public void Reset(Vector2 at)
        {
            x = at.x; y = at.y; vx = vy = 0; cool = 0;
            boosts = Cfg.boostStrength.Length; dashes = Cfg.dashStocks; dashRegen = dashT = dashCool = 0;
            hp = Cfg.playerHp; inv = dashInv = rootT = swingT = swingCool = 0; dying = false; poisonT = 0;
        }

        //player's shotgun
        public void Shoot(Vector2 aimAt)
        {
            //unlimited ammo but the boost from recoil lowers
            if (game.won || cool > 0 || swingT > 0) return;   //can't fire midswing
            game.sfx.Stop(game.shotgunSnd); game.shotgunSnd = game.sfx.Play("shotgun");   //each shot cuts off the last
            game.OnShoot();   //revenants that see you fire dodge
            float cx = CX, cy = ShoulderY;
            float ax = aimAt.x - cx, ay = aimAt.y - cy;
            float len = Mathf.Sqrt(ax * ax + ay * ay); if (len == 0) len = 1;
            ax /= len; ay /= len;

            if (boosts > 0 && !grounded)   //no knockback while standing on the ground
            {
                float rx = -ax, ry = -ay;   //recoil = opposite of aim
                int used = Cfg.boostStrength.Length - boosts;
                float str = Cfg.boostStrength[used];   // each boost this airtime is weaker than the last
                //boosting upward while falling cancels the fall
                if (ry < 0 && vy > 0) vy *= 1 - str;
                //boosting against current horizontal motion bleeds some of it off
                if (rx * vx < 0) vx *= 1 - 0.7f * str;
                dashT = 0;   //a shot interrupts a dash
                vx += rx * Cfg.recoil * str;
                vy += ry * Cfg.recoil * str;
                boosts--;
                shake = 3 + 6 * str;
            }
            else shake = 3;   //still fires just no push
            cool = Cfg.leverTime; ejected = false; flash = 0.05f;

            //pellets
            //raycasts against tiles, monsters and projectiles
            float baseA = Mathf.Atan2(ay, ax);
            for (int i = 0; i < Cfg.pellets; i++)
            {
                float a = baseA + (i / (float)(Cfg.pellets - 1) - 0.5f) * Cfg.spread + (Random.value - 0.5f) * 0.06f;
                float dx = Mathf.Cos(a), dy = Mathf.Sin(a);
                float d = 0; bool hit = false;
                while (d < Cfg.range)
                {
                    d += 4;
                    float px = cx + dx * d, py = cy + dy * d;
                    if (L.SolidAt(px, py)) { hit = true; break; }
                    if (game.PelletHits(px, py, dx)) break;   // monsters, traps, spit
                }
                float ex = cx + dx * d, ey = cy + dy * d;
                game.fx.Tracer(cx + dx * 32, cy + dy * 32, ex, ey);
                if (hit) for (int j = 0; j < 3; j++) game.fx.Spark(ex, ey, Coord.Hex("#ffd27a"));
            }
            //muzzle smoke
            var smoke = Coord.Hex("#c9c4b8");
            for (int i = 0; i < 8; i++)
                game.fx.Square(cx + ax * 32, cy + ay * 32, ax * 120 + (Random.value - .5f) * 120, ay * 120 + (Random.value - .5f) * 120, .4f, smoke, 4);
        }

        //dashing
        public void Dash()
        {
            if (game.won || dashes <= 0 || dashT > 0 || dashCool > 0) return;
            float dx = GameInput.Horizontal, dy = GameInput.Vertical;
            if (dx == 0 && dy == 0) dx = face;   //dashes to the way your MOUSE is currently facing when no directional pads are held down
            float l = Mathf.Sqrt(dx * dx + dy * dy); dx /= l; dy /= l;
            dashDx = dx; dashDy = dy;
            dashT = Cfg.dashTime; dashCool = Cfg.dashCooldown;
            dashes--; shake = 4; dashInv = Cfg.dashIframes;
        }

        //sword
        public void Swing(Vector2 aimAt)
        {
            if (game.won || swingCool > 0) return;
            swingA = Mathf.Atan2(aimAt.y - ShoulderY, aimAt.x - CX);
            swingT = Cfg.swingTime; swingCool = Cfg.swingCooldown;
            game.sfx.Play("sword");
            game.OnSwingStart();
        }
        //sword blade angle (changes depending on the mouse's position)
        public float BladeAngle(float t)
        {
            float side = Mathf.Cos(swingA) >= 0 ? 1 : -1, e = 1 - Mathf.Pow(1 - t, 3);
            return swingA + side * (-Cfg.swingArc + 2 * Cfg.swingArc * e);
        }
        void UpdateSwing(float dt)
        {
            swingCool = Mathf.Max(0, swingCool - dt);
            if (swingT <= 0) return;
            swingT -= dt;
            game.SwingHits(this);   //for hitting, parry and stunning
        }

        //player's movement
        void Collide(float dx, float dy)
        {
            const float T = Cfg.T;
            x += dx; y += dy;
            int x0 = Mathf.FloorToInt(x / T), x1 = Mathf.FloorToInt((x + w - 0.01f) / T);
            int y0 = Mathf.FloorToInt(y / T), y1 = Mathf.FloorToInt((y + h - 0.01f) / T);
            for (int ty = y0; ty <= y1; ty++)
                for (int tx = x0; tx <= x1; tx++)
                {
                    if (!L.Solid(tx, ty)) continue;
                    if (dx > 0) { x = tx * T - w; vx = 0; }
                    if (dx < 0) { x = (tx + 1) * T; vx = 0; }
                    if (dy > 0) { y = ty * T - h; vy = 0; grounded = true; }
                    if (dy < 0) { y = (ty + 1) * T; vy = 0; }
                    return;
                }
        }

        bool TouchingSpikes() //these insta kill
        {
            const float T = Cfg.T;
            int x0 = Mathf.FloorToInt(x / T), x1 = Mathf.FloorToInt((x + w - 0.01f) / T);
            int y0 = Mathf.FloorToInt(y / T), y1 = Mathf.FloorToInt((y + h - 0.01f) / T);
            for (int ty = y0; ty <= y1; ty++)
                for (int tx = x0; tx <= x1; tx++)
                    if (L.Tile(tx, ty) == '^' && y + h > ty * T + 14) return true;
            return false;
        }

        public void Step(float dt, bool jumpPressed, Vector2 mouse)
        {
            cool = Mathf.Max(0, cool - dt);
            dashCool = Mathf.Max(0, dashCool - dt);
            rootT = Mathf.Max(0, rootT - dt);
            int input = rootT > 0 ? 0 : GameInput.Horizontal;
            if (input != 0) face = input;
            coyote = grounded ? 0.08f : Mathf.Max(0, coyote - dt);

            if (dashT > 0)
            {
                //dash fixed velocity
                dashT -= dt;
                vx = dashDx * Cfg.dashSpeed; vy = dashDy * Cfg.dashSpeed;
                game.fx.Ghost(CX, y + h, look, Coord.Hex("#5fb8ff")); //leaves after images upon usage
                if (dashT <= 0) { vx *= Cfg.dashEndKeep; vy *= Cfg.dashEndKeep; }
            }
            else
            {
                //keeps recoil momentum
                bool against = input != 0 && Mathf.Sign(vx) == -input && vx != 0;
                float accel = (grounded ? Cfg.groundAccel : against ? Cfg.airTurnAccel : Cfg.airAccel) * dt;
                if (input != 0)
                {
                    if (against || Mathf.Abs(vx) < Cfg.moveSpeed) vx = Coord.Approach(vx, input * Cfg.moveSpeed, accel);
                }
                else if (grounded) vx = Coord.Approach(vx, 0, Cfg.friction * dt);
                else if (Mathf.Abs(vx) > Cfg.moveSpeed) vx = Coord.Approach(vx, Mathf.Sign(vx) * Cfg.moveSpeed, Cfg.airDrag * dt);
                else vx = Coord.Approach(vx, 0, Cfg.airDrag * 0.5f * dt);
                if (grounded && Mathf.Abs(vx) > Cfg.moveSpeed) vx = Coord.Approach(vx, Mathf.Sign(vx) * Cfg.moveSpeed, Cfg.friction * dt);

                //jumping based on the coyote time
                if (jumpPressed && coyote > 0 && !(rootT > 0)) { vy = -Cfg.jumpVel; coyote = 0; }
                if (rootT > 0 && grounded) vx = 0;

                vy = Mathf.Min(vy + Cfg.gravity * dt, Cfg.maxFall);
            }

            //gives player airborne movement to make up for limited shotgun boost usage
            grounded = false;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(vx), Mathf.Abs(vy)) * dt / 8));
            for (int i = 0; i < steps; i++) { Collide(vx * dt / steps, 0); Collide(0, vy * dt / steps); }

            inv = Mathf.Max(0, inv - dt);
            dashInv = Mathf.Max(0, dashInv - dt);
            UpdateSwing(dt);
            game.StepMonsters(dt);

            //checks when the player landed on the ground or not, if yes the boost w=ill refill
            if (grounded) boosts = Cfg.boostStrength.Length;
            //dash stock recharge
            if (dashes < Cfg.dashStocks)
            {
                dashRegen += dt;
                if (dashRegen >= Cfg.dashRecharge) { dashes++; dashRegen = 0; }
            }
            else dashRegen = 0;

            //aniamtion for which way the player looks and shotgun rechambering
            look = mouse.x >= CX ? 1 : -1;
            if (grounded && Mathf.Abs(vx) > 20) walk += Mathf.Abs(vx) * dt * 0.07f; else walk = 0;
            if (cool > 0 && !ejected && CycleT > 0.5f)
            {
                ejected = true;
                game.fx.Square(CX + look * 6, y + h - 18, -look * (60 + Random.value * 60), -200, .7f, Coord.Hex("#b8382c"), 3, 900);
            }

            if (TouchingSpikes() || y > L.H * Cfg.T + 100) dying = true;   // death is handled after the frame's update

            flash = Mathf.Max(0, flash - dt);
            shake = Mathf.Max(0, shake - 60 * dt);
        }

        //hit by monsters
        public void Hurt(float dirX)
        {
            if (inv > 0 || dashInv > 0 || game.won || dying) return;
            hp--; inv = Cfg.hurtInvuln; dashT = 0;
            vx = dirX * 320; vy = dirX != 0 ? -320 : 0; shake = 10;
            for (int j = 0; j < 10; j++) game.fx.Spark(CX, y + h / 2, Coord.Hex("#ff6b5e"));
            if (hp <= 0) dying = true;
        }
    }
}
