// Level data: the gates on the lane and the waves of enemies.
// The MVP has a single test phase (Levels.Test).
namespace MobSquad.Simulation
{
    public sealed class GateDef
    {
        public int Multiplier;
        public float CenterX, Y, Width, Amplitude, Speed, Phase;
    }

    // What enters from the top, Time seconds after the wave starts:
    // a formation of Count red walkers in Columns, a big one in the middle of it
    // when BossHp > 0 (200 is medium, 500 a giant), and Crows flying in a loose line.
    public sealed class SpawnGroup
    {
        public float Time;
        public int Count;
        public int Columns;
        public int BossHp;
        public int Crows;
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
                // 1: a gentle start, the first crows and a medium one
                new WaveDef { Groups = new[]
                {
                    new SpawnGroup { Time = 0, Count = 24, Columns = 6 },
                    new SpawnGroup { Time = 4, Count = 36, Columns = 6 },
                    new SpawnGroup { Time = 6, Crows = 3 },
                    new SpawnGroup { Time = 10, Count = 30, Columns = 10, BossHp = 200 },
                } },
                // 2: wider formations, two medium ones, more crows
                new WaveDef { Groups = new[]
                {
                    new SpawnGroup { Time = 0, Count = 50, Columns = 10 },
                    new SpawnGroup { Time = 3, Crows = 5 },
                    new SpawnGroup { Time = 5, Count = 40, Columns = 10, BossHp = 200 },
                    new SpawnGroup { Time = 11, Crows = 5 },
                    new SpawnGroup { Time = 13, Count = 50, Columns = 10, BossHp = 200 },
                } },
                // 3: the giant (500), with a medium escort and crows overhead
                new WaveDef { Groups = new[]
                {
                    new SpawnGroup { Time = 0, Count = 60, Columns = 10 },
                    new SpawnGroup { Time = 3, Crows = 6 },
                    new SpawnGroup { Time = 6, Count = 40, Columns = 12, BossHp = 500 },
                    new SpawnGroup { Time = 12, Crows = 6 },
                    new SpawnGroup { Time = 16, Count = 60, Columns = 12, BossHp = 200 },
                } },
            }
        };
    }
}
