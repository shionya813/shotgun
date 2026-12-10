// Tuning copied 1:1 from the browser version (CFG block).
// All gameplay runs in "game pixels": x right, y DOWN, one tile = 32 px, same as the web game,
// so every number here means exactly what it meant there. Coord.ToWorld converts to Unity units
// (1 tile = 1 unit, y up) only when something is drawn.
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace Shotgun
{
    [NoAutoStaticsCleanup]
    public static partial class Cfg
    {
        public const float T = 32f;               // tile size in game px

        public const float gravity = 1800f;       // px/s²
        public const float maxFall = 1100f;       // terminal velocity
        public const float moveSpeed = 220f;      // walking speed
        public const float groundAccel = 2400f;
        public const float airAccel = 1800f;      // air control when speeding up in the air
        public const float airTurnAccel = 2800f;  // air control when steering against your momentum
        public const float airDrag = 500f;        // with no key held, slowly bleeds off extra speed from boosts
        public const float friction = 2200f;
        public const float jumpVel = 505f;
        public const float recoil = 680f;         // shotgun push strength
        // One entry per mid-air boost, each a fraction of full strength. No recoil on the ground.
        public static readonly float[] boostStrength = { 1f, 0.75f, 0.55f, 0.4f, 0.28f };
        public const float leverTime = 0.3f;      // seconds to work the lever before the next shot
        public const float dashSpeed = 560f;
        public const float dashTime = 0.14f;      // gravity is off during it
        public const float dashCooldown = 0.3f;
        public const int dashStocks = 3;
        public const float dashRecharge = 1.1f;   // seconds to regain one dash (landing doesn't refill them)
        public const float dashEndKeep = 0.5f;    // fraction of dash speed kept when it ends
        public const float dashIframes = 0.22f;   // invulnerable from the start of a dash (spikes still kill)
        public const int pellets = 7;
        public const float spread = 0.32f;        // radians, total cone width
        public const float range = 380f;
        public const int playerHp = 3;
        public const float swingTime = 0.2f;
        public const float swingCooldown = 0.38f;
        public const float swingReach = 46f;      // px from the shoulder
        public const float swingArc = 1.3f;       // radians either side of the aim
        public const float swingDamage = 2f;
        public const float swingKnockback = 260f;
        public const float parryHeal = 1f;
        public const float hurtInvuln = 1.0f;

        // Player box
        public const float playerW = 20f, playerH = 28f;
        public const float shoulder = 19f;        // shoulder is this far above the feet

        // Sound volumes (balanced by measured loudness in the web version)
        public static float SoundVol(string n)
        {
            switch (n)
            {
                case "death": return 0.8f; case "sword": return 0.45f; case "parry": return 0.9f;
                case "monsterDeath": return 1f; case "shotgun": return 0.7f; case "beamCharge": return 0.5f;
                case "beamFire": return 0.6f; case "enemyShot": return 0.45f; case "mineExplode": return 0.7f;
                case "birdDive": return 0.7f; case "enrage": return 0.95f; case "birdIntro": return 0.75f;
                case "charge": return 0.6f; case "batRah": return 0.75f; case "summon": return 0.55f;
                case "acidThrow": return 0.85f; case "poisonStep": return 1f; case "smack": return 0.45f;
                case "deflect": return 0.7f; case "trapped": return 1f;
            }
            return 1f;
        }
        // Don't stack the same sound in one instant
        public static float SoundGap(string n)
        {
            switch (n)
            {
                case "sword": return 0.05f; case "parry": return 0.06f; case "monsterDeath": return 0.05f;
                case "enemyShot": return 0.06f; case "mineExplode": return 0.08f; case "charge": return 0.08f;
                case "poisonStep": return 0.3f; case "smack": return 0.05f; case "deflect": return 0.12f;
            }
            return 0f;
        }

        // Music: key -> file in Resources/Audio/Music, and its volume
        public static string MusicFile(string k)
        {
            switch (k)
            {
                case "menu": return "criminality"; case "tutorial": return "funk_goes_on";
                case "level1": return "criminal_delights"; case "stalker": return "material_delights";
                case "level2": return "gloom_battle"; case "evilBird": return "evil_bird_fight";
                case "level3": return "growling_hound"; case "necro": return "wounded_hound";
            }
            return null;
        }
        public static float MusicVol(string k)
        {
            switch (k)
            {
                case "menu": return 0.40f; case "tutorial": return 0.30f; case "level1": return 0.32f;
                case "stalker": return 0.45f; case "level2": return 0.28f; case "evilBird": return 0.45f;
                case "level3": return 0.30f; case "necro": return 0.38f;
            }
            return 0.45f;
        }
    }

    public static class Coord
    {
        // game px (y down) -> Unity world units (y up)
        public static Vector3 ToWorld(float x, float y, float z = 0f) => new Vector3(x / Cfg.T, -y / Cfg.T, z);
        public static Vector2 ToGame(Vector3 w) => new Vector2(w.x * Cfg.T, -w.y * Cfg.T);
        // an angle measured in game space (y down) -> Unity z rotation in degrees
        public static float AngleDeg(float a) => -a * Mathf.Rad2Deg;

        public static Color Hex(string hex, float alpha = 1f)
        {
            Color c;
            if (!ColorUtility.TryParseHtmlString(hex, out c)) c = Color.magenta;
            c.a = alpha;
            return c;
        }
        public static float Approach(float v, float t, float a) => v < t ? Mathf.Min(v + a, t) : Mathf.Max(v - a, t);
    }
}
