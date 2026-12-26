using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace HSRTimer
{
    /// <summary>
    /// Resolves template variables in custom-text content (R2.4.2): {date},
    /// {time}, {version}, {collection}, {category}, {gametime}, {realtime}.
    /// Unknown tokens are left intact. Date/time use the current culture;
    /// collection/category come from the live config and (for collection) the
    /// optional LC integration unless an override tag list is supplied.
    /// </summary>
    public static class TemplateVars
    {
        public static string Resolve(string text, double gameTime, double realTime = 0d)
            => Resolve(text, gameTime, (double?)realTime, null);

        public static string Resolve(string text, double gameTime, double? realTime, IList<string> enabledTagsOverride)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0)
                return text;

            var sb = new StringBuilder(text.Length + 16);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c != '{')
                {
                    sb.Append(c);
                    continue;
                }
                int close = text.IndexOf('}', i + 1);
                if (close < 0)
                {
                    sb.Append(c);
                    continue;
                }
                string token = text.Substring(i + 1, close - i - 1);
                sb.Append(ResolveToken(token, gameTime, realTime, enabledTagsOverride));
                i = close;
            }
            return sb.ToString();
        }

        private static string ResolveToken(string token, double gameTime, double? realTime, IList<string> enabledTagsOverride)
        {
            var cfg = ConfigService.Instance;
            switch (token)
            {
                case "date":
                    return System.DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                case "time":
                    return System.DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
                case "version":
                    return PluginInfo.PLUGIN_VERSION;
                case "gametime":
                    return TimeFormatter.Format(gameTime);
                case "realtime":
                    // Real Time stays wall-clock and millisecond-formatted even
                    // under "Force frame timing" (R1.12.4).
                    return TimeFormatter.Format(realTime, frames: false);
                case "collection":
                    return CollectionName(cfg);
                case "category":
                    return enabledTagsOverride != null
                        ? CategoryName(cfg, enabledTagsOverride)
                        : CategoryName(cfg);
                default:
                    return "{" + token + "}";
            }
        }

        private static string CollectionName(ConfigService cfg)
        {
            string name = LcIntegration.Instance != null ? LcIntegration.Instance.CollectionName : null;
            if (!string.IsNullOrEmpty(name)) return name;
            if (cfg != null) return cfg.Localization.Get("TEMPLATE_NO_COLLECTION");
            return "(no collection)";
        }

        /// <summary>
        /// There are no category presets; {category} renders the enabled tags
        /// (localized), or a fallback when none are enabled. Public so the HUD
        /// can reuse it for its "current rule tags" line. Rule tags resolve
        /// their display name through their registered <see cref="ITagRule"/>;
        /// label tags (see <see cref="TagLabels"/>, R3.10) resolve it through
        /// their own display-name key.
        /// </summary>
        public static string CategoryName(ConfigService cfg)
            => CategoryName(cfg, cfg != null && cfg.EnabledTags != null ? cfg.EnabledTags.Tags : null);

        /// <summary>
        /// Format an explicit list of tag IDs as localized display names joined
        /// by <c>", "</c>, or the localized no-tags fallback when null or empty.
        /// </summary>
        public static string CategoryName(ConfigService cfg, IList<string> tagIds)
        {
            if (tagIds == null || tagIds.Count == 0)
                return cfg != null ? cfg.Localization.Get("TEMPLATE_NO_TAGS") : "(no tags)";
            var sb = new StringBuilder();
            for (int i = 0; i < tagIds.Count; i++)
            {
                string rawTagId = tagIds[i];
                if (string.IsNullOrEmpty(rawTagId))
                    continue;
                string tagId = rawTagId.Trim();
                if (tagId.Length == 0)
                    continue;
                var rule = TagRuleRegistry.Instance != null ? TagRuleRegistry.Instance.Find(tagId) : null;
                string displayKey = rule != null
                    ? rule.DisplayNameKey
                    : TagLabels.DisplayNameKey(tagId);
                string label = !string.IsNullOrEmpty(displayKey) && cfg != null
                    ? cfg.Localization.Get(displayKey)
                    : tagId;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(label);
            }
            if (sb.Length == 0)
                return cfg != null ? cfg.Localization.Get("TEMPLATE_NO_TAGS") : "(no tags)";
            return sb.ToString();
        }
    }
}
