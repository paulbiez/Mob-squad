// Tuning constants. Everything is in logical pixels on a 540x960 portrait
// screen, y pointing down, time in seconds.
namespace MobSquad.Simulation
{
    public static class Config
    {
        // ---------- Screen and zones ----------
        public const float Width = 540f;
        public const float Height = 960f;
        public const float LaneLeft = 120f;   // left rail (the "+1" pads are to its left)
        public const float LaneRight = 420f;  // right rail (the coin tubes are to its right)
        public const float LaneCenter = (LaneLeft + LaneRight) / 2f;

        // ---------- Hero (the chick at the bottom) ----------
        public const float HeroY = 880f;        // where the hero stands
        public const float DefenseLineY = 830f; // an enemy touching this line ends the game
        public const float HeroEase = 12f;      // lerp speed towards the finger (per second)
        public const float HeroMargin = 18f;    // keeps the hero inside the rails

        // ---------- Shooting ----------
        public const float FireInterval = 0.12f;
        public const float ChickSpeed = 300f;   // upward speed of a launched chick
        public const float ChickSpread = 40f;   // max sideways speed at launch
        public const int MaxChicks = 900;       // hard cap so a lucky gate chain can't stall a phone

        // ---------- Units ----------
        public const float ChickRadius = 8f;
        public const float EnemyRadius = 9f;
        public const float BossRadius = 34f;
        public const float EnemySpeed = 58f;
        public const float BossSpeed = 22f;

        // ---------- Swarm physics ----------
        public const float SeparationStrength = 0.35f; // fraction of the overlap fixed per step
        public const float MaxPush = 2.5f;             // cap on the push in one step (px)
        public const float SideDamping = 3f;           // how fast sideways speed fades (per second)

        // ---------- Gates ----------
        public const float GateThickness = 14f;
        public const float CloneJitter = 10f;

        // ---------- Rewards ----------
        public const int CoinsPerKill = 1;
        public const int CoinsPerBoss = 50;

        // ---------- Time ----------
        public const float MaxStep = 1f / 30f;  // ~33 ms: a hitch can't teleport units
        public const float WaveBreak = 2.5f;    // pause between waves
    }
}
