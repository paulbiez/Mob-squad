// The whole game, in plain C# with no Unity dependency, so it runs in tests.
// The Unity front end (Game/GameView) only feeds it the finger's x, calls
// Step every frame and draws what is in the lists.
//
// One Step:
//   1. hero eases towards the finger, auto-fire launches chicks
//   2. waves spawn enemy formations
//   3. gates move; chicks crossing a gate are cloned (once per gate)
//   4. everything moves, the swarm spreads out (separation via SpatialGrid)
//   5. collisions: chick vs enemy (both die), chick vs boss (boss loses 1 HP)
//   6. win/lose checks, then dead units are removed in one pass
using System;
using System.Collections.Generic;

namespace MobSquad.Simulation
{
    public enum GameState { Playing, WaveBreak, Won, Lost }

    public sealed class GameSimulation
    {
        public readonly LevelDef Level;
        public readonly List<Unit> Chicks = new List<Unit>();
        public readonly List<Unit> Enemies = new List<Unit>();
        public readonly List<Unit> Bosses = new List<Unit>();
        public readonly List<Gate> Gates = new List<Gate>();
        // Things that happened during the last Step, for sounds and particles
        public readonly List<GameEvent> Events = new List<GameEvent>();

        public GameState State { get; private set; }
        public float Time { get; private set; }
        public int Wave { get; private set; }          // 1-based
        public int WaveCount => Level.Waves.Length;
        public int Coins { get; private set; }
        public int Kills { get; private set; }
        public float HeroX { get; private set; }
        public float TargetX { get; private set; }
        public float Recoil { get; private set; }      // 1 right after a shot, fades out
        public bool AutoFire = true;

        private readonly Stack<Unit> pool = new Stack<Unit>();
        private readonly SpatialGrid chickGrid;
        private readonly SpatialGrid enemyGrid;
        private Random rng;
        private readonly int seed;
        private float fireTimer;
        private float waveTime;
        private int nextGroup;
        private float breakTimer;

        public GameSimulation(LevelDef level = null, int seed = 1)
        {
            Level = level ?? Levels.Test();
            this.seed = seed;
            float maxR = Math.Max(Config.ChickRadius, Config.EnemyRadius);
            // Cell ≈ 2x unit radius, so a unit's neighbours are always in the 3x3 cells around it
            chickGrid = new SpatialGrid(maxR * 2, Config.LaneLeft, -600, Config.LaneRight, Config.Height + 40);
            enemyGrid = new SpatialGrid(maxR * 2, Config.LaneLeft, -600, Config.LaneRight, Config.Height + 40);
            Restart();
        }

        public void Restart()
        {
            foreach (var list in new[] { Chicks, Enemies, Bosses })
            {
                foreach (var u in list) pool.Push(u);
                list.Clear();
            }
            Gates.Clear();
            for (int i = 0; i < Level.Gates.Length; i++)
            {
                var d = Level.Gates[i];
                Gates.Add(new Gate
                {
                    Index = i, Multiplier = d.Multiplier, CenterX = d.CenterX, Y = d.Y, Width = d.Width,
                    Amplitude = d.Amplitude, Speed = d.Speed, Phase = d.Phase, X = d.CenterX
                });
            }
            Events.Clear();
            rng = new Random(seed);
            Time = 0;
            Coins = 0;
            Kills = 0;
            HeroX = TargetX = Config.LaneCenter;
            Recoil = 0;
            fireTimer = 0;
            State = GameState.Playing;
            Wave = 0;
            StartWave(1);
        }

        // Where the player's finger is (logical x); the hero eases towards it
        public void SetTarget(float x)
        {
            TargetX = Clamp(x, Config.LaneLeft + Config.HeroMargin, Config.LaneRight - Config.HeroMargin);
        }

        public void Step(float dt)
        {
            Events.Clear();
            if (State == GameState.Won || State == GameState.Lost) return;
            if (dt > Config.MaxStep) dt = Config.MaxStep;
            if (dt <= 0) return;
            Time += dt;

            UpdateHero(dt);
            UpdateWaves(dt);
            UpdateGates(dt);
            MoveUnits(dt);
            Separate(Chicks, chickGrid);
            Separate(Enemies, enemyGrid);
            PassGates();
            Collide();
            CheckEnd();
            RemoveDead(Chicks);
            RemoveDead(Enemies);
            RemoveDead(Bosses);
        }

        // ---------- Hero and shooting ----------

        private void UpdateHero(float dt)
        {
            HeroX += (TargetX - HeroX) * Math.Min(1f, dt * Config.HeroEase);
            Recoil = Math.Max(0, Recoil - dt * 6);
            if (!AutoFire) return;
            fireTimer -= dt;
            while (fireTimer <= 0)
            {
                fireTimer += Config.FireInterval;
                int n = 1 + rng.Next(2); // 1-2 chicks per shot
                for (int i = 0; i < n; i++)
                {
                    var c = SpawnChick(HeroX + Range(-8, 8), Config.HeroY - 40 + Range(-4, 4), 0);
                    if (c == null) break;
                    c.VX = Range(-Config.ChickSpread, Config.ChickSpread);
                }
                Recoil = 1;
                Events.Add(new GameEvent(EventKind.Shot, HeroX, Config.HeroY - 40));
            }
        }

        public Unit SpawnChick(float x, float y, int passedGates)
        {
            if (Chicks.Count >= Config.MaxChicks) return null;
            var c = Take(UnitKind.Chick, x, y, Config.ChickRadius);
            c.VY = -Config.ChickSpeed;
            c.PassedGates = passedGates;
            c.Walk = (float)rng.NextDouble() * 6.283f;
            Chicks.Add(c);
            return c;
        }

        public Unit SpawnEnemy(float x, float y)
        {
            var e = Take(UnitKind.Enemy, x, y, Config.EnemyRadius);
            e.VY = Config.EnemySpeed;
            e.Walk = (float)rng.NextDouble() * 6.283f;
            Enemies.Add(e);
            return e;
        }

        public Unit SpawnBoss(float x, float y, int hp)
        {
            var b = Take(UnitKind.Boss, x, y, Config.BossRadius);
            b.VY = Config.BossSpeed;
            b.Hp = b.MaxHp = hp;
            Bosses.Add(b);
            return b;
        }

        private Unit Take(UnitKind kind, float x, float y, float r)
        {
            var u = pool.Count > 0 ? pool.Pop() : new Unit();
            u.Reset(kind, x, y, r);
            return u;
        }

        // ---------- Waves ----------

        private void StartWave(int wave)
        {
            Wave = wave;
            waveTime = 0;
            nextGroup = 0;
            State = GameState.Playing;
            Events.Add(new GameEvent(EventKind.WaveStarted, 0, 0, wave));
        }

        private void UpdateWaves(float dt)
        {
            if (State == GameState.WaveBreak)
            {
                breakTimer -= dt;
                if (breakTimer <= 0) StartWave(Wave + 1);
                return;
            }
            waveTime += dt;
            var groups = Level.Waves[Wave - 1].Groups;
            while (nextGroup < groups.Length && groups[nextGroup].Time <= waveTime)
                SpawnGroup(groups[nextGroup++]);
        }

        public bool WaveFullySpawned => State == GameState.Playing && nextGroup >= Level.Waves[Wave - 1].Groups.Length;

        // A block of Columns x rows red units entering from above the screen, at a random x
        private void SpawnGroup(SpawnGroup g)
        {
            const float spacing = 2 * Config.EnemyRadius + 3;
            int cols = Math.Max(1, g.Columns);
            int rows = (g.Count + cols - 1) / cols;
            float width = (cols - 1) * spacing;
            float half = width / 2 + Config.EnemyRadius;
            float cx = Range(Config.LaneLeft + half, Config.LaneRight - half);
            if (Config.LaneRight - Config.LaneLeft < 2 * half) cx = Config.LaneCenter;
            float top = -30;
            for (int i = 0; i < g.Count; i++)
            {
                int col = i % cols, row = i / cols;
                SpawnEnemy(cx - width / 2 + col * spacing + Range(-2, 2), top - row * spacing + Range(-2, 2));
            }
            if (g.BossHp > 0)
                SpawnBoss(Config.LaneCenter, top - rows * spacing / 2, g.BossHp);
        }

        // ---------- Gates ----------

        private void UpdateGates(float dt)
        {
            foreach (var g in Gates)
            {
                g.X = g.CenterX + (float)Math.Sin(Time * g.Speed + g.Phase) * g.Amplitude;
                g.Glow = Math.Max(0, g.Glow - dt * 3);
            }
        }

        // A chick overlapping a gate it hasn't been through spawns (Multiplier - 1)
        // clones next to it. The clones carry the same PassedGates bits, so neither
        // they nor the original can trigger that gate again.
        private void PassGates()
        {
            int count = Chicks.Count; // clones added below are checked from the next step
            for (int i = 0; i < count; i++)
            {
                var c = Chicks[i];
                if (c.Dead) continue;
                foreach (var g in Gates)
                {
                    int bit = 1 << g.Index;
                    if ((c.PassedGates & bit) != 0) continue;
                    if (Math.Abs(c.Y - g.Y) > Config.GateThickness / 2 + c.Radius) continue;
                    if (Math.Abs(c.X - g.X) > g.Width / 2) continue;
                    c.PassedGates |= bit;
                    for (int k = 1; k < g.Multiplier; k++)
                    {
                        var clone = SpawnChick(
                            Clamp(c.X + Range(-Config.CloneJitter, Config.CloneJitter), Config.LaneLeft + c.Radius, Config.LaneRight - c.Radius),
                            c.Y + Range(-Config.CloneJitter / 2, Config.CloneJitter / 2), c.PassedGates);
                        if (clone == null) break;
                        clone.VX = Range(-Config.ChickSpread, Config.ChickSpread);
                    }
                    if (g.Glow < 0.5f) Events.Add(new GameEvent(EventKind.GateTriggered, g.X, g.Y, g.Index));
                    g.Glow = 1;
                }
            }
        }

        // ---------- Movement and swarm physics ----------

        private void MoveUnits(float dt)
        {
            float damp = Math.Max(0, 1 - Config.SideDamping * dt);
            foreach (var c in Chicks)
            {
                c.X += c.VX * dt;
                c.Y += c.VY * dt;
                c.VX *= damp;
                c.Walk += dt * 14;
                if (c.Y < -c.Radius * 2) c.Dead = true; // left the top of the lane
            }
            foreach (var e in Enemies)
            {
                e.Y += e.VY * dt;
                e.Walk += dt * 10;
            }
            foreach (var b in Bosses)
            {
                b.Y += b.VY * dt;
                b.Walk += dt * 5;
                b.HitFlash = Math.Max(0, b.HitFlash - dt * 8);
            }
        }

        // Soft push between overlapping units of the same team: the crowd spreads
        // like a fluid. Each pair is pushed apart by a share of their overlap, capped
        // so dense clumps don't explode or jitter.
        private static void Separate(List<Unit> list, SpatialGrid grid)
        {
            grid.Build(list);
            for (int i = 0; i < list.Count; i++)
            {
                var a = list[i];
                if (a.Dead) continue;
                int cx = grid.CellX(a.X), cy = grid.CellY(a.Y);
                for (int y = Math.Max(0, cy - 1); y <= Math.Min(grid.Rows - 1, cy + 1); y++)
                for (int x = Math.Max(0, cx - 1); x <= Math.Min(grid.Cols - 1, cx + 1); x++)
                {
                    for (int j = grid.First(x, y); j != -1; j = grid.Next(j))
                    {
                        if (j <= i) continue; // each pair once
                        var b = list[j];
                        float dx = b.X - a.X, dy = b.Y - a.Y;
                        float min = a.Radius + b.Radius;
                        float d2 = dx * dx + dy * dy;
                        if (d2 >= min * min) continue;
                        float d = (float)Math.Sqrt(d2);
                        if (d < 0.001f) { dx = (i & 1) == 0 ? 1 : -1; dy = 0; d = 1; } // exactly on top: split sideways
                        float push = (min - d) * Config.SeparationStrength * 0.5f;
                        float px = dx / d * push, py = dy / d * push;
                        a.PushX -= px; a.PushY -= py;
                        b.PushX += px; b.PushY += py;
                    }
                }
            }
            foreach (var u in list)
            {
                float len2 = u.PushX * u.PushX + u.PushY * u.PushY;
                if (len2 > Config.MaxPush * Config.MaxPush)
                {
                    float k = Config.MaxPush / (float)Math.Sqrt(len2);
                    u.PushX *= k; u.PushY *= k;
                }
                u.X = Clamp(u.X + u.PushX, Config.LaneLeft + u.Radius, Config.LaneRight - u.Radius);
                u.Y += u.PushY;
                u.PushX = u.PushY = 0;
            }
        }

        // ---------- Combat ----------

        private void Collide()
        {
            enemyGrid.Build(Enemies);
            foreach (var c in Chicks)
            {
                if (c.Dead) continue;

                // Chick vs red: both pop
                int cx = enemyGrid.CellX(c.X), cy = enemyGrid.CellY(c.Y);
                for (int y = Math.Max(0, cy - 1); y <= Math.Min(enemyGrid.Rows - 1, cy + 1) && !c.Dead; y++)
                for (int x = Math.Max(0, cx - 1); x <= Math.Min(enemyGrid.Cols - 1, cx + 1) && !c.Dead; x++)
                {
                    for (int j = enemyGrid.First(x, y); j != -1; j = enemyGrid.Next(j))
                    {
                        var e = enemyGrid[j];
                        if (e.Dead || !Touch(c, e)) continue;
                        c.Dead = e.Dead = true;
                        Coins += Config.CoinsPerKill;
                        Kills++;
                        Events.Add(new GameEvent(EventKind.ChickPop, e.X, e.Y));
                        break;
                    }
                }
                if (c.Dead) continue;

                // Chick vs boss: the chick is used up, the boss loses 1 HP
                foreach (var b in Bosses)
                {
                    if (b.Dead || !Touch(c, b)) continue;
                    c.Dead = true;
                    b.Hp--;
                    b.HitFlash = 1;
                    Events.Add(new GameEvent(EventKind.BossHit, c.X, c.Y, b.Hp));
                    if (b.Hp <= 0)
                    {
                        b.Dead = true;
                        Coins += Config.CoinsPerBoss;
                        Kills++;
                        Events.Add(new GameEvent(EventKind.BossDown, b.X, b.Y, Config.CoinsPerBoss));
                    }
                    break;
                }
            }
        }

        private static bool Touch(Unit a, Unit b)
        {
            float dx = a.X - b.X, dy = a.Y - b.Y, r = a.Radius + b.Radius;
            return dx * dx + dy * dy < r * r;
        }

        // ---------- Win / lose ----------

        private void CheckEnd()
        {
            if (ReachedLine(Enemies) || ReachedLine(Bosses)) return;

            if (State != GameState.Playing || !WaveFullySpawned) return;
            if (AnyAlive(Enemies) || AnyAlive(Bosses)) return;
            if (Wave >= WaveCount)
            {
                State = GameState.Won;
                Events.Add(new GameEvent(EventKind.Won, 0, 0));
            }
            else
            {
                State = GameState.WaveBreak;
                breakTimer = Config.WaveBreak;
            }
        }

        private bool ReachedLine(List<Unit> list)
        {
            foreach (var e in list)
            {
                if (e.Dead || e.Y + e.Radius < Config.DefenseLineY) continue;
                State = GameState.Lost;
                Events.Add(new GameEvent(EventKind.Lost, e.X, e.Y));
                return true;
            }
            return false;
        }

        private static bool AnyAlive(List<Unit> list)
        {
            foreach (var u in list) if (!u.Dead) return true;
            return false;
        }

        // Dead units leave the lists in one pass at the end of the step and go back to the pool
        private void RemoveDead(List<Unit> list)
        {
            int w = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var u = list[i];
                if (u.Dead) pool.Push(u);
                else list[w++] = u;
            }
            list.RemoveRange(w, list.Count - w);
        }

        // ---------- Helpers ----------

        private float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
