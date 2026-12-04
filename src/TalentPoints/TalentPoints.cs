using System;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(LongYinTalentPoints.Main), "LongYin.TalentPoints", "1.0.0", "coldcoffee")]
[assembly: MelonGame(null, null)]

namespace LongYinTalentPoints
{
    public class Main : MelonMod
    {
        public static MelonPreferences_Category Cat;
        public static MelonPreferences_Entry<bool> Enabled;
        public static MelonPreferences_Entry<int> TagPoints;
        public static Main Instance;
        private float _next;
        private bool _logged;

        public override void OnInitializeMelon()
        {
            Instance = this;
            Cat = MelonPreferences.CreateCategory("TalentPoints");
            Enabled = Cat.CreateEntry("Enabled", true, null, "天賦點固定为 TagPoints（游戏内 + 开局）。");
            TagPoints = Cat.CreateEntry("TagPoints", 10000, null, "天賦點数量。");
            LoggerInstance.Msg($"TalentPoints 已载入: Enabled={Enabled.Value}, 天賦點={TagPoints.Value}");
        }

        internal static bool Refreshing;
        internal static void FixAndRefresh(Il2Cpp.StartMenuController menu)
        {
            if (Refreshing) return;
            int target = TagPoints.Value;
            try
            {
                var sg = Il2Cpp.StartGameSettingController.Instance;
                var h = sg != null ? sg.Player : null;
                if (h != null && h.heroTagPoint < target)
                {
                    h.heroTagPoint = target;
                    Refreshing = true;
                    try { menu.RefreshTagMenu(); } finally { Refreshing = false; }
                    MelonLogger.Msg($"[天賦點] 创建界面点数已设为 {target}");
                }
            }
            catch (Exception e) { MelonLogger.Warning("[天賦點] 创建界面设置失败: " + e.Message); }
        }

        private void Apply(string tag, Il2Cpp.HeroData h, int target)
        {
            if (h == null) return;
            if (!_logged)
                LoggerInstance.Msg($"[天賦點] {tag}: heroID={h.heroID} heroTagPoint={h.heroTagPoint} isTemp={h.isTempHero}");
            if (h.heroTagPoint < target)
            {
                h.heroTagPoint = target;
                if (!_logged)
                {
                    _logged = true;
                    LoggerInstance.Msg($"[天賦點] 已设置为 {target}（{tag}, heroID={h.heroID}）");
                }
            }
        }

        public override void OnUpdate()
        {
            if (!Enabled.Value) return;
            if (Time.realtimeSinceStartup < _next) return;
            _next = Time.realtimeSinceStartup + 0.5f;
            try
            {
                int target = TagPoints.Value;

                var gc = Il2Cpp.GameController.Instance;
                var wd = gc != null ? gc.worldData : null;
                var player = wd != null ? wd.Player() : null;
                Apply("player", player, target);

                var sg = Il2Cpp.StartGameSettingController.Instance;
                var preview = sg != null ? sg.Player : null;
                Apply("setting.Player", preview, target);
            }
            catch (Exception e)
            {
                LoggerInstance.Warning("[天賦點] 设置失败: " + e.Message);
            }
        }
    }

    [HarmonyPatch(typeof(Il2Cpp.StartMenuController), "RefreshTagMenu")]
    internal static class Patch_RefreshTagMenu
    {
        private static void Postfix(Il2Cpp.StartMenuController __instance)
        {
            if (!Main.Enabled.Value) return;
            Main.FixAndRefresh(__instance);
        }
    }
}
