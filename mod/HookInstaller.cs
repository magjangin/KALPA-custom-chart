using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using KalpaCustomChartMod.Features;
using MelonLoader;

namespace KalpaCustomChartMod
{
    /// <summary>
    /// 훅을 하나씩 건다. 한꺼번에 걸면(PatchAll) 게임 업데이트로 메서드 하나만 바뀌어도 그 뒤의 훅이 모두 빠진다.
    /// 기록 차단 훅을 먼저 걸고, 그게 실패하면 나머지도 걸지 않는다: 커스텀 곡이나 오토 기록이 서버로 올라가면 안 된다.
    /// </summary>
    internal static class HookInstaller
    {
        private const BindingFlags AllDeclared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        /// <returns>기록 차단 훅이 모두 걸렸으면 true. false면 모드는 아무것도 바꾸지 않는다.</returns>
        public static bool InstallAll(HarmonyLib.Harmony harmony)
        {
            var hooks = typeof(HookInstaller).Assembly.GetTypes()
                .Where(t => t.IsDefined(typeof(HarmonyPatch), false))
                .OrderBy(t => t.FullName, StringComparer.Ordinal)
                .ToLookup(CustomGameplayPatches.IsSaveGuard);

            var failed = new List<string>();
            foreach (var hook in hooks[true]) Install(harmony, hook, failed);
            if (failed.Count > 0 || !hooks[true].Any())
            {
                MelonLogger.Error("[Hooks] 기록 차단을 걸 수 없어 커스텀 곡과 모든 기능을 끕니다. 게임 업데이트에 맞춘 모드 새 버전이 필요합니다.");
                return false;
            }

            foreach (var hook in hooks[false]) Install(harmony, hook, failed);
            int total = hooks.Sum(group => group.Count());
            if (failed.Count == 0) MelonLogger.Msg($"[Hooks] 훅 {total}개 적용 완료");
            else MelonLogger.Warning($"[Hooks] 훅 {total}개 중 {failed.Count}개 실패(해당 기능만 빠짐): {string.Join(", ", failed)}");
            return true;
        }

        private static void Install(HarmonyLib.Harmony harmony, Type hook, List<string> failed)
        {
            try
            {
                // 본문이 쓰는 게임 멤버가 사라졌으면 여기서 드러난다. 걸고 나서 터지면 원본 메서드까지 건너뛰게 된다.
                foreach (var method in hook.GetMethods(AllDeclared)) RuntimeHelpers.PrepareMethod(method.MethodHandle);
                if (harmony.CreateClassProcessor(hook).Patch() is not { Count: > 0 }) throw new MissingMethodException("대상 메서드를 찾지 못함");
            }
            catch (Exception ex)
            {
                failed.Add(hook.Name);
                MelonLogger.Warning($"[Hooks] {hook.Name}: {ex.GetBaseException().Message}");
            }
        }
    }
}
