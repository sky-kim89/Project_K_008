using Vessel.Core.Content;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    /// <summary>
    /// 접촉 피해, 발사체(전진·유도·궤도·되돌아옴·튕김·관통·폭발·불똥·꼬리), 적 사망 → 구슬 + 사건, 사망 정리.
    /// 격자 질의 결과 배열: 발사체 맞음 = QueryScratch, 폭발 = ExplodeScratch (서로 안 겹치게).
    /// </summary>
    public static class Combat
    {
        const float Dt = Balance.Dt;

        /// <summary>단순 발사체 하나를 놓음(M1 시그니처 유지). 가득 차면 null.</summary>
        public static Projectile SpawnProjectile(RunState s, int kind, Vec2 pos, Vec2 vel, float radius, float damage, float life, int pierce, float knockback)
        {
            Projectile p = s.Projectiles.Add();
            if (p == null) return null;
            p.Id = s.NextId();
            p.Kind = kind;
            p.Slot = -1;
            p.P = null;
            p.ColorTier = 0;
            p.Pos = pos;
            p.PrevPos = pos;
            p.Origin = pos;
            p.Vel = vel;
            p.Radius = radius;
            p.Damage = damage;
            p.Life = life;
            p.Travelled = 0f;
            p.MaxRange = float.MaxValue;
            p.PierceLeft = pierce;
            p.BounceLeft = 0;
            p.WallBounceLeft = 0;
            p.ExplodeRadius = 0f;
            p.SplitCount = 0;
            p.SplitShare = 0f;
            p.ExplodeAtEnd = false;
            p.Homing = false;
            p.Hostile = false;
            p.Phase = ProjectilePhase.Out;
            p.OrbitMode = false;
            p.SlotVersion = 0;
            p.OrbitAngle = p.OrbitRadius = p.OrbitSpeed = p.OrbitAge = p.OrbitTurned = 0f;
            p.RehitTimer = 0f;
            p.TrailTimer = 0f;
            p.Knockback = knockback;
            p.HitCount = 0;
            p.Dead = false;
            return p;
        }

        public static void UpdateProjectiles(RunState s)
        {
            var projectiles = s.Projectiles;
            for (int i = 0; i < projectiles.Count; i++)
            {
                Projectile p = projectiles[i];
                if (p.Dead) continue;
                if (p.Hostile) { UpdateHostile(s, p); continue; }
                if (p.OrbitMode) { UpdateOrbit(s, p); continue; }
                Move(s, p);
                if (p.Dead) continue;
                HitEnemies(s, p);
                if (p.Dead) continue;
                Trail(s, p);
            }
        }

        static void Move(RunState s, Projectile p)
        {
            Player pl = s.Player;
            SkillParams P = p.P;

            if (p.Homing && p.Phase == ProjectilePhase.Out)
            {
                int t = s.Grid.Nearest(p.Pos, Balance.HomingSeek);
                if (t >= 0)
                {
                    Vec2 want = (s.Enemies[t].Pos - p.Pos).Normalized;
                    float speed = p.Vel.Length;
                    Vec2 cur = speed > 0f ? p.Vel / speed : want;
                    float maxTurn = Balance.HomingTurnDeg * Dt * MathX.Deg2Rad;
                    float cross = cur.X * want.Y - cur.Y * want.X;
                    float dot = Vec2.Dot(cur, want);
                    float ang = MathX.Atan2(cross, dot);
                    if (ang > maxTurn) ang = maxTurn;
                    if (ang < -maxTurn) ang = -maxTurn;
                    p.Vel = cur.Rotate(ang * MathX.Rad2Deg) * speed;
                }
            }

            if (p.Phase == ProjectilePhase.Orbiting)
            {
                // 되돌아오기 전 몸 주위 한 바퀴: 반경이 현재 거리에서 2.5칸으로 줄며 돎
                float step = 360f * Dt / 0.8f;
                p.OrbitAngle += step;
                p.OrbitTurned += step;
                p.OrbitRadius = MathX.Lerp(p.OrbitRadius, 2.5f, 0.15f);
                Vec2 prev = p.Pos;
                p.Pos = pl.Pos + Vec2.FromAngle(p.OrbitAngle) * p.OrbitRadius;
                p.Vel = (p.Pos - prev) / Dt;
                if (p.OrbitTurned >= 360f) { p.Phase = ProjectilePhase.Returning; p.ForgetHits(); }
                return;
            }

            if (p.Phase == ProjectilePhase.Returning)
            {
                Vec2 to = pl.Pos - p.Pos;
                float dist = to.Length;
                float speed = P != null && P.Speed > 0f ? P.Speed * 1.2f : 10f;
                if (dist <= speed * Dt + 0.4f) { p.Dead = true; return; } // 손에 돌아옴(터지지 않음)
                p.Vel = to / dist * speed;
                p.Pos = p.Pos + p.Vel * Dt;
                p.Life -= Dt;
                if (p.Life <= 0f) p.Dead = true;
                return;
            }

            Vec2 before = p.Pos;
            p.Pos = p.Pos + p.Vel * Dt;
            p.Travelled += (p.Pos - before).Length;
            p.Life -= Dt;

            // 벽·기둥 튕김
            if (p.WallBounceLeft > 0)
            {
                bool bounced = false;
                if (p.Pos.X < Balance.MapEdgeMargin || p.Pos.X > Balance.MapSize - Balance.MapEdgeMargin) { p.Vel.X = -p.Vel.X; bounced = true; }
                if (p.Pos.Y < Balance.MapEdgeMargin || p.Pos.Y > Balance.MapSize - Balance.MapEdgeMargin) { p.Vel.Y = -p.Vel.Y; bounced = true; }
                for (int k = 0; k < s.Pillars.Length && !bounced; k++)
                {
                    Vec2 d = p.Pos - s.Pillars[k].Pos;
                    float rs = s.Pillars[k].Radius + p.Radius;
                    if (d.LengthSq < rs * rs)
                    {
                        Vec2 n = d.Normalized;
                        p.Vel = p.Vel - n * (2f * Vec2.Dot(p.Vel, n));
                        bounced = true;
                    }
                }
                if (bounced)
                {
                    p.WallBounceLeft--;
                    p.Pos = before + p.Vel * Dt;
                    p.Life += 0.6f; // 튕긴 뒤에도 날아갈 시간
                    p.MaxRange += 8f;
                    p.ForgetHits();
                }
            }

            bool outOfMap = p.Pos.X < 0f || p.Pos.Y < 0f || p.Pos.X > Balance.MapSize || p.Pos.Y > Balance.MapSize;
            bool rangeDone = p.Travelled >= p.MaxRange || p.Life <= 0f;
            if (P != null && P.Returns && (rangeDone || outOfMap))
            {
                if (P.OrbitBeforeReturn)
                {
                    p.Phase = ProjectilePhase.Orbiting;
                    Vec2 off = p.Pos - pl.Pos;
                    p.OrbitAngle = MathX.Atan2(off.Y, off.X) * MathX.Rad2Deg;
                    p.OrbitRadius = off.Length;
                    p.OrbitTurned = 0f;
                }
                else p.Phase = ProjectilePhase.Returning;
                p.Radius *= P.ReturnGrow;
                p.Life = 6f;
                p.ForgetHits();
                return;
            }
            if (outOfMap) { p.Dead = true; return; }
            if (rangeDone) Die(s, p, p.ExplodeAtEnd);
        }

        static void HitEnemies(RunState s, Projectile p)
        {
            int[] hits = s.QueryScratch;
            int n = s.Grid.QueryCircle(p.Pos, p.Radius, hits);
            for (int k = 0; k < n; k++)
            {
                int idx = hits[k];
                Enemy e = s.Enemies[idx];
                if (!e.Alive || p.AlreadyHit(e.Id)) continue;
                p.RememberHit(e.Id);
                s.Events.Add(SimEventType.ProjectileHit, p.Id, p.Pos, p.Damage, p.Kind);
                Vec2 dir = p.Vel.Normalized;
                if (p.P != null && p.P.PushAlong)
                {
                    // 꿰는 화살: 관통한 적을 화살 방향으로 남은 거리만큼 밀고 감
                    float left = MathX.Max(1.5f, MathX.Min(6f, p.MaxRange - p.Travelled));
                    PushEnemy(e, dir, left, 0.5f);
                    DamageEnemy(s, e, p.Damage, dir, 0f, p.Slot);
                }
                else DamageEnemy(s, e, p.Damage, dir, p.Knockback, p.Slot);
                if (p.P != null && p.P.SlowShare > 0f) { e.SlowShare = p.P.SlowShare; e.SlowTime = 1f; }
                if (p.P != null && p.P.ExplodeOnHit && p.ExplodeRadius > 0f) Explode(s, p.Pos, p.ExplodeRadius, p.Damage * 0.6f, 0.3f, p.Slot, p.Kind, p.ColorTier); // 혼불 연사

                if (p.PierceLeft > 0) { p.PierceLeft--; continue; }
                if (p.PierceLeft < 0) continue;
                if (p.BounceLeft > 0 && Ricochet(s, p, e)) continue;
                if (p.P != null && p.P.Returns && p.Phase == ProjectilePhase.Out) { continue; } // 되돌아오는 단검·검기는 맞아도 계속
                Die(s, p, true);
                return;
            }
        }

        /// <summary>튀는 화살: 안 맞힌 가장 가까운 다른 적에게 방향을 꺾음.</summary>
        static bool Ricochet(RunState s, Projectile p, Enemy from)
        {
            int best = -1;
            float bestSq = Balance.BounceSeek * Balance.BounceSeek;
            for (int i = 0; i < s.Enemies.Count; i++)
            {
                Enemy o = s.Enemies[i];
                if (!o.Alive || o == from || p.AlreadyHit(o.Id)) continue;
                float d = Vec2.DistanceSq(o.Pos, p.Pos);
                if (d < bestSq) { bestSq = d; best = i; }
            }
            if (best < 0) return false;
            float speed = p.Vel.Length;
            p.Vel = (s.Enemies[best].Pos - p.Pos).Normalized * speed;
            p.BounceLeft--;
            p.Life = MathX.Max(p.Life, 1f);
            p.MaxRange = p.Travelled + Balance.BounceSeek + 2f;
            return true;
        }

        static void Trail(RunState s, Projectile p)
        {
            SkillParams P = p.P;
            if (P == null || P.TrailInterval <= 0f) return;
            p.TrailTimer -= Dt;
            if (p.TrailTimer > 0f) return;
            p.TrailTimer = P.TrailInterval;
            Fields.SpawnArea(s, p.Kind, p.Slot, p.ColorTier, p.Pos, P.LingerRadius > 0f ? P.LingerRadius : p.Radius, P.LingerSeconds, P.LingerDps, 0f, false);
        }

        /// <summary>궤도 칼날·불구슬: 플레이어 둘레를 돎. 같은 적은 RehitInterval마다 다시 때림.</summary>
        static void UpdateOrbit(RunState s, Projectile p)
        {
            SkillRuntime rt = p.Slot >= 0 ? s.SlotAt(p.Slot) : null;
            if (rt == null || rt.Version != p.SlotVersion) { p.Dead = true; return; }
            SkillParams P = p.P;
            p.OrbitAge += Dt;
            p.OrbitAngle += p.OrbitSpeed * Dt;
            float r = p.OrbitRadius + (P.OrbitWobble > 0f ? P.OrbitWobble * MathX.Sin(p.OrbitAge * 2.5f) : 0f);
            Vec2 prev = p.Pos;
            p.Pos = s.Player.Pos + Vec2.FromAngle(p.OrbitAngle) * r;
            p.Vel = (p.Pos - prev) / Dt;
            p.RehitTimer -= Dt;
            if (p.RehitTimer <= 0f) { p.RehitTimer = P.RehitInterval; p.ForgetHits(); }

            int[] hits = s.QueryScratch;
            int n = s.Grid.QueryCircle(p.Pos, p.Radius, hits);
            for (int k = 0; k < n; k++)
            {
                Enemy e = s.Enemies[hits[k]];
                if (!e.Alive || p.AlreadyHit(e.Id)) continue;
                p.RememberHit(e.Id);
                Vec2 outward = (e.Pos - s.Player.Pos).Normalized;
                DamageEnemy(s, e, p.Damage, outward, p.Knockback, p.Slot);
                if (P.OrbitDetach)
                {
                    // 불씨 궤도 완성: 떨어져 나가 터짐 → 재사용 대기 뒤 Emitters가 다시 채움
                    Die(s, p, true);
                    return;
                }
            }
        }

        /// <summary>발사체가 끝남: 폭발 반경이 있으면 터지고, 불똥이 있으면 흩뿌림.</summary>
        static void Die(RunState s, Projectile p, bool explode)
        {
            p.Dead = true;
            if (p.P != null && p.P.ExplodeOnHit) explode = false; // 맞을 때마다 이미 터짐
            if (!explode || p.ExplodeRadius <= 0f) return;
            Explode(s, p.Pos, p.ExplodeRadius, p.Damage, 0.4f, p.Slot, p.Kind, p.ColorTier);
            if (p.SplitCount > 0) Splits(s, p.Pos, p.SplitCount, p.Damage * p.SplitShare, p.Kind, p.Slot, p.ColorTier, s.CombatRng.Range(0f, 360f));
        }

        /// <summary>터지는 자리에서 사방으로 작은 불똥(맞으면 작게 터짐). 불똥은 다시 갈라지지 않음.</summary>
        public static void Splits(RunState s, Vec2 pos, int count, float damage, int kind, int slot, int tier, float startDeg)
        {
            for (int k = 0; k < count; k++)
            {
                Vec2 dir = Vec2.FromAngle(startDeg + 360f * k / count);
                var sp = SpawnProjectile(s, kind, pos, dir * Balance.SplitSpeed, Balance.SplitRadius, damage, Balance.SplitLife, 0, 0.2f);
                if (sp == null) return;
                sp.Slot = slot;
                sp.ColorTier = tier;
                sp.ExplodeRadius = Balance.SplitExplode;
                sp.ExplodeAtEnd = true;
            }
        }

        /// <summary>원형 폭발: 반경 안 모든 적에게 피해 + 바깥으로 밀침. 사건 Explosion.</summary>
        public static void Explode(RunState s, Vec2 pos, float radius, float damage, float knockback, int slot, int skillIndex, int tier)
        {
            s.Events.Add(SimEventType.Explosion, tier, pos, radius, skillIndex);
            int[] hits = s.ExplodeScratch;
            int n = s.Grid.QueryCircle(pos, radius, hits);
            for (int k = 0; k < n; k++)
            {
                Enemy e = s.Enemies[hits[k]];
                if (!e.Alive) continue;
                DamageEnemy(s, e, damage, (e.Pos - pos).Normalized, knockback, slot);
            }
        }

        /// <summary>오래 밀기(꿰는 화살·끌어당김 등): 거리 dist를 seconds 동안 선형 감쇠로.</summary>
        public static void PushEnemy(Enemy e, Vec2 dir, float dist, float seconds)
        {
            float w = e.Weight > 0.01f ? e.Weight : 0.01f;
            float scaled = dist * MathX.Min(1f, 1f / w);
            e.KnockDuration = seconds;
            e.KnockTime = seconds;
            e.KnockVel = dir * (scaled / seconds);
        }

        public static void DamageEnemy(RunState s, Enemy e, float damage, Vec2 knockDir, float knockback)
        {
            DamageEnemy(s, e, damage, knockDir, knockback, -1);
        }

        /// <summary>
        /// 적에게 피해. 밀쳐 냄 거리 = knockback × (내 몸무게 ÷ 적 몸무게), 0.2초에 걸쳐(계획 1.4).
        /// slot ≥ 0이면 그 스킬 칸의 준 피해에 더함. 체력이 0 이하가 되면 처치(풀에서 빼는 건 틱 끝).
        /// </summary>
        public static void DamageEnemy(RunState s, Enemy e, float damage, Vec2 knockDir, float knockback, int slot)
        {
            if (!e.Alive) return;
            // 패시브: 마무리 일격(체력 30% 아래), 치명타(확률이 있을 때만 난수를 씀 — 없으면 M2와 같은 흐름)
            if (s.ExecuteBonus > 0f && e.Hp < e.MaxHp * Balance.ExecuteHpShare) damage *= 1f + s.ExecuteBonus;
            if (s.CritChance > 0f && s.CombatRng.Chance(s.CritChance)) damage *= Balance.CritBaseMultiplier + s.CritDamage;
            float before = e.Hp;
            e.Hp -= damage;
            float dealt = damage < before ? damage : before;
            s.DamageDealt += dealt;
            SkillRuntime rt = slot >= 0 ? s.SlotAt(slot) : null;
            if (rt != null) rt.DamageDealt += dealt;
            if (rt != null && rt.Current != null && rt.Current.HealPerHit > 0f)
            {
                // 피안개 선풍: 맞은 적에게서 핏방울이 날아와 회복
                Player pl = s.Player;
                if (pl.Hp > 0f && pl.Hp < pl.MaxHp)
                {
                    pl.Hp = MathX.Min(pl.MaxHp, pl.Hp + rt.Current.HealPerHit);
                    s.Events.Add(SimEventType.LifeDrop, e.Id, e.Pos, rt.Current.HealPerHit, slot);
                }
            }
            e.HitFlash = Balance.EnemyHitFlash;
            if (knockback > 0f && knockDir.LengthSq > 0f)
            {
                float dist = knockback * (s.Player.Weight / (e.Weight > 0.01f ? e.Weight : 0.01f));
                e.KnockVel = knockDir * (dist / Balance.KnockbackSeconds);
                e.KnockTime = Balance.KnockbackSeconds;
                e.KnockDuration = Balance.KnockbackSeconds;
            }
            s.Events.Add(SimEventType.EnemyHit, e.Id, e.Pos, damage, e.TypeIndex);
            if (e.Hp <= 0f) Kill(s, e, rt, slot);
        }

        static void Kill(RunState s, Enemy e, SkillRuntime rt, int slot)
        {
            s.Kills++;
            float value = Balance.OrbValue(s.Minutes) * e.XpMul * (e.IsElite ? Balance.EliteOrbMul : 1f);
            s.Events.Add(SimEventType.EnemyDied, e.Id, e.Pos, value, e.TypeIndex);
            Pickups.Drop(s, e.Pos, value);
            if (e.IsElite) s.EliteKills++;
            if (e.IsBoss && !s.BossKilled) { s.BossKilled = true; s.BossKillTime = s.TimeSeconds; } // 승리 (RunSim.CheckEnd)
            if (e.TypeIndex >= 0 && e.TypeIndex < s.KillsByType.Length) s.KillsByType[e.TypeIndex]++;
            if (rt != null && rt.Def != null && rt.Def.IsMovement) s.CloneKills++;
            if (s.KillHeal > 0f && s.Player.Hp > 0f) s.Player.Hp = MathX.Min(s.Player.MaxHp, s.Player.Hp + s.KillHeal);

            // 영혼 (정예 100%, 일반 0.4% × 각인 영혼 끌림) + 영혼로 불씨 (정예 100%) — 기획서 4.8·4.9
            EnemyDef def = Enemies.Get(e.TypeIndex);
            if (def.SoulId != null)
            {
                float chance = e.IsElite ? 1f : Balance.SoulDropNormal * (1f + s.Config.MetaBonuses.SoulDropPct);
                if (e.IsElite || s.DropRng.Chance(chance))
                {
                    int soul = Souls.IndexOf(def.SoulId);
                    if (soul >= 0 && Pickups.DropSpecial(s, e.Pos + new Vec2(0.4f, 0f), PickupKind.Soul, soul) != null)
                    {
                        s.SoulsDropped++;
                        s.Events.Add(SimEventType.SoulDropped, e.Id, e.Pos, soul, soul);
                    }
                }
            }
            if (e.IsElite && Pickups.DropSpecial(s, e.Pos - new Vec2(0.4f, 0f), PickupKind.Ember, -1) != null)
            {
                s.EmbersDropped++;
                s.Events.Add(SimEventType.EmberDropped, e.Id, e.Pos, 0f);
            }

            // 잿불 심장: 이 스킬로 죽은 적이 재가 되어 터짐(대기열 → 틱 안에서 차례로)
            if (rt != null && rt.Current != null && rt.Current.DeathBurstRadius > 0f && s.BurstCount < s.BurstPos.Length)
            {
                int k = s.BurstCount++;
                s.BurstPos[k] = e.Pos;
                s.BurstRadius[k] = rt.Current.DeathBurstRadius;
                s.BurstDamage[k] = rt.Current.Damage * 0.8f;
                s.BurstSlot[k] = slot;
            }
            EnemyBehaviors.OnDeath(s, e);
        }

        /// <summary>대기 중인 재 터짐을 차례로(터짐이 또 적을 죽이면 뒤에 붙음, 상한까지).</summary>
        public static void FlushBursts(RunState s)
        {
            for (int k = 0; k < s.BurstCount; k++)
            {
                int slot = s.BurstSlot[k];
                SkillRuntime rt = s.SlotAt(slot);
                Explode(s, s.BurstPos[k], s.BurstRadius[k], s.BurstDamage[k], 0.3f, slot, rt != null && rt.Def != null ? rt.Def.Index : -1, Content.Fusions.ColorTierFusion);
            }
            s.BurstCount = 0;
        }

        /// <summary>
        /// 플레이어가 맞음(접촉·적의 탄·붉은 장판 공통). 무적·구르기·개발 무적이면 false.
        /// 체력이 0이 되면 질긴 혼(부활)이 남았으면 되살아남.
        /// </summary>
        public static bool HurtPlayer(RunState s, float dmg, int sourceId, int typeIndex)
        {
            Player pl = s.Player;
            if (pl.Hp <= 0f || pl.Invulnerable || s.Config.GodMode) return false;
            pl.Hp -= dmg;
            if (pl.Hp < 0f) pl.Hp = 0f;
            s.DamageTaken += dmg;
            pl.IFrames = Balance.PlayerHitIFrames;
            pl.HitFlash = 0.1f;
            s.Events.Add(SimEventType.PlayerHit, sourceId, pl.Pos, dmg, typeIndex);
            if (pl.Hp <= 0f && s.RevivesLeft > 0)
            {
                s.RevivesLeft--;
                pl.Hp = pl.MaxHp * Balance.RevivalHpShare;
                pl.IFrames = Balance.RevivalIFrames;
                s.Events.Add(SimEventType.Revived, 0, pl.Pos, pl.Hp);
            }
            return true;
        }

        /// <summary>적의 느린 탄: 곧게 날아가 플레이어에 닿으면 피해 후 사라짐.</summary>
        static void UpdateHostile(RunState s, Projectile p)
        {
            p.Pos = p.Pos + p.Vel * Dt;
            p.Life -= Dt;
            if (p.Life <= 0f || p.Pos.X < 0f || p.Pos.Y < 0f || p.Pos.X > Balance.MapSize || p.Pos.Y > Balance.MapSize) { p.Dead = true; return; }
            for (int k = 0; k < s.Pillars.Length; k++)
                if (Vec2.DistanceSq(p.Pos, s.Pillars[k].Pos) < s.Pillars[k].Radius * s.Pillars[k].Radius) { p.Dead = true; return; }
            float r = p.Radius + s.Player.Radius;
            if (Vec2.DistanceSq(p.Pos, s.Player.Pos) > r * r) return;
            if (HurtPlayer(s, p.Damage, p.Id, Enemies.VoidEye)) p.Dead = true;
        }

        /// <summary>
        /// 접촉 피해 (M7a: 공격 준비 추가). 몸이 닿은 적은 종류별 공격 준비(AttackWindup)만큼 붙어 있어야 때림 —
        /// 떨어지면 준비가 0부터 다시. 준비가 다 찬 적 중 첫 적이 한 번 때림 → 그 적은 ContactInterval 쉼, 플레이어 0.5초 무적.
        /// 구르기·무적 중엔 준비가 찬 채로 기다림(맞지 않음). 돌진 중인 멧돼지는 준비 0(예고선이 선딜).
        /// </summary>
        public static void Contact(RunState s)
        {
            Player pl = s.Player;
            if (pl.Hp <= 0f || s.Config.GodMode) return;
            int[] hits = s.QueryScratch;
            int n = s.Grid.QueryCircle(pl.Pos, pl.Radius, hits);
            bool landed = false;
            for (int k = 0; k < n; k++)
            {
                Enemy e = s.Enemies[hits[k]];
                if (!e.Alive || e.ContactTimer > 0f) continue;
                if (e.TouchTick != s.Tick - 1) e.AttackCharge = 0f; // 직전 틱에 안 닿아 있었으면 처음부터
                e.TouchTick = s.Tick;
                float windup = e.Role == EnemyRole.Charge && e.State == 2 ? 0f : e.AttackWindup;
                if (e.AttackCharge < windup) e.AttackCharge = MathX.Min(windup, e.AttackCharge + Dt);
                if (e.AttackCharge < windup - 1e-4f) continue;
                if (landed || pl.Invulnerable) continue;        // 준비가 찬 채로 기다림
                e.AttackCharge = 0f;
                e.ContactTimer = Balance.ContactInterval;
                landed = HurtPlayer(s, e.ContactDamage, e.Id, e.TypeIndex);
            }
        }

        /// <summary>죽은 적·발사체·장판·분신을 풀에서 뺌(뒤에서부터 맞바꾸기).</summary>
        public static void RemoveDead(RunState s)
        {
            for (int i = s.Enemies.Count - 1; i >= 0; i--)
                if (!s.Enemies[i].Alive) s.Enemies.RemoveAt(i);
            for (int i = s.Projectiles.Count - 1; i >= 0; i--)
                if (s.Projectiles[i].Dead) s.Projectiles.RemoveAt(i);
            for (int i = s.Fields.Count - 1; i >= 0; i--)
                if (s.Fields[i].Dead) s.Fields.RemoveAt(i);
            for (int i = s.Clones.Count - 1; i >= 0; i--)
                if (s.Clones[i].Dead) s.Clones.RemoveAt(i);
        }
    }
}
