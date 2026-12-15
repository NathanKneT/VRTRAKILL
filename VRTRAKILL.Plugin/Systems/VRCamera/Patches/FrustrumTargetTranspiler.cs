using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace Plugin.Systems.VRCamera.Patches;

[HarmonyPatch]
internal class FrustrumTargetTranspiler
{
    // Lists the weapon methods that get the frustum targeter from Camera.main.
    static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(Railcannon), nameof(Railcannon.GetStuff));
        yield return AccessTools.Method(typeof(ShotgunHammer), nameof(ShotgunHammer.Awake));
        yield return AccessTools.Method(typeof(SecondaryRevolver), nameof(SecondaryRevolver.Start));
    }
    // Replaces the Camera.main lookup of the frustum targeter with CameraFrustumTargeter.Instance.
    // A game update that changes the lookup leaves the method as it is, with a warning, instead of failing the patch.
    static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        // Camera.main.GetComponent<CameraFrustumTargeter>() -> CameraFrustumTargeter.Instance
        CodeMatcher Matcher = new CodeMatcher(instructions)
                .MatchForward(false,
                    new CodeMatch(i => i.opcode == OpCodes.Call && i.operand is MethodInfo f2 && f2 == AccessTools.PropertyGetter(typeof(Camera), nameof(Camera.main))),
                    new CodeMatch(i => i.opcode == OpCodes.Callvirt && i.operand != null && i.operand.ToString().Contains(nameof(CameraFrustumTargeter))));
        if (Matcher.IsInvalid)
        {
            Vars.NoMatch(original, "Camera.main.GetComponent<CameraFrustumTargeter>()")(null);
            return Matcher.Start().InstructionEnumeration();
        }
        return Matcher.SetInstructionAndAdvance(new CodeInstruction(OpCodes.Call, AccessTools.PropertyGetter(typeof(CameraFrustumTargeter), nameof(CameraFrustumTargeter.Instance))))
                .InstructionEnumeration();
    }
}
