using System;
using System.Collections.Generic;
using HarmonyLib;

namespace PsionClass
{
    // Repeats a power on a training dummy until mana (or stamina) runs out, like vanilla weapon practice.
    // Out of mana with the setting on (default): meditate back to full, then carry on.
    public class AI_PsiPractice : AI_PracticeDummy
    {
        public int actId;
        bool outOfMana;

        public override IEnumerable<Status> Run()
        {
            isFail = () => !target.IsAliveInCurrentZone;
            while (true)
            {
                outOfMana = false;
                // Out of mana ends the progress as a failure; keep this AI running so it can meditate.
                yield return Do(CreateProgress(), () => outOfMana ? Status.Running : Cancel());
                if (!outOfMana || !PracticeConfig.Meditate(owner) || owner.stamina.value < 0 || !target.IsAliveInCurrentZone) yield break;
                yield return Do(new AI_Meditate());
                if (owner.mana.value < Math.Max(1, Cost())) yield break; // meditation was cut short
            }
        }

        Act Power => ACT.dict.TryGetValue(EClass.sources.elements.map[actId].alias);
        int Cost() => Power?.GetCost(owner).cost ?? 0;

        public override AIProgress CreateProgress()
        {
            return new Progress_Custom
            {
                canProgress = () => !isFail(),
                onProgress = p =>
                {
                    // one cast per turn, like vanilla weapon practice
                    var act = Power;
                    int cost = act?.GetCost(owner).cost ?? 0;
                    if (act != null && owner.mana.value < Math.Max(1, cost)) { outOfMana = true; p.Cancel(); return; }
                    if (act == null || owner.stamina.value < 0 || !owner.CanSee(target)) { p.Cancel(); return; }
                    target.animeCounter = 0.01f;
                    owner.UseAbility(act, target, target.pos);
                },
            }.SetDuration(10000);
        }
    }

    [HarmonyPatch(typeof(Chara), nameof(Chara.UseAbility), new[] { typeof(Act), typeof(Card), typeof(Point), typeof(bool) })]
    static class StartPsiPractice
    {
        static void Postfix(Chara __instance, Act a, Card tc, bool __result)
        {
            try
            {
                var pc = __instance;
                if (!__result || a == null || !pc.IsPC || !PsionData.IsPsion(pc) || pc.ai is AI_PsiPractice || !Practicable(a.id)) return;
                // Hold the power and right-click the dummy. Self-cast powers (Psi-Shield) land on you, so use the clicked card.
                if (!(tc?.trait is TraitTrainingDummy)) tc = EClass.scene.mouseTarget?.card;
                if (!(tc?.trait is TraitTrainingDummy) || !tc.IsInstalled) return;
                pc.SetAI(new AI_PsiPractice { target = tc, actId = a.id });
            }
            catch (Exception e) { Plugin.Report(e); }
        }

        // Every Psicraft power except Psi-Teleport (nothing to aim). The dummy shrugs off flam blasts; what stands around it does not.
        static bool Practicable(int id) => Array.IndexOf(PsionCombat.PowerIds, id) >= 0 && id != PsionData.PsiTeleport;
    }

    // Psi-Shield is cast on yourself: aimed at a training dummy (the practice right-click), it lands on the caster.
    [HarmonyPatch(typeof(Act), nameof(Act.CanPerform), new[] { typeof(Chara), typeof(Card), typeof(Point) })]
    static class ShieldOnDummy
    {
        static void Prefix(Act __instance, Chara _cc, ref Card _tc, ref Point _tp)
        {
            if (__instance.source?.id == PsionData.PsiShield && _cc != null && _cc.IsPC && _tc?.trait is TraitTrainingDummy) { _tc = _cc; _tp = _cc.pos; }
        }
    }

    internal static class PracticeConfig
    {
        const string KeyMeditateOff = "psion_practice_meditate_off"; // default on
        internal static bool Meditate(Chara c) => string.IsNullOrEmpty(c?.GetStr(KeyMeditateOff));
        internal static void SetMeditate(Chara c, bool on) => c.SetStr(KeyMeditateOff, on ? null : "1");
    }
}

namespace PsionClass
{
    // Vanilla TK reads the mouse target for the PC; in practice and auto-combat, target the AI's target instead (same checks).
    [HarmonyLib.HarmonyPatch(typeof(ActTelekinesis), nameof(ActTelekinesis.CanPerform))]
    static class PracticeTkTarget
    {
        [HarmonyLib.HarmonyPriority(HarmonyLib.Priority.First)]
        static void Postfix(ActTelekinesis __instance, ref bool __result)
        {
            // Vanilla TK reads the mouse target for the PC. In practice use the dummy; in auto-combat use the AI's
            // current enemy (otherwise TK almost always fails CanPerform and auto-combat falls back to melee).
            // A pull retarget (TelekinesisAutoMode) wins over the combat target while it checks a ranged foe.
            Card tc = TelekinesisAutoMode.Aim ?? (Act.CC?.ai is AI_PsiPractice ai ? ai.target : (Act.CC != null && Act.CC.IsPC && PsionCombat.InCombat(Act.CC) is GoalCombat gc ? gc.tc : null));
            if (tc == null) return;
            Act.TC = tc;
            __result = !tc.pos.Equals(Act.CC.pos) && tc.trait.CanBeHeld && tc.trait.CanBeTeleported && !tc.IsMultisize
                       && __instance.ListPath(Act.CC.pos, tc.pos).Count > 1;
            if (__result) Act.TP.Set(tc.pos);
        }
    }
}
