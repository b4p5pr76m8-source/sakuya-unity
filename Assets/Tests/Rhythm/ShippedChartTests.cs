#nullable enable
#if !UNITY_5_3_OR_NEWER
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    // JsonUtility is used by the Editor menu. .NET checks the same field-based data offline.
    [TestFixture]
    public class ShippedChartTests
    {
        [Test]
        public void Sakuya_theme_chart_has_no_validation_errors()
        {
            var root = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (root != null && !File.Exists(Path.Combine(root.FullName,"Assets/Rhythm/Charts/sakuya-theme.json"))) root = root.Parent;
            Assert.That(root, Is.Not.Null);
            string json = File.ReadAllText(Path.Combine(root!.FullName,"Assets/Rhythm/Charts/sakuya-theme.json"));
            var chart = JsonSerializer.Deserialize<ChartData>(json,new JsonSerializerOptions { IncludeFields = true });
            Assert.That(ChartValidator.Validate(chart!), Is.Empty);
            var normals = chart!.events.Where(e => e.kind != "bonus").ToArray();
            Assert.That(normals.Length, Is.InRange(200, 220));
            Assert.That(normals.Count(e => e.beat <= 140), Is.GreaterThanOrEqualTo(30));
            Assert.That(normals.Where(e => e.kind == "cirno").Select(e => e.beat),
                Is.EqualTo(new[] { 60.0, 124.0, 204.0, 268.0 }));
            Assert.That(chart.fevers.Select(f => f.beat), Is.EqualTo(new[] { 144.0, 384.0 }));
            foreach (var fever in chart.fevers)
                Assert.That(chart.events.Count(e => e.kind == "bonus" && e.beat >= fever.beat && e.beat < fever.beat + 9), Is.EqualTo(10));
            int run = 1;
            for (int i = 1; i < normals.Length; i++)
            {
                double gap = normals[i].beat - normals[i - 1].beat;
                run = gap == 0.5 ? run + 1 : 1;
                Assert.That(run, Is.LessThanOrEqualTo(normals[i].beat < 288 ? 1 : 2));
            }
        }
    }
}
#endif
