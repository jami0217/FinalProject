using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace FinalProject.Gym.Core
{
    // A small Resources asset references the ORIGINAL bundled font; no duplicate font binary,
    // global TMP setting changes, or scene-owned runtime atlas is needed.
    [CreateAssetMenu(menuName = "Gym/Chinese Font Settings", fileName = "GymChineseFont")]
    public sealed class ChineseFontProvider : ScriptableObject
    {
        [SerializeField] private Font sourceFont;
        [SerializeField] private TMP_FontAsset fontAsset;
        private const string Probe = "繁體中文深蹲焦慮器材對話";
        private static ChineseFontProvider configuration;
        private static TMP_FontAsset defaultFont;
        private static bool warned;
        private static readonly Dictionary<int, TMP_FontAsset> preferences = new Dictionary<int, TMP_FontAsset>();
        private static readonly Dictionary<string, TMP_FontAsset> sources = new Dictionary<string, TMP_FontAsset>();
        private static readonly List<TMP_FontAsset> ownedFonts = new List<TMP_FontAsset>();

        private static ChineseFontProvider Configuration => configuration != null ? configuration
            : configuration = Resources.Load<ChineseFontProvider>("GymChineseFont");
        public static Font SourceFont => Configuration != null ? Configuration.sourceFont : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Release();
            configuration = null; warned = false;
            Application.quitting -= Release;
            Application.quitting += Release;
        }

        public static TMP_FontAsset Resolve(TMP_FontAsset preferred = null)
        {
            ChineseFontProvider settings = Configuration;
            if (!Application.isPlaying)
                return preferred != null ? preferred : settings != null && settings.fontAsset != null
                    ? settings.fontAsset : TMP_Settings.defaultFontAsset;
            if (preferred != null)
            {
                int key = preferred.GetInstanceID();
                if (!preferences.TryGetValue(key, out TMP_FontAsset resolved))
                {
                    if (preferred.sourceFontFile != null)
                        resolved = FromSource(preferred.sourceFontFile, Mathf.Clamp(Mathf.RoundToInt(preferred.faceInfo.pointSize), 8, 48),
                            preferred.atlasPadding, preferred.atlasRenderMode);
                    else if (preferred.HasCharacters(Probe)) resolved = preferred;
                    preferences[key] = resolved;
                }
                if (resolved != null) return resolved;
            }
            if (defaultFont != null) return defaultFont;
            if (settings != null)
            {
                Font source = settings.sourceFont != null ? settings.sourceFont
                    : settings.fontAsset != null ? settings.fontAsset.sourceFontFile : null;
                if (source != null) defaultFont = FromSource(source, 48, 9, GlyphRenderMode.SDFAA);
            }
            if (defaultFont == null)
            {
                string[] families = { "PingFang TC", "Microsoft JhengHei", "Noto Sans CJK TC", "Noto Sans CJK SC", "Arial Unicode MS" };
                foreach (string family in families)
                {
                    TMP_FontAsset candidate = TMP_FontAsset.CreateFontAsset(family, "Regular", 48);
                    if (!Accept(candidate)) continue;
                    defaultFont = candidate; break;
                }
            }
            if (defaultFont == null && !warned)
            {
                warned = true;
                Debug.LogWarning("Chinese UI needs Resources/GymChineseFont with a CJK Source Font. The bundled Noto Sans CJK TC font is recommended.");
            }
            return defaultFont != null ? defaultFont : TMP_Settings.defaultFontAsset;
        }

        private static TMP_FontAsset FromSource(Font source, int size, int padding, GlyphRenderMode mode)
        {
            string key = source.GetInstanceID() + ":" + size + ":" + padding + ":" + (int)mode;
            if (sources.TryGetValue(key, out TMP_FontAsset cached)) return cached;
            TMP_FontAsset created = TMP_FontAsset.CreateFontAsset(source, size, padding, mode, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
            sources[key] = Accept(created) ? created : null;
            return sources[key];
        }

        private static bool Accept(TMP_FontAsset candidate)
        {
            if (candidate == null) return false;
            candidate.isMultiAtlasTexturesEnabled = true;
            candidate.ReadFontAssetDefinition();
            if (!candidate.HasCharacters(Probe, out uint[] missing, false, true))
            { DestroyOwned(candidate); return false; }
            candidate.name += " (Gym Runtime Chinese)";
            candidate.hideFlags = HideFlags.DontSave;
            ownedFonts.Add(candidate);
            return true;
        }

        public static void ApplyToChildren(Transform root, TMP_FontAsset preferred = null, bool preserveLatinFonts = false)
        {
            if (root == null) return;
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (preserveLatinFonts && !ContainsChinese(text.text)) continue;
                TMP_FontAsset font = Resolve(preferred != null ? preferred : preserveLatinFonts ? text.font : null);
                if (font == null) continue;
                text.font = font;
                // Discard a stale LiberationSans material preset when changing the font atlas.
                text.fontSharedMaterial = font.material;
            }
        }

        private static bool ContainsChinese(string text)
        {
            if (text == null) return false;
            foreach (char c in text)
                if ((c >= '\u3400' && c <= '\u9fff') || (c >= '\uf900' && c <= '\ufaff')) return true;
            return false;
        }

        private static void Release()
        {
            foreach (TMP_FontAsset font in ownedFonts) DestroyOwned(font);
            ownedFonts.Clear(); sources.Clear(); preferences.Clear(); defaultFont = null;
        }
        private static void DestroyOwned(TMP_FontAsset font)
        {
            if (font == null) return;
            foreach (Texture2D atlas in font.atlasTextures) if (atlas != null) Destroy(atlas);
            if (font.material != null) Destroy(font.material);
            Destroy(font);
        }
    }
}
