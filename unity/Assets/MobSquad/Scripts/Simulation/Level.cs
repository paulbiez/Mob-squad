// Level data: the gates on the lane and the waves of enemies.
// The MVP has a single test phase (Levels.Test).
namespace MobSquad.Simulation
{
    public sealed class GateDef
    {
        public int Multiplier;
        public float CenterX, Y, Width, Amplitude, Speed, Phase;
    }

    // A formation of enemies entering from the top, Time seconds after the wave starts.
    // With BossHp > 0 a boss walks in the middle of the formation.
    public sealed class SpawnGroup
    {
        public float Time;
        public int Count;
        public int Columns;
        public int BossHp;
    }

    public sealed class WaveDef
    {
        public SpawnGroup[] Groups;
    }

    public sealed class LevelDef
    {
        public string Name;
        public GateDef[] Gates;
        public WaveDef[] Waves;
    }

    public static class Levels
    {
        public static LevelDef Test() => new LevelDef
        {
            Name = "Fase de teste",
            Gates = new[]
            {
                new GateDef { Multiplier = 3, CenterX = Config.LaneCenter, Y = 610, Width = 100, Amplitude = 85, Speed = 1.1f, Phase = 0 },
                new GateDef { Multiplier = 2, CenterX = Config.LaneCenter, Y = 430, Width = 120, Amplitude = 70, Speed = 0.8f, Phase = 2.2f },
            },
            Waves = new[]
            {
                // 1: a gentle start
                new WaveDef { Groups = new[]
                {
                    new SpawnGroup { Time = 0, Count = 24, Columns = 6 },
                    new SpawnGroup { Time = 4, Count = 36, Columns = 6 },
                    new SpawnGroup { Time = 8, Count = 48, Columns = 8 },
                } },
                // 2: bigger, wider formations
                new WaveDef { Groups = new[]
                {
                    new SpawnGroup { Time = 0, Count = 50, Columns = 10 },
                    new SpawnGroup { Time = 4, Count = 70, Columns = 6 },
                    new SpawnGroup { Time = 8, Count = 90, Columns = 10 },
                } },
                // 3: the boss, surrounded by red units
                new WaveDef { Groups = new[]
                {
                    new SpawnGroup { Time = 0, Count = 60, Columns = 10 },
                    new SpawnGroup { Time = 5, Count = 60, Columns = 12, BossHp = 250 },
                    new SpawnGroup { Time = 11, Count = 100, Columns = 12 },
                } },
            }
        };
    }
}
