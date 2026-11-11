using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    public enum SoulBossMove { None, Charge, Leap, Retreat }

    [CreateAssetMenu(menuName = "Soul Mercenaries/Boss Action")]
    public class SoulBossActionData : ScriptableObject
    {
        public SoulActiveSkillData Skill;
        public Sprite[] Frames = Array.Empty<Sprite>();
        public Sprite[] FlightFrames = Array.Empty<Sprite>();
        public Sprite[] TakeoffFrames = Array.Empty<Sprite>(), LandingFrames = Array.Empty<Sprite>();
        [Min(0)] public int FlightLoopStart, FlightLoopCount;
        public SoulBossEffects Effects;
        [Min(0)] public float OriginForward;
        [Min(1)] public int PrepareFrames = 3;
        [Min(1)] public int RecoveryFrames = 2;
        [Min(.05f)] public float ActiveTime = .5f;
        [Min(0)] public float Recovery = .8f;
        [Tooltip("0: one hit. Positive: actual seconds between hits, not simultaneous Hits.")]
        [Min(0)] public float PulseInterval;
        public bool HitAtEnd, HitEachTargetOnce, Reverse;
        public bool Airborne, RetargetZones;
        [Min(.1f)] public float ContactReach = 1.4f;
        [Min(.5f)] public float FlybyTime = 3.2f;
        [Min(0)] public float FlightLaneSpacing = 6;
        [Min(1)] public float FlightFps = 8;
        [Min(0)] public float WarningLead;
        [Min(0)] public float ApproachLead;
        [Min(0)] public float LandingRadius = 6, LandingPower = 3, LandingKnockback = 1.2f;
        [Range(.1f, 1)] public float LandingAt = .8f;
        [Range(0, 1)] public float InvulnerableFrom = .4f;
        public SoulDamageSchool LandingSchool = SoulDamageSchool.Physical;
        public SoulDamageKind LandingKind = SoulDamageKind.Impact;
        [Tooltip("Active cone sweeps inside the wider warning envelope.")]
        [Range(0, 120)] public float SweepAngle;
        public SoulBossMove Move;
        [Min(0)] public float Travel = 6, JumpHeight = 2;

        public virtual void OnStart(SoulBossActionContext context) { }
        public virtual bool TargetsSelf => false;
        public virtual float LeapHeightAt(float progress) => Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI) * JumpHeight;
        public virtual void OnTick(SoulBossActionContext context, float delta) { }
        public virtual void OnFinish(SoulBossActionContext context, bool interrupted) { }
        // Return true only when a boss-specific action replaces the common area hit.
        public virtual bool ApplyPulse(SoulBossActionContext context, float progress) => false;
        // 기여도: every area this action would strike if cast now, from the first one the common rules place
        // (start: the caster's spot, facing: toward the target; foes: who it fights). An action that strikes elsewhere adds its own.
        public virtual void PredictAreas(SoulTelegraph first, Vector2 start, Vector2 facing, IReadOnlyList<SoulCombatant> foes, List<SoulTelegraph> into)
            => into.Add(first);

        public virtual float NextPulseAfter(SoulBossCast cast) => cast.NextPulse + PulseInterval;

        public virtual int FrameAt(float elapsed, float windUp)
        {
            if (Frames.Length == 0) return -1;
            int prepare = Mathf.Clamp(PrepareFrames, 1, Frames.Length);
            int recover = Mathf.Clamp(RecoveryFrames, 1, Mathf.Max(1, Frames.Length - prepare));
            int active = Mathf.Max(1, Frames.Length - prepare - recover);
            if (elapsed < windUp) return Mathf.Min(prepare - 1, Mathf.FloorToInt(elapsed / Mathf.Max(.01f, windUp) * prepare));
            float age = elapsed - windUp;
            if (age < ActiveTime)
            {
                if (RetargetZones && !Airborne && PulseInterval > 0)
                {
                    float cycle = age % PulseInterval / PulseInterval;
                    return cycle < .4f ? prepare + Mathf.Min(active - 1, Mathf.FloorToInt(cycle / .4f * active))
                        : Mathf.Min(prepare - 1, Mathf.FloorToInt((cycle - .4f) / .6f * prepare));
                }
                return Mathf.Min(Frames.Length - 1, prepare + (Airborne ? Mathf.FloorToInt(age * 7) % active : Mathf.FloorToInt(age / ActiveTime * active)));
            }
            return Mathf.Min(Frames.Length - 1, prepare + active + Mathf.FloorToInt((age - ActiveTime) / Mathf.Max(.01f, Recovery) * recover));
        }
    }

    public sealed class SoulBossCast
    {
        public SoulTelegraph Area;
        public readonly List<SoulTelegraph> Areas = new List<SoulTelegraph>();
        public readonly HashSet<SoulCombatant> HitTargets = new HashSet<SoulCombatant>();
        public Vector2 Start, Destination, Facing;
        public float Elapsed, NextPulse;
        public bool Started, Blocked, Lifted, Landed;
        public SoulTelegraph Landing;
        public bool FlyFromLeft;
        public int Pulses;
        public int CuedWaves;
        public SoulBossActionContext Context;
        public Sprite[] FrameOverride;
        public SoulBossActionData Action => Area.Data.Action;
        public float WindUp => Area.Data.WindUp;
        public float Progress => Mathf.Clamp01((Elapsed - WindUp) / Action.ActiveTime);
        public bool InFlight => Action.Airborne && Elapsed >= WindUp * Action.InvulnerableFrom && Elapsed < WindUp + Action.ActiveTime + Action.Recovery * Action.LandingAt;
        public float Height
        {
            get
            {
                if (!Action.Airborne) return Action.Move == SoulBossMove.Leap ? Action.LeapHeightAt(Progress) : 0;
                if (Elapsed < WindUp) return Mathf.SmoothStep(0, Action.JumpHeight, Mathf.InverseLerp(WindUp * .35f, WindUp, Elapsed));
                if (Elapsed < WindUp + Action.ActiveTime) return Action.JumpHeight + Mathf.Sin((Elapsed - WindUp) * 8) * .12f;
                return Mathf.SmoothStep(Action.JumpHeight, 0, Mathf.Clamp01((Elapsed - WindUp - Action.ActiveTime) / Mathf.Max(.01f, Action.Recovery * .6f)));
            }
        }
    }
}
