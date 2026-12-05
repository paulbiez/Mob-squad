// Headless tests of the game rules (GameSimulation has no Unity dependency).
// Run from unity/ in PowerShell: .\build.ps1 test
using System;
using System.Linq;
using MobSquad.Simulation;
using NUnit.Framework;

namespace MobSquad.Tests
{
    public sealed class SimulationTests
    {
        private const float Dt = 1f / 60f;

        // A level with the given gates and one wave whose only group arrives much later,
        // so nothing else happens while a test sets things up by hand
        private static LevelDef Quiet(params GateDef[] gates) => new LevelDef
        {
            Name = "test",
            Gates = gates,
            Waves = new[] { new WaveDef { Groups = new[] { new SpawnGroup { Time = 9999, Count = 1, Columns = 1 } } } }
        };

        private static GameSimulation Manual(LevelDef level)
        {
            var sim = new GameSimulation(level) { AutoFire = false };
            return sim;
        }

        [Test]
        public void GateMultipliesAChickOnceAndClonesDontRetrigger()
        {
            var gate = new GateDef { Multiplier = 3, CenterX = Config.LaneCenter, Y = 400, Width = 200, Amplitude = 0, Speed = 0 };
            var sim = Manual(Quiet(gate));
            sim.SpawnChick(Config.LaneCenter, 440, 0);

            for (int i = 0; i < 60; i++) sim.Step(Dt); // 1 s: well past the gate

            Assert.AreEqual(3, sim.Chicks.Count, "x3 gate: the chick plus 2 clones");
            Assert.IsTrue(sim.Chicks.All(c => (c.PassedGates & 1) != 0), "clones inherit the gate flag");
        }

        [Test]
        public void TwoGatesMultiplyInChain()
        {
            var g3 = new GateDef { Multiplier = 3, CenterX = Config.LaneCenter, Y = 600, Width = 300, Amplitude = 0 };
            var g2 = new GateDef { Multiplier = 2, CenterX = Config.LaneCenter, Y = 400, Width = 300, Amplitude = 0 };
            var sim = Manual(Quiet(g3, g2));
            sim.SpawnChick(Config.LaneCenter, 640, 0);

            for (int i = 0; i < 90; i++) sim.Step(Dt);

            Assert.AreEqual(6, sim.Chicks.Count, "x3 then x2");
        }

        [Test]
        public void ChickMissingTheGateIsNotMultiplied()
        {
            var gate = new GateDef { Multiplier = 3, CenterX = Config.LaneLeft + 30, Y = 400, Width = 40, Amplitude = 0 };
            var sim = Manual(Quiet(gate));
            sim.SpawnChick(Config.LaneRight - 20, 440, 0);

            for (int i = 0; i < 60; i++) sim.Step(Dt);

            Assert.AreEqual(1, sim.Chicks.Count);
        }

        [Test]
        public void GatesOscillate()
        {
            var gate = new GateDef { Multiplier = 2, CenterX = 270, Y = 400, Width = 80, Amplitude = 60, Speed = 1 };
            var sim = Manual(Quiet(gate));
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < 60 * 7; i++)
            {
                sim.Step(Dt);
                min = Math.Min(min, sim.Gates[0].X);
                max = Math.Max(max, sim.Gates[0].X);
            }
            Assert.AreEqual(210, min, 1);
            Assert.AreEqual(330, max, 1);
        }

        [Test]
        public void ChickAndEnemyDestroyEachOtherAndGiveACoin()
        {
            var sim = Manual(Quiet());
            sim.SpawnEnemy(Config.LaneCenter, 300);
            sim.SpawnChick(Config.LaneCenter, 340, 0);

            for (int i = 0; i < 30; i++) sim.Step(Dt);

            Assert.AreEqual(0, sim.Chicks.Count);
            Assert.AreEqual(0, sim.Enemies.Count);
            Assert.AreEqual(Config.CoinsPerKill, sim.Coins);
            Assert.AreEqual(1, sim.Kills);
        }

        [Test]
        public void BossLosesOneHpPerChickAndDiesAtZero()
        {
            var sim = Manual(Quiet());
            var boss = sim.SpawnBoss(Config.LaneCenter, 200, 3);
            sim.SpawnChick(Config.LaneCenter, 300, 0);
            for (int i = 0; i < 30; i++) sim.Step(Dt);
            Assert.AreEqual(2, boss.Hp);
            Assert.AreEqual(1, sim.Bosses.Count);

            for (int k = 0; k < 2; k++)
            {
                sim.SpawnChick(Config.LaneCenter, boss.Y + 80, 0);
                for (int i = 0; i < 30; i++) sim.Step(Dt);
            }

            Assert.AreEqual(0, sim.Bosses.Count, "removed at 0 HP");
            Assert.AreEqual(Config.CoinsPerBoss, sim.Coins);
        }

        [Test]
        public void EnemyReachingTheDefenseLineEndsTheGame()
        {
            var sim = Manual(Quiet());
            sim.SpawnEnemy(Config.LaneCenter, Config.DefenseLineY - 40);
            for (int i = 0; i < 120 && sim.State != GameState.Lost; i++) sim.Step(Dt);
            Assert.AreEqual(GameState.Lost, sim.State);

            sim.Restart();
            Assert.AreEqual(GameState.Playing, sim.State);
            Assert.AreEqual(0, sim.Enemies.Count);
            Assert.AreEqual(0, sim.Coins);
        }

        [Test]
        public void ChicksLeavingTheTopAreRemoved()
        {
            var sim = Manual(Quiet());
            sim.SpawnChick(Config.LaneCenter, 30, 0);
            for (int i = 0; i < 30; i++) sim.Step(Dt);
            Assert.AreEqual(0, sim.Chicks.Count);
        }

        [Test]
        public void SwarmSpreadsOutInsteadOfStacking()
        {
            var sim = Manual(Quiet());
            for (int i = 0; i < 40; i++) sim.SpawnEnemy(Config.LaneCenter, 100);
            for (int i = 0; i < 60; i++) sim.Step(Dt);

            float spread = sim.Enemies.Max(e => e.X) - sim.Enemies.Min(e => e.X);
            Assert.Greater(spread, 40, "40 units dropped on one spot spread out");
            Assert.IsTrue(sim.Enemies.All(e => e.X >= Config.LaneLeft && e.X <= Config.LaneRight), "stay inside the rails");
        }

        [Test]
        public void LagSpikeIsClamped()
        {
            var sim = Manual(Quiet());
            var e = sim.SpawnEnemy(Config.LaneCenter, 100);
            sim.Step(5f); // a 5 s hitch
            Assert.AreEqual(100 + Config.EnemySpeed * Config.MaxStep, e.Y, 0.5f);
        }

        [Test]
        public void HeroStaysBetweenTheRails()
        {
            var sim = Manual(Quiet());
            sim.SetTarget(-500);
            for (int i = 0; i < 120; i++) sim.Step(Dt);
            Assert.GreaterOrEqual(sim.HeroX, Config.LaneLeft);
            sim.SetTarget(5000);
            for (int i = 0; i < 120; i++) sim.Step(Dt);
            Assert.LessOrEqual(sim.HeroX, Config.LaneRight);
        }

        [Test]
        public void ChickCountIsCapped()
        {
            var gate = new GateDef { Multiplier = 50, CenterX = Config.LaneCenter, Y = 700, Width = 300, Amplitude = 0 };
            var sim = new GameSimulation(Quiet(gate));
            for (int i = 0; i < 60 * 10; i++)
            {
                sim.Step(Dt);
                Assert.LessOrEqual(sim.Chicks.Count, Config.MaxChicks);
            }
        }

        // ---------- The test phase itself ----------

        // A player who keeps the hero under the enemy closest to the defense line
        private static void Bot(GameSimulation sim)
        {
            float bestY = float.MinValue, x = Config.LaneCenter;
            foreach (var e in sim.Enemies.Concat(sim.Bosses))
                if (e.Y > bestY) { bestY = e.Y; x = e.X; }
            sim.SetTarget(x);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void TestPhaseCanBeWon(int seed)
        {
            var sim = new GameSimulation(Levels.Test(), seed);
            int maxWave = 1;
            for (int i = 0; i < 60 * 240 && sim.State != GameState.Won && sim.State != GameState.Lost; i++)
            {
                Bot(sim);
                sim.Step(Dt);
                maxWave = Math.Max(maxWave, sim.Wave);
            }
            Assert.AreEqual(GameState.Won, sim.State, $"bot reached wave {maxWave}, t={sim.Time:0}s");
            Assert.AreEqual(sim.WaveCount, sim.Wave);
            Assert.Greater(sim.Coins, Config.CoinsPerBoss, "kills and the boss paid coins");
        }

        [Test]
        public void StandingStillInACornerLoses()
        {
            var sim = new GameSimulation(Levels.Test(), 1);
            sim.SetTarget(Config.LaneLeft);
            for (int i = 0; i < 60 * 240 && sim.State != GameState.Won && sim.State != GameState.Lost; i++)
                sim.Step(Dt);
            Assert.AreEqual(GameState.Lost, sim.State, "the phase must need the player");
        }

        [Test]
        public void SameSeedPlaysTheSameGame()
        {
            var a = new GameSimulation(Levels.Test(), 7);
            var b = new GameSimulation(Levels.Test(), 7);
            for (int i = 0; i < 60 * 20; i++)
            {
                Bot(a); Bot(b);
                a.Step(Dt); b.Step(Dt);
            }
            Assert.AreEqual(a.Coins, b.Coins);
            Assert.AreEqual(a.Chicks.Count, b.Chicks.Count);
            Assert.AreEqual(a.Enemies.Count, b.Enemies.Count);
        }
    }
}
