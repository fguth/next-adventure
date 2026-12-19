using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace FieldUi
{
    // Only explicit checkmarks are saved. No account data goes into Blish settings.
    internal sealed class FieldLog
    {
        private readonly HashSet<string> _ids = new HashSet<string>(StringComparer.Ordinal);
        private DateTime _date;

        public FieldLog(string saved, DateTimeOffset now)
        {
            _date = now.UtcDateTime.Date;
            var parts = (saved ?? "").Split('|');
            if (parts[0] == Stamp) _ids.UnionWith(parts.Skip(1).Where(s => s.Length > 0));
        }

        private string Stamp => _date.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

        public bool ResetIfNeeded(DateTimeOffset now)
        {
            var today = now.UtcDateTime.Date;
            if (_date == today) return false;
            _date = today;
            _ids.Clear();
            return true;
        }

        public bool Contains(string id) => _ids.Contains(id);
        public void Toggle(string id)
        {
            if (!_ids.Remove(id)) _ids.Add(id);
        }

        public override string ToString() => Stamp + "|" + string.Join("|", _ids.OrderBy(id => id, StringComparer.Ordinal));
    }
}
