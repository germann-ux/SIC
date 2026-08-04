using SIC.Contracts.Models;
using SIC.Rendering;

namespace SIC.Functional.Benchmarking;

public sealed record FunctionalCorpusCase(string Id, string Category, int Seed, SicImage Image);

public static class FunctionalCorpus
{
    public static IReadOnlyList<FunctionalCorpusCase> Create(int size = 32, int seed = 1729)
    {
        if (size < 8) throw new ArgumentOutOfRangeException(nameof(size));
        return [
            Case("A", "line", size, seed, (x,y) => x < size / 2),
            Case("B", "quadratic", size, seed, (x,y) => Sq((x+.5f-size/2f)/(size/3f))+Sq((y+.5f-size/2f)/(size/5f)) <= 1),
            Case("C", "circle", size, seed, (x,y) => Sq(x+.5f-size/2f)+Sq(y+.5f-size/2f) <= Sq(size/4f)),
            Case("D", "perforated", size, seed, (x,y) => Ring(x,y,size)),
            Case("E", "closed-contour", size, seed, (x,y) => x>size/4 && x<size*3/4 && y>size/4 && y<size*3/4),
            Gradient("F", size, seed), Texture("G", size, seed), Noise("H", "irregular", size, seed),
            Noise("I", "photograph-proxy", size, seed+1), Noise("J", "adversarial-dag-proxy", size, seed+2)];
    }

    public static IReadOnlyList<FunctionalCorpusCase> CreateBlind(int size = 32, int seed = 7919)
    {
        if (size < 8) throw new ArgumentOutOfRangeException(nameof(size));
        var photograph = new SicImage((uint)size, (uint)size);
        var random = new Random(seed);
        byte value = 127;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                value = (byte)Math.Clamp(value + random.Next(-16, 17), 0, 255);
                photograph.BlendPixel(x, y, new(value, (byte)(255 - value), (byte)((x * 13 + y * 7) & 255), 255));
            }
        var uiText = new SicImage((uint)size, (uint)size);
        var ink = new SicColor(20, 20, 20, 255);
        for (int glyph = 0; glyph < 4; glyph++)
        {
            int left = 2 + glyph * Math.Max(2, size / 5);
            for (int y = size / 4; y < size * 3 / 4; y++)
                for (int x = left; x < Math.Min(size, left + 2); x++) uiText.BlendPixel(x, y, ink);
        }
        return [
            new("P", "blind-photograph-proxy", seed, photograph),
            Texture("T", size, seed + 1),
            new("U", "blind-ui-text-proxy", seed + 2, uiText),
            Noise("N", "blind-noise", size, seed + 3),
            Case("X", "blind-adversarial", size, seed + 4, (x, y) => ((x * 31 + y * 17) & 7) < 3)
        ];
    }

    private static FunctionalCorpusCase Case(string id, string category, int size, int seed, Func<int, int, bool> contains)
    {
        var image = new SicImage((uint)size, (uint)size); var color = new SicColor(30, 100, 200, 255);
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) if (contains(x, y)) image.BlendPixel(x, y, color);
        return new(id, category, seed, image);
    }
    private static FunctionalCorpusCase Gradient(string id, int size, int seed) { var i = new SicImage((uint)size, (uint)size); for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) i.BlendPixel(x, y, new((byte)(255 * x / (size - 1)), 0, 0, 255)); return new(id, "unsupported-gradient", seed, i); }
    private static FunctionalCorpusCase Texture(string id, int size, int seed) => Case(id, "texture", size, seed, (x, y) => (x + y) % 2 == 0);
    private static FunctionalCorpusCase Noise(string id, string category, int size, int seed) { var random = new Random(seed); return Case(id, category, size, seed, (_, _) => random.Next(2) == 0); }
    private static bool Ring(int x, int y, int size) { float d = Sq(x + .5f - size / 2f) + Sq(y + .5f - size / 2f); return d <= Sq(size / 3f) && d >= Sq(size / 6f); }
    private static float Sq(float value) => value * value;
}
