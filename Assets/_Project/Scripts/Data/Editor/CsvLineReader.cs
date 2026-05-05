using System.Collections.Generic;

namespace SiegeBreaker.Data.Editor
{
    public static class CsvLineReader
    {
        public static List<string[]> Parse(string csv)
        {
            var result = new List<string[]>();
            if (string.IsNullOrEmpty(csv)) return result;

            string[] lines = csv.Split('\n');
            foreach (string raw in lines)
            {
                string line = raw.TrimEnd('\r');
                if (string.IsNullOrWhiteSpace(line)) continue;

                string[] cells = line.Split(',');
                for (int i = 0; i < cells.Length; i++)
                    cells[i] = cells[i].Trim();
                result.Add(cells);
            }
            return result;
        }
    }
}
