namespace Perfume.Application.Catalog;

/// <summary>Orders "img2" before "img10" so numbered 360° frames keep their sequence.</summary>
public sealed class NaturalStringComparer : IComparer<string>
{
    public static readonly NaturalStringComparer Instance = new();

    public int Compare(string? x, string? y)
    {
        x ??= string.Empty;
        y ??= string.Empty;

        int i = 0, j = 0;
        while (i < x.Length && j < y.Length)
        {
            if (char.IsDigit(x[i]) && char.IsDigit(y[j]))
            {
                var startX = i;
                var startY = j;
                while (i < x.Length && char.IsDigit(x[i])) i++;
                while (j < y.Length && char.IsDigit(y[j])) j++;

                var a = x[startX..i].TrimStart('0');
                var b = y[startY..j].TrimStart('0');

                if (a.Length != b.Length) return a.Length.CompareTo(b.Length);

                var numeric = string.CompareOrdinal(a, b);
                if (numeric != 0) return numeric;
            }
            else
            {
                var c = char.ToUpperInvariant(x[i]).CompareTo(char.ToUpperInvariant(y[j]));
                if (c != 0) return c;
                i++;
                j++;
            }
        }

        return (x.Length - i).CompareTo(y.Length - j);
    }
}
