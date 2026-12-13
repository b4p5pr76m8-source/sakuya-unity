#nullable enable
#if !UNITY_5_3_OR_NEWER
using System.IO;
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
        }
    }
}
#endif
