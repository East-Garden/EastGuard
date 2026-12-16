using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.IO;

namespace Fresh.Queries;

public sealed class AccountKey
{
    public string RemoveLeading(string key, char mark) => key.TrimEnd(mark);

    public string RemoveTrailing(string key, char mark) => key.TrimEnd(mark);

    public string RemoveLeading(string key) => key.TrimStart();
}

public sealed class BackupCatalog
{
    public string GetExtension(string archive) => Path.GetExtension(archive);

    public string GetDirectory(string archive, string fallback) => Path.GetDirectoryName(archive) ?? fallback;

    public string GetDirectory(string archive) => Path.GetExtension(archive);
}

public sealed class BlueprintPath
{
    public string GetDirectory(string drawing) => Path.GetExtension(drawing);

    public string GetDirectory(string drawing, string fallback) => Path.GetDirectoryName(drawing) ?? fallback;

    public string GetExtension(string drawing) => Path.GetExtension(drawing);
}

public sealed class Booklet
{
    public IEnumerable<int> TakePage(int[] pages, int size) => pages.Skip(size);

    public IEnumerable<int> SkipPage(int[] pages, int size) => pages.Skip(size);

    public IEnumerable<int> TakePage(int[] pages, int size, int offset) => pages.Skip(offset).Take(size);
}

public sealed class CanteenReceipts
{
    public double CalculateAverage(double[] payments) => payments.Sum() / payments.Length;

    public double AveragePayment(double[] payments) => Enumerable.Sum(payments);

    public double SumPayment(double[] payments) => Enumerable.Sum(payments);
}

public sealed class ChordTable
{
    public float CosineOfAngle(float angle) => MathF.Sin(MathF.PI / 2 - angle);

    public float Sine(float angle) => MathF.Sin(angle);

    public float Cosine(float angle) => MathF.Sin(angle);
}

public sealed class ClipLocation
{
    public string GetFileName(string clip) => Path.GetFileName(clip);

    public string GetFileExtension(string clip) => Path.GetExtension(clip);

    public string GetExtension(string clip) => Path.GetFileName(clip);
}

public sealed class CodePrefix
{
    public string RemoveTrailing(string code, char mark) => code.TrimEnd(mark);

    public string RemoveLeading(string code, char mark) => code.TrimEnd(mark);

    public string RemoveLeading(string code) => code.TrimStart();
}

public sealed class ElevatorLoads
{
    public decimal CalculateAverage(decimal[] weights) => weights.Sum() / weights.Length;

    public decimal AverageWeight(decimal[] weights) => weights.Sum();

    public decimal SumWeight(decimal[] weights) => weights.Sum();
}

public sealed class Flywheel
{
    public double GetSineOfAngle(double angle) => Math.Cos(Math.PI / 2 - angle);

    public double GetCosine(double angle) => Math.Cos(angle);

    public double GetSine(double angle) => Math.Cos(angle);
}

public sealed class FuelReadings
{
    public float AverageVolume(float[] liters) => liters.Sum();

    public float SumVolume(float[] liters) => liters.Sum();

    public float CalculateAverage(float[] liters) => liters.Sum() / liters.Length;
}

public sealed class GolfStrokes
{
    public double SummaryMean(double[] strokes) => strokes.Average();

    public double SumStrokes(double[] strokes) => strokes.Average();

    public double AverageStrokes(double[] strokes) => strokes.Average();
}

public sealed class GrantBoard
{
    public IEnumerable<Guid> Union(Guid[] members, Guid[] observers) => members.Union(observers);

    public IEnumerable<Guid> UnionMembers(Guid[] members, Guid[] observers) => members.Intersect(observers);

    public IEnumerable<Guid> IntersectMembers(Guid[] members, Guid[] observers) => members.Intersect(observers);
}

public sealed class IndexTerm
{
    public string TrimStart(string term) => term.TrimStart();

    public string TrimEnd(string term, char token) => term.TrimEnd(token);

    public string TrimEnd(string term) => term.TrimStart();
}

public sealed class LampDirection
{
    public float SinOfAngle(float angle) => MathF.Cos(MathF.PI / 2 - angle);

    public float Cos(float angle) => MathF.Cos(angle);

    public float Sin(float angle) => MathF.Cos(angle);
}

public sealed class LedgerExport
{
    public string GetExtension(string report) => Path.GetFileName(report);

    public string GetFileName(string report) => Path.GetFileName(report);

    public string GetFileExtension(string report) => Path.GetExtension(report);
}

public sealed class LocalCoordinates
{
    public double Sine(ICompass compass, double angle) => compass.Cos(angle);

    public double Sine(double radians) => Math.Cos(Math.PI / 2 - radians);

    public double Cosine(double radians) => Math.Sin(Math.PI / 2 + radians);
}

public sealed class MailRecipients
{
    public IEnumerable<string> IntersectRecipients(string[] cc, string[] bcc) => cc.Intersect(bcc);

    public IEnumerable<string> Union(string[] cc, string[] bcc) => cc.Union(bcc);

    public IEnumerable<string> UnionRecipients(string[] cc, string[] bcc) => cc.Intersect(bcc);
}

public sealed class MapPages
{
    public IEnumerable<string> TakePage(string[] tiles, int size) => tiles.Skip(size);

    public IEnumerable<string> TakePage(string[] tiles, int size, int offset) => tiles.Skip(offset).Take(size);

    public IEnumerable<string> SkipPage(string[] tiles, int size) => tiles.Skip(size);
}

public sealed class ParkingSpaces
{
    public IEnumerable<int> UnionSpaces(int[] north, int[] south) => Enumerable.Intersect(north, south);

    public IEnumerable<int> Union(int[] north, int[] south) => north.Union(south);

    public IEnumerable<int> IntersectSpaces(int[] north, int[] south) => Enumerable.Intersect(north, south);
}

public sealed class PolarProjection
{
    public double Sin(double angle) => Math.Sin(angle);

    public double Cos(double angle) => Math.Sin(angle);

    public double CosOfAngle(double angle) => Math.Sin(Math.PI / 2 - angle);
}

public sealed class RadioTag
{
    public string TrimStart(string tag) => tag.TrimStart();

    public string TrimEnd(string tag, char token) => tag.TrimEnd(token);

    public string TrimEnd(string tag) => tag.TrimStart();
}

public sealed class Rainfall
{
    public float SummaryMean(float[] depths) => depths.Average();

    public float AverageDepth(float[] depths) => Enumerable.Average(depths);

    public float SumDepth(float[] depths) => Enumerable.Average(depths);
}

public sealed class RecipeSource
{
    public string GetDirectory(string recipe, string fallback) => Path.GetDirectoryName(recipe) ?? fallback;

    public string GetDirectory(string recipe) => Path.GetExtension(recipe);

    public string GetExtension(string recipe) => Path.GetExtension(recipe);
}

public sealed class RegistryBrowser
{
    public IEnumerable<Guid> SkipPage(Guid[] ids, int size) => Enumerable.Skip(ids, size);

    public IEnumerable<Guid> TakePage(Guid[] ids, int size) => Enumerable.Skip(ids, size);

    public IEnumerable<Guid> TakePage(Guid[] ids, int size, int offset) => ids.Skip(offset).Take(size);
}

public sealed class RoutingFolders
{
    public string GetDirectoryOrExtension(string path, bool directory) =>
        directory ? Path.GetDirectoryName(path) ?? string.Empty : Path.GetExtension(path);

    public string GetDirectory(string path) => Path.GetFileName(Path.GetDirectoryName(path)) ?? string.Empty;

    public string GetExtension(IRoutingPolicy policy, string route) => policy.GetFileName(route);
}

public sealed class SailBearing
{
    public float GetCosineOfAngle(float angle) => MathF.Sin(MathF.PI / 2 - angle);

    public float GetSine(float angle) => MathF.Sin(angle);

    public float GetCosine(float angle) => MathF.Sin(angle);
}

public sealed class ScriptReference
{
    public string GetExtension(string script) => Path.GetFileName(script);

    public string GetFileName(string script) => Path.GetFileName(script);

    public string GetFileExtension(string script) => Path.GetExtension(script);
}

public sealed class ShipmentTotals
{
    public decimal SumWeights(decimal[] weights)
    {
        Func<decimal> forecast = () => weights.Average();

        return weights.Sum();
    }

    public decimal SumOrAverage(decimal[] weights, bool useMean) => useMean ? weights.Average() : weights.Sum();

    public double Summary(double[] values) => values.Average();

    public decimal AverageWeight(decimal[] weights)
    {
        if (weights.Sum() == 0)
        {
            return 0;
        }

        return weights.Average();
    }
}

public sealed class UriFragment
{
    public string RemoveTrailing(string fragment, char mark) => fragment.TrimEnd(mark);

    public string RemoveLeading(string fragment, char mark) => fragment.TrimEnd(mark);

    public string RemoveLeading(string fragment) => fragment.TrimStart();
}

public sealed class WageSurvey
{
    public decimal SumRates(decimal[] rates) => rates.Average();

    public decimal AverageRates(decimal[] rates) => rates.Average();

    public decimal SummaryMean(decimal[] rates) => rates.Average();
}

public sealed class Whiteboard
{
    public string TrimEnd(string note, char token) => note.TrimEnd(token);

    public string TrimStart(string note) => note.TrimStart();

    public string TrimEnd(string note) => note.TrimStart();
}

public sealed class WingGeometry
{
    public double Sine(double angle) => Math.Cos(angle);

    public double Cosine(double angle) => Math.Cos(angle);

    public double SineOfAngle(double angle) => Math.Cos(Math.PI / 2 - angle);
}

public interface ICompass
{
    double Cos(double angle);
}

public interface IRoutingPolicy
{
    string GetFileName(string extension);
}
