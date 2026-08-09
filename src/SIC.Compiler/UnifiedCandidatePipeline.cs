using System.Collections.Immutable;
using System.Security.Cryptography;
using SIC.Contracts.Unified;
using SIC.Format;
using SIC.Rendering;
using SIC.Validation;

namespace SIC.Compiler;

public sealed record CandidateDraft(string GeneratorId, string GeneratorVersion, SicScene Scene);
public sealed record FidelityError(byte MaxChannelError, ulong DifferingPixels, ulong SquaredError)
{
    public bool Exact => MaxChannelError == 0 && DifferingPixels == 0 && SquaredError == 0;
}
public sealed record CandidateArtifact(ImmutableArray<byte> Bytes, ImmutableArray<byte> Sha256, string GeneratorId,
                                       string GeneratorVersion, RepresentationFamily Families, FidelityPolicy Fidelity,
                                       FidelityError Error, ulong ValidationWork, ulong ExecutionWork,
                                       ulong PeakMemoryBound)
{
    public int ArtifactBytes => Bytes.Length;
}
public sealed record CandidateRejection(string GeneratorId, string Reason);
public sealed record CandidateEvaluation(CandidateArtifact? Artifact, CandidateRejection? Rejection)
{
    public bool Admissible => Artifact is not null;
}

public static class UnifiedCandidatePipeline
{
    public static CandidateEvaluation Evaluate(CandidateDraft draft, ReadOnlySpan<byte> canonicalRgba)
    {
        try
        {
            byte[] bytes = Sic1Codec.Serialize(draft.Scene);
            var parsed = Sic1Codec.Parse(bytes);
            var validated = Sic1Validator.Validate(parsed, bytes);
            var raster = Sic1Renderer.Render(validated);
            if (raster.Rgba.Length != canonicalRgba.Length)
                return Reject("Fidelity.Dimension");
            var error = Compare(canonicalRgba, raster.Rgba);
            var f = parsed.Fidelity;
            if (!f.SourceSha256.AsSpan().SequenceEqual(SHA256.HashData(canonicalRgba)))
                return Reject("Fidelity.SourceHash");
            bool ok = f.Mode == FidelityMode.Exact ? error.Exact
                                                   : error.MaxChannelError <= f.MaxChannelError &&
                                                         error.DifferingPixels <= f.MaxDifferingPixels &&
                                                         error.SquaredError <= f.MaxSquaredError;
            if (!ok)
                return Reject("Fidelity.DeclarationViolated");
            var families = Families(parsed);
            return new(new(bytes.ToImmutableArray(), SHA256.HashData(bytes).ToImmutableArray(), draft.GeneratorId,
                           draft.GeneratorVersion, families, f, error, validated.ValidationWork,
                           validated.ExecutionWork, validated.PeakMemoryBound),
                       null);
        }
        catch (Exception e) when (e is SicFormatException or Sic1ValidationException or OverflowException)
        {
            return Reject(e.Message);
        }
        CandidateEvaluation Reject(string reason) => new(null, new(draft.GeneratorId, reason));
    }
    private static FidelityError Compare(ReadOnlySpan<byte> a, ReadOnlySpan<byte> b)
    {
        byte max = 0;
        ulong pixels = 0, sum = 0;
        for (int i = 0; i < a.Length; i += 4)
        {
            bool diff = false;
            for (int c = 0; c < 4; c++)
            {
                int d = Math.Abs(a[i + c] - b[i + c]);
                if (d > 0)
                    diff = true;
                max = Math.Max(max, (byte)d);
                sum = checked(sum + (ulong)(d * d));
            }
            if (diff)
                pixels++;
        }
        return new(max, pixels, sum);
    }
    private static RepresentationFamily Families(SicScene s)
    {
        int f = 0;
        if (s.Traditional.Length > 0)
            f |= 1;
        if (s.Expressions.Length > 0)
            f |= 2;
        if (s.Raster.Length > 0)
            f |= 4;
        return (RepresentationFamily)f;
    }
}
