using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using I2.Loc;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

[assembly: AssemblyVersion("1.0.0")]

// UCHArabic: Arabic menus for Ultimate Chicken Horse.
// - replaces the I2 Localization text of every language with Arabic from uch_ar.txt (next to the dll)
// - shapes Arabic letters and lays lines out right-to-left on every UI.Text, with an Arabic font
namespace UCHArabic
{
    [BepInPlugin("UCHArabic", "UCH Arabic", "1.0.0")]
    public class ArabicPlugin : BaseUnityPlugin
    {
        public static ConfigEntry<bool> Enabled;
        public static ConfigEntry<string> FontName;
        public static ArabicPlugin Instance;

        // term -> arabic
        public static readonly Dictionary<string, string> Terms = new Dictionary<string, string>();
        // literal english text (set from code, not through I2) -> arabic
        public static readonly Dictionary<string, string> Literals = new Dictionary<string, string>();

        public static bool Dump;
        static readonly HashSet<string> seen = new HashSet<string>();
        static readonly object seenLock = new object();

        void Awake()
        {
            Instance = this;
            Enabled = Config.Bind("General", "Enabled", true, "Show the game in Arabic");
            FontName = Config.Bind("General", "Font", "Tahoma", "Windows font used for Arabic text");
            Dump = Environment.GetEnvironmentVariable("UCHAR_DUMP") == "1";
            if (!Enabled.Value)
            {
                Logger.LogInfo("disabled in config");
                return;
            }
            LoadTable();
            new Harmony("UCHArabic").PatchAll();
            StartCoroutine(ApplyWhenReady());
            Logger.LogInfo("UCHArabic started: " + Terms.Count + " terms, " + Literals.Count + " literals");
        }

        static string Dir
        {
            get { return Path.GetDirectoryName(typeof(ArabicPlugin).Assembly.Location); }
        }

        static string Unescape(string s)
        {
            return s.Replace("\\n", "\n").Replace("\\t", "\t");
        }

        static string Escape(string s)
        {
            return (s ?? "").Replace("\r", "").Replace("\n", "\\n").Replace("\t", "\\t");
        }

        void LoadTable()
        {
            string path = Path.Combine(Dir, "uch_ar.txt");
            if (!File.Exists(path))
            {
                Logger.LogWarning("missing " + path);
                return;
            }
            foreach (var raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                if (raw.Length == 0 || raw.StartsWith("#"))
                {
                    continue;
                }
                int tab = raw.IndexOf('\t');
                if (tab <= 0)
                {
                    continue;
                }
                string key = raw.Substring(0, tab);
                string val = Unescape(raw.Substring(tab + 1));
                if (val.Length == 0)
                {
                    continue;
                }
                if (key.StartsWith("@"))
                {
                    Literals[Unescape(key.Substring(1))] = val;
                }
                else
                {
                    Terms[key] = val;
                }
            }
        }

        IEnumerator ApplyWhenReady()
        {
            while (LocalizationManager.Sources == null || LocalizationManager.Sources.Count == 0)
            {
                LocalizationManager.UpdateSources();
                yield return new WaitForSecondsRealtime(0.5f);
            }
            ApplyTerms();
            if (Dump)
            {
                StartCoroutine(DumpLoop());
            }
        }

        public static void ApplyTerms()
        {
            int changed = 0;
            var english = new StringBuilder();
            foreach (var src in LocalizationManager.Sources)
            {
                // an online sheet refresh would put the original languages back
                src.GoogleUpdateFrequency = LanguageSourceData.eGoogleUpdateFrequency.Never;
                int en = src.GetLanguageIndex("English");
                foreach (var t in src.mTerms)
                {
                    if (Dump && en >= 0 && en < t.Languages.Length)
                    {
                        english.Append(t.Term).Append('\t').Append(t.TermType).Append('\t').Append(Escape(t.Languages[en])).Append('\n');
                    }
                    string ar;
                    if (!Terms.TryGetValue(t.Term, out ar))
                    {
                        continue;
                    }
                    // text the game sets without I2 (or scene defaults) uses the English value as key
                    if (en >= 0 && en < t.Languages.Length)
                    {
                        string enText = t.Languages[en];
                        if (!string.IsNullOrEmpty(enText) && enText.Trim().Length > 1 && !HasArabicBase(enText) && !Literals.ContainsKey(enText))
                        {
                            Literals[enText] = ar;
                        }
                    }
                    for (int i = 0; i < t.Languages.Length; i++)
                    {
                        t.Languages[i] = ar;
                    }
                    changed++;
                }
                src.UpdateDictionary(true);
            }
            if (Dump)
            {
                File.WriteAllText(Path.Combine(Paths.BepInExRootPath, "uch_terms.tsv"), english.ToString(), Encoding.UTF8);
            }
            LocalizationManager.LocalizeAll(true);
            Debug.Log("[UCHArabic] applied " + changed + " terms");
        }

        static string PathOf(Transform t)
        {
            string p = t.name;
            for (int i = 0; i < 3 && t.parent != null; i++)
            {
                t = t.parent;
                p = t.name + "/" + p;
            }
            return p;
        }

        public static void Seen(string s)
        {
            if (!Dump || string.IsNullOrEmpty(s))
            {
                return;
            }
            lock (seenLock)
            {
                seen.Add(s);
            }
        }

        IEnumerator DumpLoop()
        {
            var visible = new HashSet<string>();
            while (true)
            {
                yield return new WaitForSecondsRealtime(3f);
                foreach (var t in FindObjectsOfType<Text>())
                {
                    if (t != null && t.isActiveAndEnabled && !string.IsNullOrEmpty(t.text) && HasLatin(t.text) && !HasArabicBase(t.text))
                    {
                        visible.Add(t.text + "	[" + PathOf(t.transform) + "]");
                    }
                }
                foreach (var t in FindObjectsOfType<TMPro.TMP_Text>())
                {
                    if (t != null && t.isActiveAndEnabled && !string.IsNullOrEmpty(t.text) && HasLatin(t.text))
                    {
                        visible.Add("TMP:" + t.text + "	[" + PathOf(t.transform) + "]");
                    }
                }
                foreach (var t in FindObjectsOfType<TextMesh>())
                {
                    if (t != null && t.gameObject.activeInHierarchy && !string.IsNullOrEmpty(t.text) && HasLatin(t.text))
                    {
                        visible.Add("MESH:" + t.text + "	[" + PathOf(t.transform) + "]");
                    }
                }
                File.WriteAllLines(Path.Combine(Paths.BepInExRootPath, "uch_visible.txt"), visible.Select(Escape).ToArray(), Encoding.UTF8);
                string[] all;
                lock (seenLock)
                {
                    all = seen.ToArray();
                }
                File.WriteAllLines(Path.Combine(Paths.BepInExRootPath, "uch_seen.txt"), all.Select(Escape).ToArray(), Encoding.UTF8);
            }
        }

        // ---------------- shaping ----------------

        static Font arabicFont;

        public static Font ArabicFont
        {
            get
            {
                if (arabicFont == null)
                {
                    arabicFont = Font.CreateDynamicFontFromOSFont(new[] { FontName.Value, "Tahoma", "Arial", "Segoe UI" }, 32);
                }
                return arabicFont;
            }
        }

        public static bool HasArabicBase(string s)
        {
            if (s == null)
            {
                return false;
            }
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c >= '\u0600' && c <= '\u06FF')
                {
                    return true;
                }
            }
            return false;
        }

        static bool HasLatin(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))
                {
                    return true;
                }
            }
            return false;
        }

        static string StripTags(string s)
        {
            var sb = new StringBuilder(s.Length);
            bool inTag = false;
            foreach (char c in s)
            {
                if (c == '<') inTag = true;
                else if (c == '>' && inTag) { inTag = false; continue; }
                if (!inTag) sb.Append(c);
            }
            return sb.ToString();
        }

        static string ShapeLine(string line)
        {
            if (!HasArabicBase(line))
            {
                return line;
            }
            return LocalizationManager.ApplyRTLfix(line, 0, true);
        }

        static float Measure(Text t, string shaped)
        {
            var settings = t.GetGenerationSettings(Vector2.zero);
            if (t.resizeTextForBestFit)
            {
                settings.fontSize = t.fontSize;
                settings.resizeTextForBestFit = false;
            }
            return t.cachedTextGeneratorForLayout.GetPreferredWidth(shaped, settings) / t.pixelsPerUnit;
        }

        // translate (literal), shape and wrap a string that is about to go into a UI.Text
        static readonly ConditionalWeakTable<Text, string> lastOut = new ConditionalWeakTable<Text, string>();

        public static string Process(Text t, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }
            string prev;
            if (lastOut.TryGetValue(t, out prev) && ReferenceEquals(prev, value) || prev == value)
            {
                return value; // already shaped by us
            }
            string result = ProcessInner(t, value);
            lastOut.Remove(t);
            lastOut.Add(t, result);
            return result;
        }

        static string ProcessInner(Text t, string value)
        {
            string lit;
            if (Literals.TryGetValue(value, out lit) || Literals.TryGetValue(value.Trim(), out lit))
            {
                value = lit;
            }
            else if (Dump && HasLatin(value) && !HasArabicBase(value))
            {
                Seen(value);
            }
            if (!HasArabicBase(value))
            {
                return value;
            }
            if (t.font != ArabicFont)
            {
                t.font = ArabicFont;
            }
            float width = 0f;
            try
            {
                width = t.rectTransform.rect.width;
            }
            catch
            {
            }
            bool wrap = t.horizontalOverflow == HorizontalWrapMode.Wrap && width > 1f;
            var paragraphs = value.Replace("\r", "").Split('\n');
            var outLines = new List<string>();
            foreach (var p in paragraphs)
            {
                if (!wrap || !HasArabicBase(p))
                {
                    outLines.Add(ShapeLine(p));
                    continue;
                }
                var words = p.Split(' ');
                string cur = "";
                foreach (var w in words)
                {
                    string cand = cur.Length == 0 ? w : cur + " " + w;
                    if (cur.Length > 0 && Measure(t, ShapeLine(StripTags(cand))) > width)
                    {
                        outLines.Add(ShapeLine(cur));
                        cur = w;
                    }
                    else
                    {
                        cur = cand;
                    }
                }
                outLines.Add(ShapeLine(cur));
            }
            return string.Join("\n", outLines.ToArray());
        }
    }

    [HarmonyPatch(typeof(Text), "text", MethodType.Setter)]
    static class TextSetterPatch
    {
        [ThreadStatic] static bool busy;

        static void Prefix(Text __instance, ref string value)
        {
            if (busy || __instance == null)
            {
                return;
            }
            busy = true;
            try
            {
                value = ArabicPlugin.Process(__instance, value);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[UCHArabic] shape failed: " + ex.Message);
            }
            finally
            {
                busy = false;
            }
        }
    }

    // texts already in the scene when it loads (never set through the setter)
    [HarmonyPatch(typeof(Text), "OnEnable")]
    static class TextEnablePatch
    {
        static void Postfix(Text __instance)
        {
            string v = __instance.text;
            if (string.IsNullOrEmpty(v))
            {
                return;
            }
            if (ArabicPlugin.HasArabicBase(v) || ArabicPlugin.Literals.ContainsKey(v))
            {
                __instance.text = v; // goes through the setter patch
            }
            else
            {
                ArabicPlugin.Seen(v);
            }
        }
    }
}
