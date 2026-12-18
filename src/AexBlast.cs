using System;
using HarmonyLib;

namespace PsionClass
{
    // AutoExplore Extended blast mining (optional; AE Extended runs on Yuof's AutoExplore): when it is installed,
    // Psi-Blast and Psi-Flare register as blast tools, so holding one in Mining or Combined mode blasts walls the
    // way held flam does. AE Extended does the sweep, safety and combat; this supplies the power's rules:
    // hardness = its level + 10 (as the cast), rest when mana is short of the cost, cast your learned power.
    internal static class AexBlast
    {
        const string KeyOff = "psion_aex_blast_off"; // default on
        internal static bool On(Chara c) => string.IsNullOrEmpty(c?.GetStr(KeyOff));
        internal static void Set(Chara c, bool on) => c.SetStr(KeyOff, on ? null : "1");

        static Type registry, toolType;
        static bool looked, done;
        internal static bool Available { get { Look(); return registry != null && toolType != null; } }
        static void Look() { if (looked) return; looked = true; registry = AccessTools.TypeByName("AutoExploreExtended.BlastTools"); toolType = AccessTools.TypeByName("AutoExploreExtended.BlastTool"); }

        // Once, after every mod has loaded (called from the plugin's Update).
        internal static void TryRegister()
        {
            if (done) return;
            done = true;
            if (!Available) return;
            try
            {
                foreach (int id in new[] { PsionData.PsiBlast, PsionData.PsiFlare }) Register(id);
                UnityEngine.Debug.Log("[Psion] Psi-Blast and Psi-Flare registered with AutoExplore Extended blast mining.");
            }
            catch (Exception e) { Plugin.Report(e); }
        }

        static HotItemAct Hot(int id) => EClass.player?.currentHotItem is HotItemAct h && h.id == id ? h : null;
        // Your own learned power: the hotbar's copy has level 0 (a lower cast chance, fizzles).
        static Act Power(Chara c, int id) => c?.elements.GetElement(id) as Act ?? Hot(id)?.act;

        static void Register(int id)
        {
            var tool = Activator.CreateInstance(toolType);
            void F(string name, object value) => toolType.GetField(name).SetValue(tool, value);
            F("Name", EClass.sources.elements.map.TryGetValue(id)?.GetName() ?? (id == PsionData.PsiFlare ? "Psi-Flare" : "Psi-Blast"));
            F("Held", (Func<bool>)(() => EClass.pc != null && On(EClass.pc) && Hot(id) != null && EClass.pc.elements.GetElement(id) != null));
            F("Radius", (Func<int>)(() => id == PsionData.PsiFlare ? 3 : 2));
            F("Hardness", (Func<int>)(() => Math.Max(1, EClass.pc.elements.GetElement(id)?.Value ?? 1) + 10));
            F("NeedsRest", (Func<bool>)(() => { var a = Power(EClass.pc, id); return a != null && EClass.pc.mana.value < Math.Max(1, a.GetCost(EClass.pc).cost); }));
            F("CanFire", (Func<Chara, Point, bool>)((c, aim) => Power(c, id)?.CanPerform(c, null, aim) ?? false));
            F("Fire", (Func<Chara, Point, bool>)((c, aim) => { var a = Power(c, id); return a != null && c.UseAbility(a, null, aim); }));
            F("AimAtWalls", true);
            registry.GetMethod("Register").Invoke(null, new[] { tool });
        }
    }
}
