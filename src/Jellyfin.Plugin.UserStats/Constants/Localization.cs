using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;

namespace Jellyfin.Plugin.UserStats.Constants;

public static class Localization
{
    public const string DEFAULT_LANG = "en";


    private static readonly ConcurrentDictionary<string, IReadOnlyDictionary<string, string>> Cache =
        new(StringComparer.OrdinalIgnoreCase);

    public static CultureInfo ResolveCulture(string? lang)
    {
        if (string.IsNullOrWhiteSpace(lang))
        {
            return CultureInfo.GetCultureInfo(DEFAULT_LANG);
        }

        try
        {
            return CultureInfo.GetCultureInfo(lang.Trim());
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.GetCultureInfo(DEFAULT_LANG);
        }
    }

    public static string Get(string key, CultureInfo culture)
    {
        var dict = LoadDictionary(culture);
        if (dict.TryGetValue(key, out var value))
        {
            return value;
        }

        var fallback = LoadDictionary(CultureInfo.GetCultureInfo(DEFAULT_LANG));
        return fallback.TryGetValue(key, out var enValue) ? enValue : key;
    }

    public static string Format(string key, CultureInfo culture, params object[] args) =>
        string.Format(culture, Get(key, culture), args);

    public static string FormatHm(double seconds, CultureInfo culture)
    {
        var totalMin = (int)Math.Round(seconds / 60.0);
        var (h, m) = (totalMin / 60, totalMin % 60);
        return h > 0
            ? Format("DurationHm", culture, h, m)
            : Format("DurationM", culture, m);
    }

    public static string Plural(int n, CultureInfo culture, string keyPrefix)
    {
        n = Math.Abs(n);
        var suffix = (n % 10, n % 100) switch
        {
            (1, not 11) => "One",
            ( >= 2 and <= 4, < 10 or >= 20) => "Few",
            _ => "Many",
        };

        return Get($"{keyPrefix}_{suffix}", culture);
    }

    private static IReadOnlyDictionary<string, string> LoadDictionary(CultureInfo culture)
    {
        var code = string.IsNullOrWhiteSpace(culture.TwoLetterISOLanguageName)
            ? DEFAULT_LANG
            : culture.TwoLetterISOLanguageName.ToLowerInvariant();

        return Cache.GetOrAdd(code, static lang =>
        {
            var assembly = typeof(Plugin).Assembly;
            var prefix = $"{typeof(Plugin).Namespace}.Web.translations.";
            string[] candidates = [$"{prefix}{lang}.json", $"{prefix}{DEFAULT_LANG}.json"];

            foreach (var name in candidates)
            {
                using var stream = assembly.GetManifestResourceStream(name);
                if (stream is null)
                {
                    continue;
                }

                return JsonSerializer.Deserialize<Dictionary<string, string>>(stream)
                    ?? new Dictionary<string, string>(StringComparer.Ordinal);
            }

            return new Dictionary<string, string>(StringComparer.Ordinal);
        });
    }
}
