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
        /// as full canonical tag IDs or 2-letter abbreviations (controlled by
        /// <see cref="SettingsModel.UseShortTagNames"/>), or a fallback when
        /// none are enabled. Public so the HUD can reuse it for its "current
        /// rule tags" line.
        /// </summary>
        public static string CategoryName(ConfigService cfg)
            => CategoryName(cfg, cfg != null && cfg.EnabledTags != null ? cfg.EnabledTags.Tags : null);

        /// <summary>
        /// Format an explicit list of tag IDs as full canonical tag IDs or
        /// 2-letter abbreviations (controlled by
        /// <see cref="SettingsModel.UseShortTagNames"/>) joined by <c>", "</c>,
        /// or the localized no-tags fallback when null or empty.
        /// </summary>
        public static string CategoryName(ConfigService cfg, IList<string> tagIds)
        {
            string noTags = cfg != null ? cfg.Localization.Get("TEMPLATE_NO_TAGS") : "(no tags)";
            return TagDisplay.FormatTags(tagIds, cfg, ", ", noTags);
        }
    }
}
