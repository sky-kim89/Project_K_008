using UnityEngine;

namespace SoulMercenaries
{
    public abstract class SoulBossEffects : ScriptableObject
    {
        public virtual void PlayWindup(Transform fx, SoulCombatEvent evt, SoulUnitView actor) { }
        public virtual bool PlaySkill(Transform fx, SoulCombatEvent evt, SoulUnitView actor, SoulUnitView target) => false;
        public virtual bool PlayLift(Transform fx, SoulCombatEvent evt, SoulUnitView actor) => false;
        public virtual bool PlayLanding(Transform fx, SoulCombatEvent evt, SoulUnitView actor) => false;
    }
}
