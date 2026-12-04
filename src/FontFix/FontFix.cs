using System;
using System.Reflection;
using HarmonyLib;
using Il2CppInterop.Runtime;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;

[assembly: MelonInfo(typeof(LongYinFontFix.Main), "LongYin.FontFix", "1.0.0", "coldcoffee")]
[assembly: MelonGame(null, null)]

namespace LongYinFontFix
{
    public class Main : MelonMod
    {
        public static MelonPreferences_Category Category;
        public static MelonPreferences_Entry<bool> Enabled;
        public static MelonPreferences_Entry<string> FontName;
        public static Font CjkFont;
        public static Main Instance;
        private bool _scanned;
        private int _scanTries;

        public override void OnInitializeMelon()
        {
            Instance = this;
            Category = MelonPreferences.CreateCategory("FontFix");
            Enabled = Category.CreateEntry("Enabled", true, null,
                "把用 Arial 的 Text 自动换成游戏内嵌中文字体（Wine 下 Arial 没有中文字形）。");
            FontName = Category.CreateEntry("FontName", "SourceHanSansCN-Regular", null,
                "优先使用的游戏内嵌字体名（找不到就回退到任意 SourceHanSans）。");
            HarmonyInstance.PatchAll(Assembly.GetExecutingAssembly());
            LoggerInstance.Msg("FontFix 已载入");
        }

        public override void OnUpdate()
        {
            if (!Enabled.Value) return;
            if (CjkFont == null) { if (++_scanTries > 600) return; EnsureFont(); return; }
            if (!_scanned) { _scanned = true; FixAll(); }
        }

        internal static void EnsureFont()
        {
            if (CjkFont != null) return;
            try
            {
                var type = Il2CppSystem.Type.internal_from_handle(
                    IL2CPP.il2cpp_class_get_type(Il2CppClassPointerStore<Font>.NativeClassPtr));
                var arr = Resources.FindObjectsOfTypeAll(type);
                if (arr == null) return;
                Font fallback = null;
                for (int i = 0; i < arr.Length; i++)
                {
                    var f = arr[i]?.TryCast<Font>();
                    if (f == null || string.IsNullOrEmpty(f.name)) continue;
                    if (f.name == FontName.Value) { CjkFont = f; break; }
                    if (f.name.Contains("SourceHanSans") && fallback == null) fallback = f;
                }
                if (CjkFont == null) CjkFont = fallback;
                if (CjkFont != null) MelonLogger.Msg($"[FontFix] 使用字体: {CjkFont.name}");
            }
            catch (Exception e) { MelonLogger.Warning("[FontFix] 查找字体失败: " + e.Message); }
        }

        internal static bool NeedsFix(Font f)
        {
            if (f == null) return true;
            var n = f.name;
            return n == "Arial" || n == "Liberation Sans" || n == "LiberationSans";
        }

        internal static void FixText(Text t)
        {
            if (t == null || CjkFont == null) return;
            try
            {
                if (NeedsFix(t.font))
                {
                    string old = t.font != null ? t.font.name : "null";
                    t.font = CjkFont;
                    MelonLogger.Msg($"[FontFix] {old} -> {CjkFont.name} @ {t.gameObject.name}");
                }
            }
            catch (Exception e) { MelonLogger.Warning("[FontFix] 替换失败: " + e.Message); }
        }

        private void FixAll()
        {
            try
            {
                var type = Il2CppSystem.Type.internal_from_handle(
                    IL2CPP.il2cpp_class_get_type(Il2CppClassPointerStore<Text>.NativeClassPtr));
                var arr = UnityEngine.Object.FindObjectsOfType(type);
                int n = 0, fixedCount = 0;
                if (arr != null)
                {
                    for (int i = 0; i < arr.Length; i++)
                    {
                        var t = arr[i]?.TryCast<Text>();
                        if (t == null) continue;
                        n++;
                        bool need = NeedsFix(t.font);
                        FixText(t);
                        if (need) fixedCount++;
                    }
                }
                LoggerInstance.Msg($"[FontFix] 扫描 {n} 个 Text，替换 {fixedCount} 个 Arial");
            }
            catch (Exception e) { LoggerInstance.Warning("[FontFix] 扫描失败: " + e.Message); }
        }
    }

    [HarmonyPatch(typeof(Text), "set_font")]
    internal static class Patch_SetFont
    {
        private static void Prefix(ref Font __0)
        {
            if (!Main.Enabled.Value) return;
            Main.EnsureFont();
            if (Main.NeedsFix(__0) && Main.CjkFont != null) __0 = Main.CjkFont;
        }
    }

    [HarmonyPatch(typeof(Text), "OnEnable")]
    internal static class Patch_TextOnEnable
    {
        private static void Postfix(Text __instance)
        {
            if (!Main.Enabled.Value) return;
            Main.EnsureFont();
            Main.FixText(__instance);
        }
    }
}
