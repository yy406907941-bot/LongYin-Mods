using System;
using System.Text;
using MelonLoader;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.UI;

[assembly: MelonInfo(typeof(LongYinTextProbe.Main), "LongYin.TextProbe", "1.0.0", "coldcoffee")]
[assembly: MelonGame(null, null)]

namespace LongYinTextProbe
{
    public class Main : MelonMod
    {
        private static bool _down;
        private static bool _downR;

        public override void OnInitializeMelon()
        {
            LoggerInstance.Msg("TextProbe 已载入：在空白界面按 F9 导出文本组件信息");
        }

        public override void OnUpdate()
        {
            bool now = false;
            try { now = Input.GetKeyDown(KeyCode.F9); } catch { }
            if (now && !_down) { _down = true; Dump(); }
            if (!now) _down = false;

            bool nowR = false;
            try { nowR = Input.GetKeyDown(KeyCode.F10); } catch { }
            if (nowR && !_downR) { _downR = true; RefreshFight(); }
            if (!nowR) _downR = false;
        }

        private static Il2CppSystem.Type TypeOf<T>()
        {
            return Il2CppSystem.Type.internal_from_handle(
                IL2CPP.il2cpp_class_get_type(Il2CppClassPointerStore<T>.NativeClassPtr));
        }

        private static string Path(Transform t)
        {
            var sb = new StringBuilder();
            int depth = 0;
            while (t != null && depth < 6)
            {
                if (sb.Length > 0) sb.Insert(0, "/");
                sb.Insert(0, t.gameObject.name);
                t = t.parent; depth++;
            }
            return sb.ToString();
        }

        private static string HasMask(Transform t)
        {
            var sb = new StringBuilder();
            int d = 0;
            while (t != null && d < 5)
            {
                try { if (t.GetComponent<UnityEngine.UI.RectMask2D>() != null) sb.Append("RectMask2D:").Append(t.gameObject.name).Append(' '); } catch { }
                try { if (t.GetComponent<UnityEngine.UI.Mask>() != null) sb.Append("Mask:").Append(t.gameObject.name).Append(' '); } catch { }
                t = t.parent; d++;
            }
            return sb.Length == 0 ? "none" : sb.ToString();
        }

        private void RefreshFight()
        {
            try
            {
                var arr = UnityEngine.Object.FindObjectsOfType(TypeOf<Il2Cpp.HeroDetailController>());
                LoggerInstance.Msg($"RefreshFight: controllers={arr?.Length}");
                if (arr == null) return;
                for (int i = 0; i < arr.Length; i++)
                {
                    var c = arr[i]?.TryCast<Il2Cpp.HeroDetailController>();
                    if (c == null) continue;
                    try
                    {
                        c.RefreshFightData();
                        LoggerInstance.Msg($"RefreshFightData OK on {c.gameObject.name} ({Path(c.transform)})");
                    }
                    catch (Exception e)
                    {
                        LoggerInstance.Warning("RefreshFightData 异常: " + e);
                    }
                }
            }
            catch (Exception e) { LoggerInstance.Warning("RefreshFight 失败: " + e.Message); }
        }

        private void Dump()
        {
            var log = LoggerInstance;
            int tmpTotal = 0, tmpBad = 0, txtTotal = 0, txtBad = 0;
            log.Msg("==== TextProbe dump begin ====");

            try
            {
                var arr = UnityEngine.Object.FindObjectsOfType(TypeOf<TMP_Text>());
                if (arr != null)
                {
                    for (int i = 0; i < arr.Length; i++)
                    {
                        var o = arr[i];
                        var t = o?.TryCast<TMP_Text>();
                        if (t == null) continue;
                        tmpTotal++;
                        string txt = "";
                        try { txt = t.text ?? ""; } catch { }
                        string fontName = "null", matName = "null";
                        float alpha = -1f;
                        try { fontName = t.font != null ? t.font.name : "null"; } catch { }
                        try { matName = t.fontSharedMaterial != null ? t.fontSharedMaterial.name : "null"; } catch { }
                        try { alpha = ((Color)t.color).a; } catch { }
                        bool bad = fontName == "null" || matName == "null" || alpha <= 0.01f;
                        if (bad) tmpBad++;
                        if (bad || txt.Length > 0)
                        {
                            log.Msg($"[TMP] path={Path(t.transform)} active={t.gameObject.activeInHierarchy} enabled={t.enabled} " +
                                    $"len={txt.Length} txt={(txt.Length > 14 ? txt.Substring(0, 14) : txt)} " +
                                    $"font={fontName} mat={matName} alpha={alpha:0.##} size={t.fontSize:0.#}");
                        }
                    }
                }
            }
            catch (Exception e) { log.Warning("TMP dump 失败: " + e.Message); }

            try
            {
                var arr = UnityEngine.Object.FindObjectsOfType(TypeOf<Text>());
                if (arr != null)
                {
                    for (int i = 0; i < arr.Length; i++)
                    {
                        var t = arr[i]?.TryCast<Text>();
                        if (t == null) continue;
                        txtTotal++;
                        string txt = "";
                        try { txt = t.text ?? ""; } catch { }
                        string fontName = "null";
                        float alpha = -1f;
                        try { fontName = t.font != null ? t.font.name : "null"; } catch { }
                        try { alpha = ((Color)t.color).a; } catch { }
                        bool bad = fontName == "null" || alpha <= 0.01f;
                        if (bad) txtBad++;
                        string fullPath = Path(t.transform);
                        bool inPanel = fullPath.Contains("HeroDetailPanel") || fullPath.Contains("InfoTabs");
                        if (bad || txt.Length > 0 || inPanel)
                        {
                            string fontMat = "null", fontTex = "null";
                            try { fontMat = t.font.material != null ? t.font.material.name : "null"; } catch { }
                            try { var mt = t.font.material != null ? t.font.material.mainTexture : null; fontTex = mt != null ? (mt.width + "x" + mt.height) : "null"; } catch { }
                            string col = "?";
                            try { var c = (Color)t.color; col = $"({c.r:0.##},{c.g:0.##},{c.b:0.##},{c.a:0.##})"; } catch { }
                            string canv = "?", craw = "?";
                            try { var cv = t.canvas; canv = cv != null ? (cv.name + "/" + cv.renderMode + "/" + cv.sortingOrder) : "null"; } catch { }
                            try { craw = t.canvasRenderer.GetAlpha().ToString("0.##"); } catch { }
                            float mw = 0, mh = 0, sw = 0, sh = 0;
                            try { var r = t.rectTransform.rect; mw = r.width; mh = r.height; } catch { }
                            try { var sc = t.rectTransform.lossyScale; sw = sc.x; sh = sc.y; } catch { }
                            log.Msg($"[Text] path={fullPath} canvas=[{canv}] enabled={t.enabled} " +
                                    $"len={txt.Length} txt={(txt.Length > 14 ? txt.Substring(0, 14) : txt)} " +
                                    $"font={fontName} fontMat={fontMat} fontTex={fontTex} color={col} size={t.fontSize:0.#} " +
                                    $"rect={mw:0}x{mh:0} scale={sw:0.##}x{sh:0.##} craw={craw} mask={HasMask(t.transform)}");
                        }
                    }
                }
            }
            catch (Exception e) { log.Warning("UGUI Text dump 失败: " + e.Message); }

            log.Msg($"==== TextProbe dump end: TMP {tmpTotal} (bad {tmpBad}) | UGUI Text {txtTotal} (bad {txtBad}) ====");
        }
    }

    [HarmonyPatch(typeof(Il2Cpp.HeroDetailController), "RefreshFightData")]
    internal static class Patch_RefreshFightData
    {
        private static Exception Finalizer(Exception __exception)
        {
            if (__exception != null)
                MelonLogger.Warning("[RefreshFightData 抛出] " + __exception.GetType().Name + ": " + __exception.Message);
            return __exception;
        }
    }
}
