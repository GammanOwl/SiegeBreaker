using NUnit.Framework;
using SiegeBreaker.Data.Editor;

namespace SiegeBreaker.Data.Tests
{
    public class CsvLineReaderTests
    {
        [Test]
        public void Parse_HeaderAndTwoRows_ReturnsThreeRows()
        {
            string csv = "id,hp\nunit_a,100\nunit_b,200";
            var rows = CsvLineReader.Parse(csv);
            Assert.AreEqual(3, rows.Count);
            CollectionAssert.AreEqual(new[] { "id", "hp" }, rows[0]);
            CollectionAssert.AreEqual(new[] { "unit_a", "100" }, rows[1]);
            CollectionAssert.AreEqual(new[] { "unit_b", "200" }, rows[2]);
        }

        [Test]
        public void Parse_TrailingNewlineOrWhitespace_Ignored()
        {
            string csv = "id,hp\nunit_a,100\n\n   \n";
            var rows = CsvLineReader.Parse(csv);
            Assert.AreEqual(2, rows.Count);
        }

        [Test]
        public void Parse_TrimsWhitespaceInCells()
        {
            string csv = "id, hp \n unit_a , 100 ";
            var rows = CsvLineReader.Parse(csv);
            CollectionAssert.AreEqual(new[] { "id", "hp" }, rows[0]);
            CollectionAssert.AreEqual(new[] { "unit_a", "100" }, rows[1]);
        }

        [Test]
        public void Parse_HandlesCrLfLineEndings()
        {
            string csv = "id,hp\r\nunit_a,100\r\nunit_b,200\r\n";
            var rows = CsvLineReader.Parse(csv);
            Assert.AreEqual(3, rows.Count);
        }
    }
}
