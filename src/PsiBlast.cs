using System;
using System.Reflection;
using HarmonyLib;
using PsionClass;

// Psi-Blast / Psi-Flare: an MP-powered flam / mega flam. The game's own flam explosion (Impact, radius 2 / 3, breaks
// objects and walls up to its hardness), with the stone's hardness replaced by the ability's level + 10.
public class ActPsiBlast : ActFlare
{
    internal virtual bool Mega => false;
    float Radius => Mega ? 3f : 2f;

    public override void OnMarkMapHighlights()
    {
        var p = EClass.scene.mouseTarget.pos;
        if (!p.IsValid || !p.IsSync || p.IsBlocked) return;
        foreach (Point item in EClass._map.ListPointsInCircle(p, Radius, mustBeWalkable: false, los: false)) item.SetHighlight(8);
    }

    // Like Flare, but any blocked tile in sight is a fair target: a wall face or a rock (the blast lands in it, like a
    // flam thrown at it), or a training dummy's tile (what you practice on).
    public override bool CanPerform()
    {
        var tp = Act.TP;
        if (Act.CC == null) return false;
        return !tp.IsBlocked || Los.IsVisible(Act.CC.pos, tp);
    }

    public override bool Perform()
    {
        var cc = Act.CC; var tp = Act.TP;
        if (cc == null || tp == null || !tp.IsValid) return false;
        int lv = Math.Max(1, cc.elements.GetElement(source.id)?.Value ?? 1);
        PsiBlastExplosion.Explode(cc, tp.Copy(), Mega, lv + 10);
        return true;
    }
}

public class ActPsiFlare : ActPsiBlast
{
    internal override bool Mega => true;
}

namespace PsionClass
{
    internal static class PsiBlastExplosion
    {
        static readonly MethodInfo Clone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

        internal static void Explode(Chara cc, Point tp, bool mega, int hardness)
        {
            // A flam that never touches the map: its material (a private copy) carries the hardness, the mega flam row its radius.
            var t = ThingGen.Create(mega ? "explosive_mega" : "explosive");
            var m = (SourceMaterial.Row)Clone.Invoke(t.material, null);
            m.hardness = hardness;
            t._material = m;
            t.pos.Set(tp);
            // Mining XP for what it breaks, like mining each by hand (20 + hardness per wall or object).
            var before = new System.Collections.Generic.List<(Point p, bool block, int h)>();
            foreach (var p in EClass._map.ListPointsInCircle(tp, mega ? 3f : 2f, false, false))
            {
                if (p.HasObj) before.Add((p, false, p.cell.matObj.hardness));
                else if (p.HasBlock) before.Add((p, true, p.matBlock.hardness));
            }
            ActEffect.ProcAt(EffectId.Explosive, 100, BlessedState.Normal, t, null, tp, true,
                new ActRef { origin = cc, refThing = t, aliasEle = "eleImpact" });
            try
            {
                int xp = 0;
                foreach (var b in before)
                    if (b.block ? !b.p.HasBlock : !b.p.HasObj) xp += 20 + b.h;
                if (xp > 0 && cc.IsAliveInCurrentZone) cc.elements.ModExp(220, xp);
            }
            catch (Exception e) { Plugin.Report(e); }
        }
    }

    // Card dice (#calc): the explosion's own roll, flam damage at power 100 x hardness / 10 (vanilla's "ball_" dice).
    [HarmonyPatch(typeof(Dice), nameof(Dice.Create), new[] { typeof(Element), typeof(Card) })]
    static class PsiBlastDice
    {
        static void Postfix(Element ele, Card c, ref Dice __result)
        {
            if ((ele?.id != PsionData.PsiBlast && ele?.id != PsionData.PsiFlare) || c == null) return;
            try { __result = Dice.Create("ball_", 10 * (Math.Max(1, ele.Value) + 10), c); }
            catch (Exception e) { Plugin.Report(e); }
        }
    }

    // Fixed mana cost (defaults 15 / 30). Natural cost while XP is worked out.
    [HarmonyPatch(typeof(Element), nameof(Element.GetCost))]
    static class PsiBlastCost
    {
        static void Postfix(Element __instance, Chara c, ref Act.Cost __result)
        {
            if ((__instance.id != PsionData.PsiBlast && __instance.id != PsionData.PsiFlare) || c == null) return;
            __result.type = Act.CostType.MP;
            __result.cost = PsionCombat.RawTkCost ? PsionCombat.DefaultBlastCost(__instance.id) : PsionCombat.BlastCost(c, __instance.id);
        }
    }
}
