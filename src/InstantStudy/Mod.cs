using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;
using Il2CppTMPro;

[assembly: MelonInfo(typeof(LongYinInstantStudy.Main), "LongYin.InstantStudy", "1.3.5", "coldcoffee")]
[assembly: MelonGame(null, null)]

namespace LongYinInstantStudy
{
    public class Main : MelonMod
    {
        public static MelonPreferences_Category Category;

        public static MelonPreferences_Entry<bool> ZeroStudyDays;
        public static MelonPreferences_Entry<bool> ZeroStudyMoney;
        public static MelonPreferences_Entry<bool> ZeroBreakthroughDays;

        public static MelonPreferences_Entry<bool> ZeroReadDays;
        public static MelonPreferences_Entry<bool> ZeroReadMoney;

        public static MelonPreferences_Entry<bool> FastBookWriter;
        public static MelonPreferences_Entry<int> BookWriterDays;
        public static MelonPreferences_Entry<bool> ZeroBookWriterMoney;

        public static MelonPreferences_Entry<bool> SkipReadMinigame;
        public static MelonPreferences_Entry<bool> ForceBattleExp;
        public static MelonPreferences_Entry<int> BattleExpValue;

        public static MelonPreferences_Entry<bool> ForceBreakRate;
        public static MelonPreferences_Entry<float> BreakRateValue;

        public static MelonPreferences_Entry<bool> ForceTalentCap;
        public static MelonPreferences_Entry<int> TalentCapValue;

        public static MelonPreferences_Entry<bool> VerboseLog;
        public static Main Instance;

        private bool _battleExpApplied;
        private int _battleExpTries;

        private static float _suppressUntil = -1f;
        private static string _suppressReason = "";

        internal static bool SuppressActive => UnityEngine.Time.realtimeSinceStartup < _suppressUntil;
        internal static string SuppressReason => _suppressReason;

        internal static void ArmSuppress(string reason)
        {
            _suppressUntil = UnityEngine.Time.realtimeSinceStartup + 15f;
            _suppressReason = reason;
        }


        public override void OnInitializeMelon()
        {
            Instance = this;
            Category = MelonPreferences.CreateCategory("InstantStudy");

            ZeroStudyDays = Category.CreateEntry("ZeroStudyDays", true, null,
                "修习不消耗天数（KungfuSkillLvData.StudyDayCost = 0）。");
            ZeroStudyMoney = Category.CreateEntry("ZeroStudyMoney", false, null,
                "修习不消耗银钱（StudyMoneyCost = 0）。");
            ZeroBreakthroughDays = Category.CreateEntry("ZeroBreakthroughDays", false, null,
                "突破不消耗天数（BreakThroughDayCost = 0）。");

            ZeroReadDays = Category.CreateEntry("ZeroReadDays", true, null,
                "读秘笈不消耗天数（BookData.ReadDayCost = 0）。");
            ZeroReadMoney = Category.CreateEntry("ZeroReadMoney", false, null,
                "读秘笈不消耗银钱（ReadMoneyCost = 0）。");

            FastBookWriter = Category.CreateEntry("FastBookWriter", true, null,
                "抄录/编写秘籍加速（GetEachDayWorkPercent = 1）。");
            BookWriterDays = Category.CreateEntry("BookWriterDays", 1, null,
                "抄录/编写秘籍的总耗时天数（1=一天完成，0=尝试当天完成）。");
            ZeroBookWriterMoney = Category.CreateEntry("ZeroBookWriterMoney", false, null,
                "抄录/编写秘籍不消耗银钱（GetMoneyCost = 0）。");

            SkipReadMinigame = Category.CreateEntry("SkipReadMinigame", true, null,
                "读秘笈时跳过读书小游戏（调用游戏自带 AutoReadBook）。");
            ForceBattleExp = Category.CreateEntry("ForceBattleExp", true, null,
                "把官方武学养成的战斗经验倍率上限抬到 BattleExpValue（仅主角与队友）。");
            BattleExpValue = Category.CreateEntry("BattleExpValue", 500, null,
                "战斗武学经验倍率（官方上限 100，这里覆盖）。");

            ForceBreakRate = Category.CreateEntry("ForceBreakRate", true, null,
                "强制突破效率（GetScoreRate）= BreakRateValue。");
            BreakRateValue = Category.CreateEntry("BreakRateValue", 100f, null,
                "突破效率倍率：100 = 界面显示 x10000%。");

            ForceTalentCap = Category.CreateEntry("ForceTalentCap", true, null,
                "强制玩家天赋数量上限（GetMaxTagNum），开局创建和游戏内都生效。");
            TalentCapValue = Category.CreateEntry("TalentCapValue", 1000, null,
                "天赋数量上限（槽位数）。");

            if (TalentCapValue.Value < 1000)
            {
                LoggerInstance.Msg($"[天赋上限] 旧配置 {TalentCapValue.Value} 已自动升级为 1000");
                TalentCapValue.Value = 1000;
            }

            VerboseLog = Category.CreateEntry("VerboseLog", true, null,
                "详细日志，首次使用建议开着。");

            HarmonyInstance.PatchAll(Assembly.GetExecutingAssembly());
            LoggerInstance.Msg($"InstantStudy 1.3.5 已载入: StudyDays={ZeroStudyDays.Value}, ReadDays={ZeroReadDays.Value}, " +
                               $"BookWriterDays={BookWriterDays.Value}, SkipReadMinigame={SkipReadMinigame.Value}, " +
                               $"BattleExp={ForceBattleExp.Value}/{BattleExpValue.Value}x");
        }

        public override void OnUpdate()
        {
            if (_battleExpApplied || !ForceBattleExp.Value) return;
            if (++_battleExpTries > 900) { _battleExpApplied = true; return; }
            try
            {
                var asm = AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(a => a.GetName().Name == "LongYin.KungFuMastery");
                if (asm == null) return;
                var plan = asm.GetType("LongYin.KungFuMastery.BattleExpMultiplierPlan");
                var plugin = asm.GetType("LongYin.KungFuMastery.Plugin");
                if (plan == null || plugin == null) return;
                var target = plan.GetMethod("ClampMultiplier",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (target == null) return;
                var postfix = typeof(Main).GetMethod(nameof(ClampMultiplierPostfix),
                    BindingFlags.Static | BindingFlags.NonPublic);
                HarmonyInstance.Patch(target, postfix: new HarmonyMethod(postfix));
                var fld = plugin.GetField("_battleExpMultiplierEntry",
                    BindingFlags.Static | BindingFlags.NonPublic);
                var entry = fld?.GetValue(null);
                entry?.GetType().GetProperty("Value")?.SetValue(entry, BattleExpValue.Value);
                _battleExpApplied = true;
                LoggerInstance.Msg($"[战斗经验] 已接管官方倍率上限 -> {BattleExpValue.Value}x（仅主角+队友）");
            }
            catch (Exception e)
            {
                _battleExpApplied = true;
                LoggerInstance.Warning("[战斗经验] 覆盖官方倍率失败: " + e.Message);
            }
        }

        internal static void ClampMultiplierPostfix(int value, ref int __result)
        {
            if (!ForceBattleExp.Value) return;
            int cap = Math.Max(1, BattleExpValue.Value);
            int want = Math.Min(Math.Max(value, 1), cap);
            if (__result < want) __result = want;
        }

        internal static void Log(string msg)
        {
            if (Instance != null && VerboseLog != null && VerboseLog.Value)
                Instance.LoggerInstance.Msg(msg);
        }
    }

    // ---------- 修习 / 突破 ----------
    [HarmonyPatch(typeof(Il2Cpp.KungfuSkillLvData), "StudyDayCost")]
    internal static class Patch_StudyDayCost
    {
        private static void Postfix(ref int __result)
        {
            if (Main.ZeroStudyDays.Value && __result > 0)
            {
                Main.ArmSuppress("修习");
                Main.Log($"[修习天数] {__result} -> 0");
                __result = 0;
            }
        }
    }

    [HarmonyPatch(typeof(Il2Cpp.KungfuSkillLvData), "StudyMoneyCost")]
    internal static class Patch_StudyMoneyCost
    {
        private static void Postfix(ref int __result)
        {
            if (Main.ZeroStudyMoney.Value && __result > 0)
            {
                Main.Log($"[修习花费] {__result} -> 0");
                __result = 0;
            }
        }
    }

    [HarmonyPatch(typeof(Il2Cpp.KungfuSkillLvData), "BreakThroughDayCost")]
    internal static class Patch_BreakThroughDayCost
    {
        private static void Postfix(ref int __result)
        {
            if (__result > 0)
            {
                Main.ArmSuppress("突破");
                Main.Log($"[突破天数] {__result} -> 0");
                __result = 0;
            }
        }
    }

    // ---------- 读秘笈 ----------
    [HarmonyPatch(typeof(Il2Cpp.BookData), "ReadDayCost")]
    internal static class Patch_ReadDayCost
    {
        private static void Postfix(ref int __result)
        {
            if (Main.ZeroReadDays.Value && __result > 0)
            {
                Main.ArmSuppress("读书");
                Main.Log($"[读书天数] {__result} -> 0");
                __result = 0;
            }
        }
    }

    [HarmonyPatch(typeof(Il2Cpp.BookData), "ReadMoneyCost")]
    internal static class Patch_ReadMoneyCost
    {
        private static void Postfix(ref int __result)
        {
            if (Main.ZeroReadMoney.Value && __result > 0)
            {
                Main.Log($"[读书花费] {__result} -> 0");
                __result = 0;
            }
        }
    }

    // ---------- 抄录 / 编写秘籍 ----------
    [HarmonyPatch(typeof(Il2Cpp.BookWriterData), "GetTotalTimeCost")]
    internal static class Patch_BookWriterTotalTime
    {
        private static void Postfix(ref int __result)
        {
            if (__result <= 0) return;
            int target = Math.Max(0, Main.BookWriterDays.Value);
            if (__result != target)
            {
                Main.ArmSuppress("抄录");
                Main.Log($"[抄录总天数] {__result} -> {target}");
                __result = target;
            }
        }
    }

    [HarmonyPatch(typeof(Il2Cpp.BookWriterData), "GetEachDayWorkPercent")]
    internal static class Patch_BookWriterDailyPercent
    {
        private static void Postfix(ref float __result)
        {
            if (!Main.FastBookWriter.Value) return;
            if (__result < 1f)
            {
                Main.Log($"[抄录每日进度] {__result:0.###} -> 1");
                __result = 1f;
            }
        }
    }

    [HarmonyPatch(typeof(Il2Cpp.BookWriterData), "GetMoneyCost")]
    internal static class Patch_BookWriterMoney
    {
        private static void Postfix(ref int __result)
        {
            if (Main.ZeroBookWriterMoney.Value && __result > 0)
            {
                Main.Log($"[抄录花费] {__result} -> 0");
                __result = 0;
            }
        }
    }

    // ---------- 读书小游戏（直接结算） ----------
    [HarmonyPatch(typeof(Il2Cpp.ReadBookController), "RealStartReadBook")]
    internal static class Patch_ReadBookMinigame
    {
        private static void Postfix(Il2Cpp.ReadBookController __instance)
        {
            if (!Main.SkipReadMinigame.Value) return;
            try { MelonCoroutines.Start(SkipRoutine(__instance)); }
            catch (Exception e) { Main.Log("[读书] 启动结算协程失败: " + e.Message); }
        }

        private static IEnumerator SkipRoutine(Il2Cpp.ReadBookController c)
        {
            yield return new WaitForSeconds(0.4f);
            for (int i = 0; i < 6; i++)
            {
                bool ok = false;
                try
                {
                    c.ChangeTotalExp(100000f);
                    c.FinishRead();
                    ok = true;
                }
                catch (Exception e)
                {
                    Main.Log($"[读书] 结算尝试 {i + 1} 失败: {e.GetType().Name}");
                }
                if (ok)
                {
                    Main.Log("[读书] 已直接结算（跳过小游戏）");
                    yield return new WaitForSeconds(0.5f);
                    try { c.SureFinishRead(); Main.Log("[读书] 已确认结算"); }
                    catch (Exception e2) { Main.Log("[读书] SureFinishRead 失败: " + e2.GetType().Name); }
                    yield break;
                }
                yield return new WaitForSeconds(0.4f);
            }
            Main.Log("[读书] 直接结算连续失败，回退手动小游戏");
        }
    }

    // ---------- 突破效率 / 突破耗时 ----------
    [HarmonyPatch(typeof(Il2Cpp.BreakThroughController), "GetScoreRate")]
    internal static class Patch_GetScoreRate
    {
        private static void Postfix(ref float __result)
        {
            if (!Main.ForceBreakRate.Value) return;
            Main.Log($"[突破效率] {__result:0.###} -> {Main.BreakRateValue.Value:0.###}");
            __result = Main.BreakRateValue.Value;
        }
    }

    [HarmonyPatch(typeof(Il2Cpp.BreakThroughController), "GetCostTime")]
    internal static class Patch_BreakCostTime
    {
        private static void Postfix(ref int __result)
        {
            if (__result > 0)
            {
                Main.Log($"[突破耗时] {__result} -> 0");
                __result = 0;
            }
        }
    }

    // ---------- 天赋数量上限 ----------
    [HarmonyPatch(typeof(Il2Cpp.HeroData), "GetMaxTagNum")]
    internal static class Patch_GetMaxTagNum
    {
        private static float _nextLog;
        private static void Postfix(Il2Cpp.HeroData __instance, ref int __result)
        {
            if (!Main.ForceTalentCap.Value || __instance == null) return;
            bool inCreation = false;
            bool preGame = false;
            try
            {
                inCreation = Il2Cpp.StartMenuController.Instance != null
                          || Il2Cpp.StartGameSettingController.Instance != null;
            }
            catch { }
            try
            {
                var gc = Il2Cpp.GameController.Instance;
                preGame = gc == null || gc.worldData == null;
            }
            catch { preGame = true; }

            if (Main.VerboseLog.Value && UnityEngine.Time.realtimeSinceStartup > _nextLog)
            {
                _nextLog = UnityEngine.Time.realtimeSinceStartup + 2f;
                Main.Log($"[天賦上限] 调用 heroID={__instance.heroID} result={__result} creation={inCreation} preGame={preGame}");
            }

            if (__instance.heroID != 0 && !inCreation && !preGame) return;
            int cap = Math.Max(1, Main.TalentCapValue.Value);
            if (__result < cap)
            {
                Main.Log($"[天賦上限] {__result} -> {cap} (heroID={__instance.heroID}, creation={inCreation})");
                __result = cap;
            }
        }
    }

    // ---------- 创建界面的额外天赋槽位 ----------
    [HarmonyPatch(typeof(Il2Cpp.CustomDifficultyData), "GetExtraMaxTagNum")]
    internal static class Patch_DiffExtraMaxTagNum
    {
        private static void Postfix(ref int __result)
        {
            if (!Main.ForceTalentCap.Value) return;
            if (Main.VerboseLog.Value)
                Main.Log($"[天賦上限-extra] CustomDifficultyData result={__result}");
            __result = Math.Max(__result, Main.TalentCapValue.Value);
        }
    }


    [HarmonyPatch(typeof(Il2Cpp.StartMenuController), "StartChooseTagClicked")]
    internal static class Patch_StartChooseTagClicked
    {
        private static void Prefix(int tagID, out int __state)
        {
            __state = CountTags();
        }

        private static void Postfix(Il2Cpp.StartMenuController __instance, int tagID, int __state)
        {
            int after = CountTags();
            if (after > __state)
            {
                if (Main.VerboseLog.Value) Main.Log($"[创建天赋] tagID={tagID} 正常加入（已选 {__state}->{after}）");
                return;
            }
            if (!Main.ForceTalentCap.Value) return;
            // 被 5 个上限拒绝：直接塞进 heroTagData
            try
            {
                var h = GetHero();
                if (h == null || h.heroTagData == null) return;
                for (int i = 0; i < h.heroTagData.Count; i++)
                    if (h.heroTagData[i].tagID == tagID) return;
                var tag = new Il2Cpp.HeroTagData(tagID, -1f, null);
                h.heroTagData.Add(tag);
                Main.Log($"[创建天赋] tagID={tagID} 被上限拒绝，强制加入（已选 {CountTags()}）");
                try { __instance.RefreshTagMenu(); } catch { }
            }
            catch (Exception e) { Main.Log("[创建天赋] 强制加入失败: " + e); }
        }

        private static Il2Cpp.HeroData GetHero()
        {
            try
            {
                var sg = Il2Cpp.StartGameSettingController.Instance;
                return sg != null ? sg.Player : null;
            }
            catch { return null; }
        }

        private static int CountTags()
        {
            try
            {
                var h = GetHero();
                return (h != null && h.heroTagData != null) ? h.heroTagData.Count : -1;
            }
            catch { return -1; }
        }
    }

    [HarmonyPatch(typeof(Il2Cpp.StartMenuController), "RefreshTagMenu")]
    internal static class Patch_RewriteCreationCap
    {
        private static void Postfix(Il2Cpp.StartMenuController __instance)
        {
            if (!Main.ForceTalentCap.Value) return;
            try
            {
                int cap = Math.Max(1, Main.TalentCapValue.Value);
                int count = -1;
                try
                {
                    var sg = Il2Cpp.StartGameSettingController.Instance;
                    var h = sg != null ? sg.Player : null;
                    if (h != null && h.heroTagData != null) count = h.heroTagData.Count;
                }
                catch { }
                var root = __instance.tagRoot;
                int n = 0;
                if (root != null) n = Rewrite(root.transform, cap, 0);
                int en = ReEnable(__instance);
                if (n > 0 || en > 0) Main.Log($"[创建天赋] 改写={n} 重新启用={en}：已选={count} 上限={cap}");
            }
            catch (Exception e) { Main.Log("[创建天赋] 改写失败: " + e.Message); }
        }

        private static int ReEnable(Il2Cpp.StartMenuController menu)
        {
            int found = 0, disabled = 0, enabledNow = 0;
            try
            {
                var list = menu.allTagGrid;
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        var go = list[i];
                        if (go == null) continue;
                        Scan(go.transform, 0, ref found, ref disabled, ref enabledNow);
                    }
                }
            }
            catch { }
            if (found > 0)
                Main.Log($"[创建天赋] 按钮 found={found} 禁用={disabled} 已启用={enabledNow}");
            return enabledNow;
        }

        private static void Scan(Transform t, int depth, ref int found, ref int disabled, ref int enabledNow)
        {
            if (t == null || depth > 4) return;
            try
            {
                var b = t.GetComponent<Button>();
                if (b != null) { found++; if (!b.interactable) { b.interactable = true; disabled++; enabledNow++; } }
            }
            catch { }
            try
            {
                var tg = t.GetComponent<Toggle>();
                if (tg != null) { found++; if (!tg.interactable) { tg.interactable = true; disabled++; enabledNow++; } }
            }
            catch { }
            int c = 0;
            try { c = t.childCount; } catch { }
            for (int i = 0; i < c; i++)
            {
                try { Scan(t.GetChild(i), depth + 1, ref found, ref disabled, ref enabledNow); } catch { }
            }
        }

        private static int Rewrite(Transform t, int cap, int depth)
        {
            if (t == null || depth > 7) return 0;
            int n = 0;
            try
            {
                var txt = t.GetComponent<Text>();
                if (txt != null && Fix(txt.text, txt, cap)) n++;
            }
            catch { }
            try
            {
                var tmp = t.GetComponent<TMP_Text>();
                if (tmp != null && Fix(tmp.text, tmp, cap)) n++;
            }
            catch { }
            int c = 0;
            try { c = t.childCount; } catch { }
            for (int i = 0; i < c; i++)
            {
                try { n += Rewrite(t.GetChild(i), cap, depth + 1); } catch { }
            }
            return n;
        }

        private static bool Fix(string s, Text t, int cap)
        {
            if (string.IsNullOrEmpty(s) || !s.Contains("初始上限")) return false;
            var n = s.Replace("/5", "/" + cap);
            if (n == s) return false;
            t.text = n;
            return true;
        }

        private static bool Fix(string s, TMP_Text t, int cap)
        {
            if (string.IsNullOrEmpty(s) || !s.Contains("初始上限")) return false;
            var n = s.Replace("/5", "/" + cap);
            if (n == s) return false;
            t.text = n;
            return true;
        }
    }
}
