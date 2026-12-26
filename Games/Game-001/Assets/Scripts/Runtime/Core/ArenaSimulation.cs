using System;
using UnityEngine;

namespace ProjectGF.PrismRicochet
{
    public struct BlockSlot
    {
        public bool Active;
        public int Col;
        public int Row;
        public float VisualRow;
        public int Hp;
        public int MaxHp;
        public BlockKind Kind;
        public float HitFlash;
        public float ScalePop;
    }

    public struct OrbSlot
    {
        public bool Active;
        public bool IsGhost;
        public int LaunchIndex;
        public int WallBounces;
        public Vector2 Position;
        public Vector2 Velocity;
    }

    public struct BoltFx
    {
        public bool Active;
        public Vector2 Start;
        public Vector2 End;
        public float Life;
    }

    public struct RingFx
    {
        public bool Active;
        public Vector2 Center;
        public float Radius;
        public float MaxRadius;
        public float Life;
        public Color Color;
    }

    /// <summary>
    /// Per-frame audio/VFX signal counters avoiding per-hit delegate allocations.
    /// </summary>
    public struct SimulationFrameSignals
    {
        public int Launches;
        public int Hits;
        public int Shatters;
        public int Novas;
        public int Pickups;
        public int Splits;
        public int Lightnings;
        public int LastCombo;
        public bool DraftOpened;
        public bool DangerBreached;
        public bool WaveAdvanced;

        public void Clear()
        {
            Launches = 0;
            Hits = 0;
            Shatters = 0;
            Novas = 0;
            Pickups = 0;
            Splits = 0;
            Lightnings = 0;
            LastCombo = 0;
            DraftOpened = false;
            DangerBreached = false;
            WaveAdvanced = false;
        }
    }

    /// <summary>
    /// Pure C# zero-allocation runtime simulation of Prism Ricochet.
    /// Testable headlessly in EditMode without MonoBehaviour / Scene dependencies.
    /// </summary>
    public sealed class ArenaSimulation
    {
        public readonly BlockSlot[] Blocks = new BlockSlot[PrismConfig.MaxBlocks];
        public readonly OrbSlot[] Orbs = new OrbSlot[PrismConfig.MaxOrbs];
        public readonly BoltFx[] Bolts = new BoltFx[PrismConfig.MaxFx];
        public readonly RingFx[] Rings = new RingFx[PrismConfig.MaxFx];
        public readonly int[] PerkStacks = new int[PerkCatalog.Count];
        public readonly PerkId[] CurrentDraftChoices = new PerkId[3];

        public SimulationFrameSignals Signals;

        private readonly System.Random _rng;
        private readonly int[] _colShuffle = new int[PrismConfig.Cols];
        private readonly PerkId[] _perkScratch = new PerkId[PerkCatalog.Count];

        public GamePhase Phase { get; private set; } = GamePhase.Start;
        public int Wave { get; private set; } = 1;
        public int Score { get; private set; }
        public int BestScore { get; private set; }
        public int BestWave { get; private set; } = 1;
        public int OrbCount { get; private set; } = 1;
        public int PendingBonusOrbs { get; private set; }
        public float LaunchX { get; private set; }
        public bool HasNextLaunchX { get; private set; }
        public float NextLaunchX { get; private set; }
        public float AimAngleRad { get; private set; } = Mathf.PI * 0.5f;

        public int LaunchQueue { get; private set; }
        public int LaunchedThisTurn { get; private set; }
        public int Combo { get; private set; }
        public float SpeedMultiplier { get; private set; } = 1.0f;
        public float TurnElapsedSec { get; private set; }
        public float ScreenShake { get; private set; }
        public bool ReviveUsed { get; private set; }
        public bool RerolledThisDraft { get; private set; }

        private float _launchCooldown;
        private float _hitStopSec;
        private readonly IAnalyticsService _analytics;

        public ArenaSimulation(IAnalyticsService analytics = null, int? seed = null)
        {
            _analytics = analytics;
            _rng = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
        }

        public void LoadPersistentBests(int bestScore, int bestWave)
        {
            BestScore = Mathf.Max(0, bestScore);
            BestWave = Mathf.Max(1, bestWave);
        }

        public void StartNewRun()
        {
            Signals.Clear();
            Wave = 1;
            Score = 0;
            OrbCount = 1;
            PendingBonusOrbs = 0;
            LaunchX = 0f;
            HasNextLaunchX = false;
            AimAngleRad = Mathf.PI * 0.5f;
            LaunchQueue = 0;
            LaunchedThisTurn = 0;
            Combo = 0;
            SpeedMultiplier = 1.0f;
            TurnElapsedSec = 0f;
            ScreenShake = 0f;
            ReviveUsed = false;
            RerolledThisDraft = false;
            _hitStopSec = 0f;

            Array.Clear(Blocks, 0, Blocks.Length);
            Array.Clear(Orbs, 0, Orbs.Length);
            Array.Clear(Bolts, 0, Bolts.Length);
            Array.Clear(Rings, 0, Rings.Length);
            Array.Clear(PerkStacks, 0, PerkStacks.Length);

            Phase = GamePhase.Aim;
            SpawnWaveRow(1);
            _analytics?.LogRunStart(BestScore);
        }

        public void SetAimAngle(float rawAngleRad)
        {
            AimAngleRad = PrismConfig.ClampAimAngleRadians(rawAngleRad);
        }

        public void SetAimTowardsWorldPoint(Vector2 worldTarget, Vector2? dragOriginWorld = null)
        {
            Vector2 launchOrigin = new Vector2(LaunchX, PrismConfig.ArenaBottom);
            Vector2 delta = worldTarget - launchOrigin;

            // Slingshot pull-back fallback if thumb drags below launch line
            if (delta.y < -0.25f && dragOriginWorld.HasValue)
            {
                delta = dragOriginWorld.Value - worldTarget;
            }

            if (delta.sqrMagnitude < 0.04f) return;
            float angle = Mathf.Atan2(delta.y, delta.x);
            AimAngleRad = PrismConfig.ClampAimAngleRadians(angle);
        }

        public bool FireVolley()
        {
            if (Phase != GamePhase.Aim) return false;
            Phase = GamePhase.Firing;
            LaunchQueue = OrbCount;
            _launchCooldown = 0f;
            LaunchedThisTurn = 0;
            HasNextLaunchX = false;
            Combo = 0;
            SpeedMultiplier = 1.0f;
            TurnElapsedSec = 0f;
            return true;
        }

        public void ToggleFastForward()
        {
            if (Phase != GamePhase.Firing) return;
            SpeedMultiplier = SpeedMultiplier >= 2.0f ? 1.0f : PrismConfig.FastSpeedMultiplier;
        }

        public void RecallOrbs()
        {
            if (Phase != GamePhase.Firing) return;
            LaunchQueue = 0;
            for (int i = 0; i < Orbs.Length; i++)
            {
                Orbs[i].Active = false;
            }
            FinishTurn();
        }

        public void Step(float dt)
        {
            Signals.Clear();
            if (dt <= 0f) return;

            if (_hitStopSec > 0f)
            {
                _hitStopSec -= dt;
                return;
            }

            // Smooth block drop animation & flash decay
            float rowLerp = Mathf.Min(1f, dt * 14f);
            for (int i = 0; i < Blocks.Length; i++)
            {
                if (!Blocks[i].Active) continue;
                Blocks[i].VisualRow += (Blocks[i].Row - Blocks[i].VisualRow) * rowLerp;
                if (Blocks[i].HitFlash > 0f)
                    Blocks[i].HitFlash = Mathf.Max(0f, Blocks[i].HitFlash - dt * 7f);
                if (Blocks[i].ScalePop > 0f)
                    Blocks[i].ScalePop = Mathf.Max(0f, Blocks[i].ScalePop - dt * 2.2f);
            }

            if (ScreenShake > 0f)
                ScreenShake = Mathf.Max(0f, ScreenShake - dt * 24f);

            for (int i = 0; i < Bolts.Length; i++)
            {
                if (!Bolts[i].Active) continue;
                Bolts[i].Life -= dt;
                if (Bolts[i].Life <= 0f) Bolts[i].Active = false;
            }

            for (int i = 0; i < Rings.Length; i++)
            {
                if (!Rings[i].Active) continue;
                Rings[i].Life -= dt;
                Rings[i].Radius += (Rings[i].MaxRadius - Rings[i].Radius) * Mathf.Min(1f, dt * 15f);
                if (Rings[i].Life <= 0f) Rings[i].Active = false;
            }

            if (Phase != GamePhase.Firing) return;

            float effDt = dt * SpeedMultiplier;
            TurnElapsedSec += effDt;

            if (TurnElapsedSec > PrismConfig.AutoAccelAfterSec && SpeedMultiplier < PrismConfig.FastSpeedMultiplier)
            {
                SpeedMultiplier = PrismConfig.FastSpeedMultiplier;
            }

            if (TurnElapsedSec > PrismConfig.HardRecallSec)
            {
                RecallOrbs();
                return;
            }

            // Staggered orb launch queue
            if (LaunchQueue > 0)
            {
                _launchCooldown -= effDt;
                while (LaunchQueue > 0 && _launchCooldown <= 0f)
                {
                    LaunchQueue--;
                    LaunchedThisTurn++;
                    _launchCooldown += PrismConfig.LaunchIntervalSec;

                    Vector2 vel = new Vector2(Mathf.Cos(AimAngleRad), Mathf.Sin(AimAngleRad)) * PrismConfig.OrbSpeed;
                    SpawnOrb(new Vector2(LaunchX, PrismConfig.ArenaBottom + PrismConfig.OrbRadius + 0.02f), vel, false, LaunchedThisTurn, 0);
                    if ((LaunchedThisTurn & 1) == 1)
                    {
                        Signals.Launches++;
                    }
                }
            }

            // Sub-stepped ball kinematics (prevents tunneling through blocks at 2.2x speed)
            float subDt = effDt / PrismConfig.PhysicsSubsteps;
            int dmgPerHit = 1 + PerkStacks[(int)PerkId.PlasmaCore];
            int splitStacks = PerkStacks[(int)PerkId.RicochetSplit];

            for (int s = 0; s < PrismConfig.PhysicsSubsteps; s++)
            {
                StepOrbsSubstep(subDt, dmgPerHit, splitStacks);
            }

            // Check if all launched orbs have returned
            if (LaunchQueue <= 0 && CountActiveOrbs() == 0)
            {
                FinishTurn();
            }
        }

        private void StepOrbsSubstep(float subDt, int dmgPerHit, int splitStacks)
        {
            float minX = PrismConfig.ArenaLeft + PrismConfig.OrbRadius;
            float maxX = PrismConfig.ArenaRight - PrismConfig.OrbRadius;
            float maxY = PrismConfig.ArenaTop - PrismConfig.OrbRadius;
            float rSq = PrismConfig.OrbRadius * PrismConfig.OrbRadius;

            for (int i = 0; i < Orbs.Length; i++)
            {
                if (!Orbs[i].Active) continue;

                Vector2 pos = Orbs[i].Position + Orbs[i].Velocity * subDt;
                Vector2 vel = Orbs[i].Velocity;
                bool hitWall = false;

                if (pos.x < minX)
                {
                    pos.x = minX;
                    vel.x = Mathf.Abs(vel.x);
                    hitWall = true;
                }
                else if (pos.x > maxX)
                {
                    pos.x = maxX;
                    vel.x = -Mathf.Abs(vel.x);
                    hitWall = true;
                }

                if (pos.y > maxY)
                {
                    pos.y = maxY;
                    vel.y = -Mathf.Abs(vel.y);
                    hitWall = true;
                }

                if (hitWall)
                {
                    Orbs[i].WallBounces++;
                    // Slight vertical nudge if trajectory gets nearly horizontal
                    if (Mathf.Abs(vel.y) < PrismConfig.OrbSpeed * 0.12f)
                    {
                        float signY = vel.y >= 0f ? 1f : -1f;
                        vel.y = signY * PrismConfig.OrbSpeed * 0.15f;
                        vel = vel.normalized * PrismConfig.OrbSpeed;
                    }

                    // Ricochet Split Synergy: first wall bounce of every 4th primary orb spawns ghost orb
                    if (splitStacks > 0 && !Orbs[i].IsGhost && Orbs[i].WallBounces == 1 && (Orbs[i].LaunchIndex % 4 == 0))
                    {
                        float baseAng = Mathf.Atan2(vel.y, vel.x);
                        float splitAng = baseAng + (vel.x > 0f ? 0.25f : -0.25f);
                        Vector2 ghostVel = new Vector2(Mathf.Cos(splitAng), Mathf.Sin(splitAng)) * PrismConfig.OrbSpeed;
                        if (SpawnOrb(pos, ghostVel, true, Orbs[i].LaunchIndex, 1))
                        {
                            Signals.Splits++;
                        }
                    }
                }

                // Bottom return check
                if (pos.y <= PrismConfig.ArenaBottom && vel.y < 0f)
                {
                    Orbs[i].Active = false;
                    if (!Orbs[i].IsGhost && !HasNextLaunchX)
                    {
                        HasNextLaunchX = true;
                        NextLaunchX = Mathf.Clamp(pos.x, minX + 0.08f, maxX - 0.08f);
                    }
                    continue;
                }

                // Block & Pickup collisions
                for (int b = 0; b < Blocks.Length; b++)
                {
                    if (!Blocks[b].Active || Blocks[b].Hp <= 0) continue;

                    Rect rect = PrismConfig.GridToWorldRect(Blocks[b].Col, Blocks[b].Row);
                    if (Blocks[b].Kind == BlockKind.Pickup)
                    {
                        Vector2 center = rect.center;
                        float pickupR = PrismConfig.OrbRadius + Mathf.Min(rect.width, rect.height) * 0.32f;
                        if ((pos - center).sqrMagnitude < pickupR * pickupR)
                        {
                            Blocks[b].Hp = 0;
                            Blocks[b].Active = false;
                            PendingBonusOrbs++;
                            Signals.Pickups++;
                            SpawnRing(center, 0.55f, new Color(0.20f, 0.83f, 0.60f, 1f));
                        }
                        continue;
                    }

                    // Circle vs AABB closest point
                    float cx = Mathf.Clamp(pos.x, rect.xMin, rect.xMax);
                    float cy = Mathf.Clamp(pos.y, rect.yMin, rect.yMax);
                    float dx = pos.x - cx;
                    float dy = pos.y - cy;
                    float d2 = dx * dx + dy * dy;

                    if (d2 < rSq)
                    {
                        float dist = Mathf.Sqrt(d2);
                        float nx, ny;
                        if (dist > 0.0001f)
                        {
                            nx = dx / dist;
                            ny = dy / dist;
                        }
                        else
                        {
                            nx = 0f;
                            ny = vel.y >= 0f ? -1f : 1f;
                        }

                        pos.x = cx + nx * (PrismConfig.OrbRadius + 0.01f);
                        pos.y = cy + ny * (PrismConfig.OrbRadius + 0.01f);

                        if (Mathf.Abs(nx) > Mathf.Abs(ny))
                        {
                            vel.x = Mathf.Abs(vel.x) * (nx >= 0f ? 1f : -1f);
                        }
                        else
                        {
                            vel.y = Mathf.Abs(vel.y) * (ny >= 0f ? 1f : -1f);
                        }

                        Orbs[i].Position = pos;
                        Orbs[i].Velocity = vel;
                        DamageBlock(b, dmgPerHit, i);
                        pos = Orbs[i].Position;
                        vel = Orbs[i].Velocity;
                        break;
                    }
                }

                Orbs[i].Position = pos;
                Orbs[i].Velocity = vel;
            }
        }

        private void DamageBlock(int blockIndex, int damage, int sourceOrbIndex)
        {
            if (!Blocks[blockIndex].Active || Blocks[blockIndex].Hp <= 0) return;

            Blocks[blockIndex].Hp -= damage;
            Blocks[blockIndex].HitFlash = 1.0f;
            Blocks[blockIndex].ScalePop = 0.22f;

            Combo++;
            Signals.LastCombo = Combo;
            Score += damage * (1 + (Combo / 8));
            if (Score > BestScore) BestScore = Score;

            Vector2 center = PrismConfig.GridToWorldCenter(Blocks[blockIndex].Col, Blocks[blockIndex].Row);
            BlockKind kind = Blocks[blockIndex].Kind;

            // Prism Splitter spawns a ghost orb on primary orb hit
            if (kind == BlockKind.Splitter && sourceOrbIndex >= 0 && !Orbs[sourceOrbIndex].IsGhost)
            {
                Vector2 srcVel = Orbs[sourceOrbIndex].Velocity;
                float baseAngle = Mathf.Atan2(srcVel.y, srcVel.x);
                float offset = _rng.NextDouble() < 0.5 ? 0.36f : -0.36f;
                Vector2 ghostVel = new Vector2(Mathf.Cos(baseAngle + offset), Mathf.Sin(baseAngle + offset)) * PrismConfig.OrbSpeed;
                if (SpawnOrb(Orbs[sourceOrbIndex].Position, ghostVel, true, Orbs[sourceOrbIndex].LaunchIndex, 0))
                {
                    Signals.Splits++;
                    SpawnRing(center, 0.9f, new Color(0.75f, 0.52f, 0.99f, 1f));
                }
            }

            // Chain Lightning Synergy (zero-alloc nearest-2 search)
            int lightningStacks = PerkStacks[(int)PerkId.ChainLightning];
            if (lightningStacks > 0 && sourceOrbIndex >= 0)
            {
                double chance = Math.Min(0.65, 0.24 + lightningStacks * 0.08);
                if (_rng.NextDouble() < chance)
                {
                    FindTwoNearestEnemyBlocks(blockIndex, center, out int nearA, out int nearB);
                    if (nearA >= 0)
                    {
                        Signals.Lightnings++;
                        SpawnBolt(center, PrismConfig.GridToWorldCenter(Blocks[nearA].Col, Blocks[nearA].Row));
                        DamageBlock(nearA, lightningStacks, -1);
                    }
                    if (nearB >= 0)
                    {
                        SpawnBolt(center, PrismConfig.GridToWorldCenter(Blocks[nearB].Col, Blocks[nearB].Row));
                        DamageBlock(nearB, lightningStacks, -1);
                    }
                }
            }

            if (Blocks[blockIndex].Hp <= 0)
            {
                int shatteredCol = Blocks[blockIndex].Col;
                int shatteredRow = Blocks[blockIndex].Row;
                Blocks[blockIndex].Active = false;

                Signals.Shatters++;
                ScreenShake = Mathf.Min(0.35f, ScreenShake + 0.09f);
                _hitStopSec = 0.010f;
                SpawnRing(center, 0.85f, Color.white);

                // Nova Bomb Core OR Nova Resonance Synergy splash damage (3x3 neighborhood)
                int novaStacks = PerkStacks[(int)PerkId.NovaResonance];
                if (kind == BlockKind.Nova || novaStacks > 0)
                {
                    int blastDmg = kind == BlockKind.Nova
                        ? Mathf.Max(2, Mathf.CeilToInt(Wave * 0.9f))
                        : novaStacks;

                    if (kind == BlockKind.Nova)
                    {
                        Signals.Novas++;
                        ScreenShake = 0.42f;
                        SpawnRing(center, 1.9f, new Color(0.98f, 0.44f, 0.52f, 1f));
                    }
                    else
                    {
                        SpawnRing(center, 1.3f, new Color(0.98f, 0.44f, 0.52f, 1f));
                    }

                    for (int n = 0; n < Blocks.Length; n++)
                    {
                        if (!Blocks[n].Active || Blocks[n].Hp <= 0 || Blocks[n].Kind == BlockKind.Pickup) continue;
                        if (Mathf.Abs(Blocks[n].Col - shatteredCol) <= 1 && Mathf.Abs(Blocks[n].Row - shatteredRow) <= 1)
                        {
                            DamageBlock(n, blastDmg, -1);
                        }
                    }
                }
            }
            else
            {
                Signals.Hits++;
            }
        }

        private void FindTwoNearestEnemyBlocks(int excludeIndex, Vector2 origin, out int first, out int second)
        {
            first = -1;
            second = -1;
            float bestA = float.MaxValue;
            float bestB = float.MaxValue;

            for (int i = 0; i < Blocks.Length; i++)
            {
                if (i == excludeIndex || !Blocks[i].Active || Blocks[i].Hp <= 0 || Blocks[i].Kind == BlockKind.Pickup)
                    continue;

                Vector2 c = PrismConfig.GridToWorldCenter(Blocks[i].Col, Blocks[i].Row);
                float dSq = (c - origin).sqrMagnitude;
                if (dSq < bestA)
                {
                    bestB = bestA;
                    second = first;
                    bestA = dSq;
                    first = i;
                }
                else if (dSq < bestB)
                {
                    bestB = dSq;
                    second = i;
                }
            }
        }

        private void FinishTurn()
        {
            for (int i = 0; i < Orbs.Length; i++) Orbs[i].Active = false;

            if (HasNextLaunchX)
            {
                LaunchX = NextLaunchX;
                HasNextLaunchX = false;
            }

            OrbCount += PendingBonusOrbs;
            PendingBonusOrbs = 0;
            AdvanceWave();
        }

        private void AdvanceWave()
        {
            // Drop all surviving blocks 1 row
            for (int i = 0; i < Blocks.Length; i++)
            {
                if (!Blocks[i].Active) continue;
                Blocks[i].Row += 1;

                // Expire uncollected pickups that drift past bottom
                if (Blocks[i].Kind == BlockKind.Pickup && Blocks[i].Row >= PrismConfig.Rows)
                {
                    Blocks[i].Active = false;
                    Blocks[i].Hp = 0;
                }
            }

            // Cryo Shatter Synergy: weaken lowest enemy crystal row by 20% per stack (floor 45%)
            int cryoStacks = PerkStacks[(int)PerkId.CryoShatter];
            if (cryoStacks > 0)
            {
                int maxRow = -1;
                for (int i = 0; i < Blocks.Length; i++)
                {
                    if (Blocks[i].Active && Blocks[i].Kind != BlockKind.Pickup && Blocks[i].Row > maxRow)
                        maxRow = Blocks[i].Row;
                }

                if (maxRow >= 0)
                {
                    float factor = Mathf.Max(0.45f, 1.0f - 0.20f * cryoStacks);
                    for (int i = 0; i < Blocks.Length; i++)
                    {
                        if (Blocks[i].Active && Blocks[i].Kind != BlockKind.Pickup && Blocks[i].Row == maxRow && Blocks[i].Hp > 1)
                        {
                            Blocks[i].Hp = Mathf.Max(1, Mathf.FloorToInt(Blocks[i].Hp * factor));
                        }
                    }
                }
            }

            // Check Danger Breach (any non-pickup block reaching Row >= PrismConfig.Rows)
            bool breached = false;
            for (int i = 0; i < Blocks.Length; i++)
            {
                if (Blocks[i].Active && Blocks[i].Kind != BlockKind.Pickup && Blocks[i].Row >= PrismConfig.Rows)
                {
                    breached = true;
                    break;
                }
            }

            if (breached)
            {
                Phase = GamePhase.GameOver;
                Signals.DangerBreached = true;
                if (!ReviveUsed)
                {
                    _analytics?.LogAdOfferShown("emergency_revive", Wave);
                }
                return;
            }

            Wave++;
            if (Wave > BestWave) BestWave = Wave;
            Signals.WaveAdvanced = true;
            SpawnWaveRow(Wave);
            _analytics?.LogWaveReached(Wave, OrbCount, Score);

            // Every 4 waves (Wave 5, 9, 13, ...), trigger 3-card Roguelite Synergy Draft
            if (Wave > 1 && ((Wave - 1) % PrismConfig.DraftInterval == 0))
            {
                OpenPerkDraft(false);
            }
            else
            {
                Phase = GamePhase.Aim;
            }
        }

        public void OpenPerkDraft(bool isReroll)
        {
            Phase = GamePhase.PerkDraft;
            if (!isReroll) RerolledThisDraft = false;
            PerkCatalog.SampleThreeChoices(_rng, _perkScratch, CurrentDraftChoices);
            Signals.DraftOpened = true;
            _analytics?.LogAdOfferShown("perk_reroll", Wave);
        }

        public bool SelectDraftChoice(int choiceIndex)
        {
            if (Phase != GamePhase.PerkDraft || choiceIndex < 0 || choiceIndex >= 3) return false;
            return ApplyPerk(CurrentDraftChoices[choiceIndex]);
        }

        public bool ApplyPerk(PerkId perkId)
        {
            int idx = (int)perkId;
            PerkStacks[idx]++;
            if (perkId == PerkId.PrismVolley)
            {
                OrbCount += 3;
            }

            PerkDefinition def = PerkCatalog.Get(perkId);
            _analytics?.LogPerkSelected(def.Key, PerkStacks[idx], Wave);

            if (Phase == GamePhase.PerkDraft)
            {
                Phase = GamePhase.Aim;
            }
            return true;
        }

        public void BeginSimulatedRewardedAd()
        {
            Phase = GamePhase.RewardedAd;
        }

        public void CompleteRewardedPerkReroll()
        {
            RerolledThisDraft = true;
            _analytics?.LogAdRewardedCompleted("perk_reroll", Wave);
            OpenPerkDraft(true);
        }

        /// <summary>
        /// Emergency Push-Back Revive (GDD Section 1 & 3):
        /// Clears the bottom 3 dangerous rows (Row >= Rows - 2) once per run.
        /// </summary>
        public bool ExecuteEmergencyPushBackRevive()
        {
            if (ReviveUsed) return false;
            ReviveUsed = true;

            int clearThresholdRow = PrismConfig.Rows - 2; // Clears rows 7, 8, and breached row 9
            for (int i = 0; i < Blocks.Length; i++)
            {
                if (Blocks[i].Active && Blocks[i].Row >= clearThresholdRow)
                {
                    Blocks[i].Active = false;
                    Blocks[i].Hp = 0;
                }
            }

            ScreenShake = 0.40f;
            Phase = GamePhase.Aim;
            _analytics?.LogAdRewardedCompleted("emergency_revive", Wave);
            return true;
        }

        /// <summary>
        /// Zero-allocation predictive multi-bounce laser raycast.
        /// Writes vertices into caller's pre-allocated pointsBuffer and returns point count.
        /// </summary>
        public int TraceAimPreview(Vector2[] pointsBuffer, int maxWallBounces = 2)
        {
            if (pointsBuffer == null || pointsBuffer.Length < 2) return 0;

            int count = 0;
            Vector2 pos = new Vector2(LaunchX, PrismConfig.ArenaBottom + PrismConfig.OrbRadius + 0.02f);
            pointsBuffer[count++] = pos;

            Vector2 dir = new Vector2(Mathf.Cos(AimAngleRad), Mathf.Sin(AimAngleRad));
            const float step = 0.11f;
            const int maxSteps = 220;

            float minX = PrismConfig.ArenaLeft + PrismConfig.OrbRadius;
            float maxX = PrismConfig.ArenaRight - PrismConfig.OrbRadius;
            float maxY = PrismConfig.ArenaTop - PrismConfig.OrbRadius;
            int bounces = 0;

            for (int i = 0; i < maxSteps && count < pointsBuffer.Length - 1; i++)
            {
                pos += dir * step;

                if (pos.x < minX)
                {
                    pos.x = minX;
                    dir.x = Mathf.Abs(dir.x);
                    pointsBuffer[count++] = pos;
                    bounces++;
                }
                else if (pos.x > maxX)
                {
                    pos.x = maxX;
                    dir.x = -Mathf.Abs(dir.x);
                    pointsBuffer[count++] = pos;
                    bounces++;
                }

                if (pos.y > maxY && count < pointsBuffer.Length - 1)
                {
                    pos.y = maxY;
                    dir.y = -Mathf.Abs(dir.y);
                    pointsBuffer[count++] = pos;
                    bounces++;
                }

                bool hitCrystal = false;
                for (int b = 0; b < Blocks.Length; b++)
                {
                    if (!Blocks[b].Active || Blocks[b].Hp <= 0 || Blocks[b].Kind == BlockKind.Pickup) continue;
                    Rect r = PrismConfig.GridToWorldRect(Blocks[b].Col, Blocks[b].VisualRow);
                    if (pos.x + PrismConfig.OrbRadius > r.xMin &&
                        pos.x - PrismConfig.OrbRadius < r.xMax &&
                        pos.y + PrismConfig.OrbRadius > r.yMin &&
                        pos.y - PrismConfig.OrbRadius < r.yMax)
                    {
                        hitCrystal = true;
                        break;
                    }
                }

                if (hitCrystal || bounces > maxWallBounces || pos.y < PrismConfig.ArenaBottom)
                {
                    pointsBuffer[count++] = pos;
                    return count;
                }
            }

            if (count < pointsBuffer.Length)
            {
                pointsBuffer[count++] = pos;
            }
            return count;
        }

        public bool IsDangerImminent()
        {
            for (int i = 0; i < Blocks.Length; i++)
            {
                if (Blocks[i].Active && Blocks[i].Kind != BlockKind.Pickup && Blocks[i].Row >= PrismConfig.Rows - 1)
                    return true;
            }
            return false;
        }

        public int CountActiveBlocks()
        {
            int c = 0;
            for (int i = 0; i < Blocks.Length; i++)
            {
                if (Blocks[i].Active && Blocks[i].Hp > 0) c++;
            }
            return c;
        }

        public int CountActiveOrbs()
        {
            int c = 0;
            for (int i = 0; i < Orbs.Length; i++)
            {
                if (Orbs[i].Active) c++;
            }
            return c;
        }

        public int SpawnCustomBlock(int col, int row, int hp, BlockKind kind)
        {
            for (int i = 0; i < Blocks.Length; i++)
            {
                if (!Blocks[i].Active)
                {
                    Blocks[i] = new BlockSlot
                    {
                        Active = true,
                        Col = col,
                        Row = row,
                        VisualRow = row,
                        Hp = hp,
                        MaxHp = hp,
                        Kind = kind,
                        HitFlash = 0f,
                        ScalePop = 0f
                    };
                    return i;
                }
            }
            return -1;
        }

        private void SpawnWaveRow(int waveNum)
        {
            for (int c = 0; c < PrismConfig.Cols; c++) _colShuffle[c] = c;
            for (int i = PrismConfig.Cols - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                int tmp = _colShuffle[i];
                _colShuffle[i] = _colShuffle[j];
                _colShuffle[j] = tmp;
            }

            int cursor = PrismConfig.Cols - 1;

            // Guaranteed +1 Orb pickup every wave (GDD Section 2)
            int pickupCol = _colShuffle[cursor--];
            InsertSpawnedBlock(pickupCol, 1, 1, BlockKind.Pickup);

            int baseHp = PrismConfig.CalculateBaseBlockHp(waveNum);
            int extra = waveNum > 6 ? 1 : 0;
            int count = Mathf.Clamp(2 + _rng.Next(3) + extra, 2, PrismConfig.Cols - 1);

            for (int i = 0; i < count && cursor >= 0; i++)
            {
                int col = _colShuffle[cursor--];
                double roll = _rng.NextDouble();
                BlockKind kind = BlockKind.Normal;
                int hp = baseHp;

                if (waveNum >= 2 && roll < 0.11)
                {
                    kind = BlockKind.Nova;
                    hp = Mathf.Max(1, Mathf.RoundToInt(baseHp * 0.85f));
                }
                else if (waveNum >= 2 && roll < 0.21)
                {
                    kind = BlockKind.Splitter;
                    hp = Mathf.Max(1, Mathf.RoundToInt(baseHp * 0.75f));
                }
                else if (waveNum >= 5 && roll > 0.82)
                {
                    hp = Mathf.RoundToInt(baseHp * 2.0f); // 2x Elite Crystal from Wave 5+
                }

                InsertSpawnedBlock(col, 1, hp, kind);
            }
        }

        private void InsertSpawnedBlock(int col, int row, int hp, BlockKind kind)
        {
            for (int i = 0; i < Blocks.Length; i++)
            {
                if (!Blocks[i].Active)
                {
                    Blocks[i] = new BlockSlot
                    {
                        Active = true,
                        Col = col,
                        Row = row,
                        VisualRow = 0f,
                        Hp = hp,
                        MaxHp = hp,
                        Kind = kind,
                        HitFlash = 0f,
                        ScalePop = 0f
                    };
                    return;
                }
            }
        }

        private bool SpawnOrb(Vector2 pos, Vector2 vel, bool isGhost, int launchIdx, int wallBounces)
        {
            for (int i = 0; i < Orbs.Length; i++)
            {
                if (!Orbs[i].Active)
                {
                    Orbs[i] = new OrbSlot
                    {
                        Active = true,
                        IsGhost = isGhost,
                        LaunchIndex = launchIdx,
                        WallBounces = wallBounces,
                        Position = pos,
                        Velocity = vel
                    };
                    return true;
                }
            }
            return false;
        }

        private void SpawnBolt(Vector2 start, Vector2 end)
        {
            for (int i = 0; i < Bolts.Length; i++)
            {
                if (!Bolts[i].Active)
                {
                    Bolts[i] = new BoltFx { Active = true, Start = start, End = end, Life = 0.16f };
                    return;
                }
            }
        }

        private void SpawnRing(Vector2 center, float maxRadius, Color color)
        {
            for (int i = 0; i < Rings.Length; i++)
            {
                if (!Rings[i].Active)
                {
                    Rings[i] = new RingFx
                    {
                        Active = true,
                        Center = center,
                        Radius = 0.12f,
                        MaxRadius = maxRadius,
                        Life = 0.26f,
                        Color = color
                    };
                    return;
                }
            }
        }
    }
}
