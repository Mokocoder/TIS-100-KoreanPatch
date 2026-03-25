using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

namespace TIS100Korean
{
    static class Patch
    {
        [DllImport("kernel32.dll")]
        static extern bool VirtualProtect(IntPtr addr, uint size, uint prot, out uint old);

        [DllImport("gdi32.dll")]
        static extern int AddFontResourceEx(string path, uint fl, IntPtr pdv);

        static FieldInfo _fText;
        static FieldInfo _fDisableCallback;
        static FieldInfo _fFontData;
        static FieldInfo _fFont;
        static Font _koreanFont;
        static readonly Dictionary<string, string> _cache = new Dictionary<string, string>();

        public static void Apply(string patchDir)
        {
            PatchTitleWidget();
            PatchQuantumChat();
            new Thread(() => InstallRuntimeHook(patchDir)) { IsBackground = true }.Start();
        }

        static void PatchTitleWidget()
        {
            var flags = BindingFlags.Public | BindingFlags.Static;
            foreach (var name in new[] { "Text1", "Text2", "Text3", "Text4" })
            {
                try
                {
                    var fi = typeof(TitleWidget).GetField(name, flags);
                    if (fi == null) continue;
                    var tr = Translations.Get((string)fi.GetValue(null));
                    if (tr != null) fi.SetValue(null, tr);
                }
                catch { }
            }
        }

        static void PatchQuantumChat()
        {
            try
            {
                var arrField = typeof(QuantumChat).GetField(
                    "gclass41_0", BindingFlags.NonPublic | BindingFlags.Static);
                if (arrField == null) return;

                var arr = (Array)arrField.GetValue(null);
                if (arr == null) return;

                var strField = arr.GetType().GetElementType()
                    .GetField("gparam_1", BindingFlags.Public | BindingFlags.Instance);
                if (strField == null) return;

                for (int i = 0; i < arr.Length; i++)
                {
                    var elem = arr.GetValue(i);
                    var formatted = (string)strField.GetValue(elem);
                    if (string.IsNullOrEmpty(formatted)) continue;

                    var tr = Translations.Get(UnformatChat(formatted));
                    if (tr == null) continue;

                    strField.SetValue(elem, FormatChat(tr));
                }
            }
            catch { }
        }

        static void InstallRuntimeHook(string patchDir)
        {
            Thread.Sleep(2000);

            try
            {
                var bf = BindingFlags.NonPublic | BindingFlags.Instance;
                _fText            = typeof(Text).GetField("m_Text", bf);
                _fDisableCallback = typeof(Text).GetField("m_DisableFontTextureRebuiltCallback", bf);
                _fFontData        = typeof(Text).GetField("m_FontData", bf);
                _fFont            = typeof(FontData).GetField("m_Font", bf);

                JmpDetour(
                    typeof(Text).GetMethod("OnFillVBO", bf),
                    typeof(Patch).GetMethod("OnFillVBOHook", BindingFlags.Static | BindingFlags.NonPublic));
            }
            catch { }

            try { _koreanFont = ResolveFont(patchDir); }
            catch { }
        }

        static void OnFillVBOHook(Text self, List<UIVertex> vbo)
        {
            var original = (string)_fText.GetValue(self);
            var display = original;
            bool translated = false;

            if (!string.IsNullOrEmpty(original))
            {
                string cached;
                if (!_cache.TryGetValue(original, out cached))
                {
                    cached = Translations.Translate(original);
                    _cache[original] = cached;
                }

                if (cached != null)
                {
                    display = cached;
                    translated = true;
                }
            }

            if (translated && _koreanFont != null)
                _fFont.SetValue(_fFontData.GetValue(self), _koreanFont);

            Render(self, display, vbo);
        }

        static void Render(Text self, string display, List<UIVertex> vbo)
        {
            if ((UnityEngine.Object)self.font == (UnityEngine.Object)null)
                return;

            _fDisableCallback.SetValue(self, true);

            self.cachedTextGenerator.Populate(
                display, self.GetGenerationSettings(self.rectTransform.rect.size));

            var rect   = self.rectTransform.rect;
            var pivot  = Text.GetTextAnchorPivot(self.alignment);
            var anchor = new Vector2(
                (double)pivot.x != 1.0 ? rect.xMin : rect.xMax,
                (double)pivot.y != 0.0 ? rect.yMax : rect.yMin);
            var offset = self.PixelAdjustPoint(anchor) - anchor;
            var verts  = self.cachedTextGenerator.verts;
            var scale  = 1f / self.pixelsPerUnit;

            for (int i = 0; i < verts.Count; i++)
            {
                var v = verts[i];
                v.position *= scale;
                v.position.x += offset.x;
                v.position.y += offset.y;
                vbo.Add(v);
            }

            _fDisableCallback.SetValue(self, false);
        }

        static Font ResolveFont(string dir)
        {
            foreach (var ext in new[] { "*.ttf", "*.otf" })
            {
                try
                {
                    var files = Directory.GetFiles(dir, ext);
                    if (files.Length > 0)
                    {
                        AddFontResourceEx(files[0], 0x10, IntPtr.Zero);
                        var f = Font.CreateDynamicFontFromOSFont(
                            Path.GetFileNameWithoutExtension(files[0]), 12);
                        if (f != null) return f;
                    }
                }
                catch { }
            }

            foreach (var name in new[] { "Malgun Gothic", "Gulim", "Arial Unicode MS" })
            {
                try
                {
                    var f = Font.CreateDynamicFontFromOSFont(name, 12);
                    if (f != null) return f;
                }
                catch { }
            }
            return null;
        }

        static unsafe void JmpDetour(MethodInfo from, MethodInfo to)
        {
            RuntimeHelpers.PrepareMethod(from.MethodHandle);
            RuntimeHelpers.PrepareMethod(to.MethodHandle);
            var src = from.MethodHandle.GetFunctionPointer();
            var dst = to.MethodHandle.GetFunctionPointer();
            uint old;
            VirtualProtect(src, 5, 0x40, out old);
            byte* p = (byte*)src;
            p[0] = 0xE9;
            *(int*)(p + 1) = (int)((long)dst - (long)src - 5);
            VirtualProtect(src, 5, old, out old);
        }

        static string FormatChat(string message)
        {
            const int width = 17;
            var sb = new StringBuilder();
            int remaining = width;
            sb.Append('>');

            foreach (var word in message.Split(' '))
            {
                var w = word.Length + 1 <= width ? word : word.Substring(0, width - 1);
                if (w.Length + 1 > remaining)
                {
                    remaining = width;
                    sb.Append("\n ");
                }
                sb.Append(' ');
                sb.Append(w);
                remaining -= w.Length + 1;
            }
            sb.Append('\n');
            return sb.ToString();
        }

        static string UnformatChat(string formatted)
        {
            return formatted.TrimStart('>').Replace("\n  ", " ").Replace("\n", "").Trim();
        }
    }
}
