using System.Collections.Immutable;
using System.Security.Cryptography;
using SIC.Contracts.Unified;

namespace SIC.Validation;

public sealed record Sic1Diagnostic(string Code, string Message, int Record=-1);
public sealed record ValidatedArtifact(SicScene Scene, ImmutableArray<byte> Sha256, ulong ValidationWork, ulong ExecutionWork, ulong PeakMemoryBound);

public static class Sic1Validator
{
    public static ValidatedArtifact Validate(SicScene s, ReadOnlySpan<byte> artifactBytes)
    {
        if(s.Width is 0 or >65535||s.Height is 0 or >65535||(ulong)s.Width*s.Height>Sic1Limits.MaxPixels) Fail("Semantic.Canvas");
        if(s.Applications.Length is 0 || s.Applications.Length>Sic1Limits.MaxApplications) Fail("Budget.Applications");
        ulong nodes=0,work=0; for(int ei=0;ei<s.Expressions.Length;ei++){
            var e=s.Expressions[ei];nodes+=(uint)e.Nodes.Length;if(e.Nodes.Length==0||e.RootNode>=e.Nodes.Length)Fail("Semantic.Root");var depth=new int[e.Nodes.Length];var reachable=new bool[e.Nodes.Length];
            for(int i=0;i<e.Nodes.Length;i++){var n=e.Nodes[i];int d=1;foreach(uint input in n.Inputs){if(input>=(uint)i)Fail("Semantic.Cycle");d=Math.Max(d,checked(depth[input]+1));}depth[i]=d;if(d>Sic1Limits.MaxDepth)Fail("Budget.Depth");work+=Cost(n.Operation);}
            var stack=new Stack<uint>();stack.Push(e.RootNode);while(stack.Count>0){uint i=stack.Pop();if(reachable[i])continue;reachable[i]=true;foreach(uint x in e.Nodes[(int)i].Inputs)stack.Push(x);}if(reachable.Any(x=>!x))Fail("Semantic.NonCanonical.Unreachable");if(e.Nodes[(int)e.RootNode].OutputType!=e.OutputType)Fail("Semantic.Type");
        }
        if(nodes>Sic1Limits.MaxNodes)Fail("Budget.Nodes");
        for(int i=0;i<s.Applications.Length;i++){var a=s.Applications[i];if(a.Bounds.Width.Raw<=0||a.Bounds.Height.Raw<=0)Fail("Semantic.Bounds");if(a.Transform.M11.Raw*a.Transform.M22.Raw==a.Transform.M12.Raw*a.Transform.M21.Raw)Fail("Semantic.Transform");if(a.ClipApplication is uint c&&c>=i)Fail("Semantic.Reference.Clip");Check(a.Geometry,SicValueType.Geometry,s,i);Check(a.Paint,SicValueType.Color,s,i);Check(a.Alpha,SicValueType.Alpha,s,i,true);Check(a.Mask,SicValueType.Mask,s,i,true);}
        ulong imageWork=checked((ulong)s.Width*s.Height*4*(work+4*(ulong)s.Applications.Length));if(imageWork>Sic1Limits.MaxWork)Fail("Budget.ImageWork");ulong memory=checked((ulong)s.Width*s.Height*8+(ulong)s.Raster.Sum(x=>x.Data.Length));if(memory>1UL<<30)Fail("Budget.Memory");
        if(s.Fidelity.SourceSha256.Length!=32)Fail("Semantic.FidelityHash");if(s.Fidelity.Mode==FidelityMode.Exact&&(s.Fidelity.MaxChannelError!=0||s.Fidelity.MaxDifferingPixels!=0||s.Fidelity.MaxSquaredError!=0))Fail("Semantic.FidelityExact");
        return new(s,SHA256.HashData(artifactBytes).ToImmutableArray(),nodes+s.Applications.Length, imageWork,memory);
    }
    private static void Check(Source x,SicValueType expected,SicScene s,int record,bool optional=false){if(x.Kind==SourceKind.None){if(!optional)Fail("Semantic.Source.Required");return;}if(x.Type!=expected)Fail("Semantic.Source.Type");int count=x.Kind switch{SourceKind.Traditional=>s.Traditional.Length,SourceKind.Expression=>s.Expressions.Length,SourceKind.Raster=>s.Raster.Length,SourceKind.Literal=>int.MaxValue,_=>0};if(x.Kind!=SourceKind.Literal&&x.Index>=count)Fail("Semantic.Source.Reference");if(x.Kind==SourceKind.Expression&&s.Expressions[(int)x.Index].OutputType!=expected)Fail("Semantic.Source.Output");}
    private static uint Cost(SicOperation op)=>op is SicOperation.Length or SicOperation.EllipseSdf?8u:op is SicOperation.Solid or SicOperation.Mix?2u:1u;
    private static void Fail(string code)=>throw new Sic1ValidationException(code);
}
public sealed class Sic1ValidationException(string code):Exception(code){public string Code{get;}=code;}
