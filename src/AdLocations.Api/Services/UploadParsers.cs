using System.Text;
using AdLocations.Api.Models;

namespace AdLocations.Api.Services
{
    public static class UploadParsers
    {
        // Line format: "Site Name: /loc1,/loc2,/loc3"
        public static async Task<(List<AdSite> valid, List<string> errors, int total)> FromPlainTextAsync(Stream stream)
        {
            var valid  = new List<AdSite>();
            var errors = new List<string>();
            int total  = 0;

            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            string? line;
            int row = 1;

            while ((line = await reader.ReadLineAsync()) != null)
            {
                total++;
                line = line.Trim();
                if (string.IsNullOrWhiteSpace(line)) { row++; continue; }

                int colon = line.IndexOf(':');
                if (colon <= 0 || colon == line.Length - 1)
                {
                    errors.Add($"Row {row}: expected 'Name: /loc1,/loc2'");
                    row++; continue;
                }

                var name     = line[..colon].Trim();
                var locsPart = line[(colon + 1)..].Trim();

                if (string.IsNullOrWhiteSpace(name))     { errors.Add($"Row {row}: empty name");       row++; continue; }
                if (string.IsNullOrWhiteSpace(locsPart)) { errors.Add($"Row {row}: empty locations");  row++; continue; }

                var locs = locsPart.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var distinct = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var raw in locs)
                {
                    var loc = raw.Trim();
                    if (!loc.StartsWith('/')) loc = "/" + loc;
                    if (loc.Length > 1 && loc.EndsWith('/')) loc = loc.TrimEnd('/');
                    distinct.Add(loc);
                }

                if (distinct.Count == 0) { errors.Add($"Row {row}: no valid locations"); row++; continue; }

                foreach (var loc in distinct)
                    valid.Add(new AdSite { Id = name, Name = name, Location = loc });

                row++;
            }

            try { stream.Position = 0; } catch { /* ignore */ }
            return (valid, errors, total);
        }
    }
}