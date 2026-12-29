using System;
using System.Collections.Generic;
using System.Text;

namespace HSRTimer
{
    /// <summary>
    /// Formatting and resolution helpers for tag ids and short names
    /// (e.g., 2-letter abbreviations). Storage and category keys always use
    /// canonical full ids; this helper only controls presentation and
    /// user/console input resolution.
    /// </summary>
    public static class TagDisplay
    {
        /// <summary>
        /// Whether short tag names are currently enabled in settings.
        /// Falls back to <c>false</c> when config or settings are unavailable.
        /// </summary>
        public static bool UseShortNames(ConfigService cfg = null)
        {
            ConfigService service = cfg ?? ConfigService.Instance;
            return service != null && service.Settings != null && service.Settings.UseShortTagNames;
        }

        /// <summary>
        /// Return the short name for <paramref name="tagId"/> (e.g., "CP"),
        /// falling back to the trimmed input if no short name is registered.
        /// </summary>
        public static string ShortName(string tagId)
        {
            if (tagId == null) return "";
            string trimmed = tagId.Trim();
            if (trimmed.Length == 0) return "";

            ITagRule rule = FindRuleCaseInsensitive(trimmed);
            if (rule is IShortNamedTagRule sn && !string.IsNullOrEmpty(sn.ShortName))
                return sn.ShortName;

            string labelShort = TagLabels.ShortName(trimmed);
            if (!string.IsNullOrEmpty(labelShort))
                return labelShort;

            // Built-in fallback for callers before registry boot or historical casing.
            string builtInShort = BuiltInShortName(trimmed);
            if (builtInShort != null)
                return builtInShort;

            return trimmed;
        }

        /// <summary>
        /// Return the canonical tag id for <paramref name="tagId"/>, preserving
        /// trimmed unknown inputs unchanged.
        /// </summary>
        public static string CanonicalId(string tagId)
        {
            if (tagId == null) return "";
            string trimmed = tagId.Trim();
            if (trimmed.Length == 0) return "";

            ITagRule rule = FindRuleCaseInsensitive(trimmed);
            if (rule != null)
                return rule.Id;

            for (int i = 0; i < TagLabels.All.Length; i++)
            {
                string label = TagLabels.All[i];
                if (string.Equals(label, trimmed, StringComparison.OrdinalIgnoreCase))
                    return label;
            }

            // Built-in fallback for callers before registry boot or historical casing.
            string builtInId = BuiltInCanonicalId(trimmed);
            if (builtInId != null)
                return builtInId;

            return trimmed;
        }

        /// <summary>
        /// Resolve a user/console input (full id or short name) case-insensitively
        /// against registered rules and label tags. Exact/case-insensitive id
        /// matches always take priority over short-name matches so a custom tag id
        /// can never be shadowed by another tag's short name. Returns null when
        /// nothing matches.
        /// </summary>
        public static string ResolveId(string idOrShort)
        {
            if (idOrShort == null) return null;
            string trimmed = idOrShort.Trim();
            if (trimmed.Length == 0) return null;

            TagRuleRegistry registry = TagRuleRegistry.Instance;

            // Pass 1: exact / case-insensitive id matches.
            if (registry != null)
            {
                ITagRule exact = registry.Find(trimmed);
                if (exact != null)
                    return exact.Id;

                foreach (ITagRule rule in registry.All)
                {
                    if (rule != null && string.Equals(rule.Id, trimmed, StringComparison.OrdinalIgnoreCase))
                        return rule.Id;
                }
            }

            for (int i = 0; i < TagLabels.All.Length; i++)
            {
                string label = TagLabels.All[i];
                if (string.Equals(label, trimmed, StringComparison.OrdinalIgnoreCase))
                    return label;
            }

            // Pass 2: case-insensitive short-name matches.
            if (registry != null)
            {
                foreach (ITagRule rule in registry.All)
                {
                    if (rule is IShortNamedTagRule sn
                        && !string.IsNullOrEmpty(sn.ShortName)
                        && string.Equals(sn.ShortName, trimmed, StringComparison.OrdinalIgnoreCase))
                    {
                        return rule.Id;
                    }
                }
            }

            for (int i = 0; i < TagLabels.All.Length; i++)
            {
                string label = TagLabels.All[i];
                string shortName = TagLabels.ShortName(label);
                if (!string.IsNullOrEmpty(shortName)
                    && string.Equals(shortName, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return label;
                }
            }

            return null;
        }

        /// <summary>Format a single tag as either its short name or canonical id.</summary>
        public static string FormatTag(string tagId, bool useShort)
        {
            if (tagId == null || tagId.Trim().Length == 0) return "";
            return useShort ? ShortName(tagId) : CanonicalId(tagId);
        }

        /// <summary>Format a single tag according to the current short-name setting.</summary>
        public static string FormatTag(string tagId, ConfigService cfg = null)
        {
            return FormatTag(tagId, UseShortNames(cfg));
        }

        /// <summary>
        /// Format a list of tag ids joined by <paramref name="separator"/>,
        /// returning <paramref name="emptyFallback"/> when none remain.
        /// </summary>
        public static string FormatTags(
            IList<string> tagIds,
            bool useShort,
            string separator = ", ",
            string emptyFallback = "")
        {
            string fallback = emptyFallback ?? "";
            if (tagIds == null || tagIds.Count == 0) return fallback;

            string sep = separator ?? ", ";
            var sb = new StringBuilder();
            for (int i = 0; i < tagIds.Count; i++)
            {
                string formatted = FormatTag(tagIds[i], useShort);
                if (formatted.Length == 0) continue;
                if (sb.Length > 0) sb.Append(sep);
                sb.Append(formatted);
            }
            return sb.Length > 0 ? sb.ToString() : fallback;
        }

        /// <summary>
        /// Format a list of tag ids according to the current short-name setting.
        /// </summary>
        public static string FormatTags(
            IList<string> tagIds,
            ConfigService cfg = null,
            string separator = ", ",
            string emptyFallback = "")
        {
            return FormatTags(tagIds, UseShortNames(cfg), separator, emptyFallback);
        }

        /// <summary>
        /// Format a '+'-delimited category key as either short names or canonical
        /// ids, returning "Any" for null, empty, or "Any" keys.
        /// </summary>
        public static string FormatCategoryKey(string categoryKey, bool useShort)
        {
            if (categoryKey == null) return "Any";
            string trimmed = categoryKey.Trim();
            if (trimmed.Length == 0 || string.Equals(trimmed, "Any", StringComparison.OrdinalIgnoreCase))
                return "Any";

            string[] parts = trimmed.Split('+');
            var sb = new StringBuilder();
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                if (part.Length == 0) continue;
                string formatted = FormatTag(part, useShort);
                if (formatted.Length == 0) continue;
                if (sb.Length > 0) sb.Append('+');
                sb.Append(formatted);
            }
            return sb.Length > 0 ? sb.ToString() : "Any";
        }

        /// <summary>
        /// Format a '+'-delimited category key according to the current short-name setting.
        /// </summary>
        public static string FormatCategoryKey(string categoryKey, ConfigService cfg = null)
        {
            return FormatCategoryKey(categoryKey, UseShortNames(cfg));
        }

        /// <summary>Always format a '+'-delimited category key using short names.</summary>
        public static string FormatCategoryKeyShort(string categoryKey)
        {
            return FormatCategoryKey(categoryKey, true);
        }

        private static ITagRule FindRuleCaseInsensitive(string trimmed)
        {
            TagRuleRegistry registry = TagRuleRegistry.Instance;
            if (registry == null) return null;

            ITagRule exact = registry.Find(trimmed);
            if (exact != null) return exact;

            foreach (ITagRule rule in registry.All)
            {
                if (rule != null && string.Equals(rule.Id, trimmed, StringComparison.OrdinalIgnoreCase))
                    return rule;
            }
            return null;
        }

        private static string BuiltInShortName(string trimmed)
        {
            if (string.Equals(trimmed, TagIds.Checkpoint, StringComparison.OrdinalIgnoreCase)) return TagShortNames.Checkpoint;
            if (string.Equals(trimmed, TagIds.NoCheckpoint, StringComparison.OrdinalIgnoreCase)) return TagShortNames.NoCheckpoint;
            if (string.Equals(trimmed, TagIds.Jumpless, StringComparison.OrdinalIgnoreCase)) return TagShortNames.Jumpless;
            if (string.Equals(trimmed, TagIds.Voiceline, StringComparison.OrdinalIgnoreCase)) return TagShortNames.Voiceline;
            if (string.Equals(trimmed, TagIds.Glitchless, StringComparison.OrdinalIgnoreCase)) return TagShortNames.Glitchless;
            if (string.Equals(trimmed, TagIds.NoEC, StringComparison.OrdinalIgnoreCase)) return TagShortNames.NoEC;
            if (string.Equals(trimmed, TagLabels.Coop, StringComparison.OrdinalIgnoreCase)) return TagShortNames.Coop;
            return null;
        }

        private static string BuiltInCanonicalId(string trimmed)
        {
            if (string.Equals(trimmed, TagIds.Checkpoint, StringComparison.OrdinalIgnoreCase)) return TagIds.Checkpoint;
            if (string.Equals(trimmed, TagIds.NoCheckpoint, StringComparison.OrdinalIgnoreCase)) return TagIds.NoCheckpoint;
            if (string.Equals(trimmed, TagIds.Jumpless, StringComparison.OrdinalIgnoreCase)) return TagIds.Jumpless;
            if (string.Equals(trimmed, TagIds.Voiceline, StringComparison.OrdinalIgnoreCase)) return TagIds.Voiceline;
            if (string.Equals(trimmed, TagIds.Glitchless, StringComparison.OrdinalIgnoreCase)) return TagIds.Glitchless;
            if (string.Equals(trimmed, TagIds.NoEC, StringComparison.OrdinalIgnoreCase)) return TagIds.NoEC;
            if (string.Equals(trimmed, TagLabels.Coop, StringComparison.OrdinalIgnoreCase)) return TagLabels.Coop;
            return null;
        }
    }
}
