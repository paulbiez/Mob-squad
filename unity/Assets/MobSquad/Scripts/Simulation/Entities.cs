// The things on the battlefield. Units are pooled (see GameSimulation) and
// reused, so they are classes with Reset rather than new objects per spawn.
namespace MobSquad.Simulation
{
    public enum UnitKind { Chick, Enemy, Boss }

    public sealed class Unit
    {
        public UnitKind Kind;
        public float X, Y;
        public float VX, VY;
        public float Radius;
        public int Hp, MaxHp;      // bosses only
        public float HitFlash;     // bosses: 1 when hit, fades out
        public float Walk;         // phase of the bouncy walk animation
        // Bit i set = this chick already went through gate i (clones inherit it,
        // so a gate can multiply a chick only once)
        public int PassedGates;
        public bool Dead;
        // Push accumulated by the separation pass this step
        internal float PushX, PushY;

        internal void Reset(UnitKind kind, float x, float y, float radius)
        {
            Kind = kind;
            X = x; Y = y;
            VX = 0; VY = 0;
            Radius = radius;
            Hp = MaxHp = 1;
            HitFlash = 0;
            Walk = 0;
            PassedGates = 0;
            Dead = false;
            PushX = PushY = 0;
        }
    }

    // A moving multiplier gate: x = CenterX + sin(time * Speed + Phase) * Amplitude
    public sealed class Gate
    {
        public int Index;          // bit in Unit.PassedGates
        public int Multiplier;
        public float CenterX, Y;
        public float Width;
        public float Amplitude, Speed, Phase;
        public float X;            // current centre, updated every step
        public float Glow;         // 1 when a chick goes through, fades out
    }

    public enum EventKind
    {
        Shot,          // X, Y: muzzle
        ChickPop,      // a chick and an enemy destroyed each other
        BossHit,       // Value: HP left
        BossDown,      // Value: coins rewarded
        GateTriggered, // Value: gate index
        WaveStarted,   // Value: wave number (1-based)
        Won,
        Lost
    }

    public struct GameEvent
    {
        public EventKind Kind;
        public float X, Y;
        public int Value;

        public GameEvent(EventKind kind, float x, float y, int value = 0)
        {
            Kind = kind; X = x; Y = y; Value = value;
        }
    }
}
