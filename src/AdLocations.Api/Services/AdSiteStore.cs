using System.Collections.Immutable;
using AdLocations.Api.Models;

namespace AdLocations.Api.Services
{
    // Fast reads, rare writes. Index: location -> list of sites active in that location
    public sealed class AdSiteStore
    {
        private ImmutableDictionary<string, ImmutableArray<AdSite>> _index =
            ImmutableDictionary.Create<string, ImmutableArray<AdSite>>(StringComparer.OrdinalIgnoreCase);

        public void ReplaceAll(IEnumerable<AdSite> items)
        {
            var map = new Dictionary<string, List<AdSite>>(StringComparer.OrdinalIgnoreCase);

            foreach (var it in items)
            {
                var loc = NormalizePath(it.Location);
                if (!map.TryGetValue(loc, out var list))
                {
                    list = new List<AdSite>();
                    map[loc] = list;
                }
                list.Add(new AdSite { Id = it.Id, Name = it.Name, Location = loc });
            }

            var newIndex = map.ToImmutableDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value.ToImmutableArray(),
                StringComparer.OrdinalIgnoreCase);

            System.Threading.Volatile.Write(ref _index, newIndex); // publish atomically
        }

        // Hierarchical prefix search: /ru/svrd/revda -> [/ru, /ru/svrd, /ru/svrd/revda]
        public IReadOnlyList<AdSite> GetByLocationHierarchical(string location)
        {
            if (string.IsNullOrWhiteSpace(location)) return Array.Empty<AdSite>();

            var idx = System.Threading.Volatile.Read(ref _index);
            var result = new Dictionary<string, AdSite>(StringComparer.OrdinalIgnoreCase);

            foreach (var pref in Prefixes(NormalizePath(location)))
            {
                if (idx.TryGetValue(pref, out var list))
                {
                    foreach (var s in list)
                        if (!result.ContainsKey(s.Id)) result[s.Id] = s; // dedup by Id (name)
                }
            }

            return result.Values.ToList();
        }

        public static string NormalizePath(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "/";
            s = s.Trim();
            if (!s.StartsWith('/')) s = "/" + s;
            if (s.Length > 1 && s.EndsWith('/')) s = s.TrimEnd('/');
            return s;
        }

        public static IEnumerable<string> Prefixes(string path)
        {
            path = NormalizePath(path);
            if (path == "/") { yield return "/"; yield break; }

            int pos = 1;
            while (true)
            {
                int next = path.IndexOf('/', pos);
                if (next == -1) break;
                yield return path.Substring(0, next);
                pos = next + 1;
            }
            yield return path; // full path
        }
    }
}