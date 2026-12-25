using System.IO;
using Apple.Receipt.Parser.Asn1;
using Xunit;

namespace Apple.Receipt.Parser.Tests
{
    public class Asn1RecalculationTests
    {
        [Fact]
        public void DefersRecalculationUntilTheTreeIsLoaded()
        {
            using var input = new MemoryStream(new byte[] { 0x30, 5, 0x30, 3, 2, 1, 1 });
            var root = new Asn1Node { RequireRecalculatePar = false };
            Assert.True(root.InternalLoadData(input));
            var child = root.GetChildNode(0);
            var leaf = child.GetChildNode(0);
            Assert.False(child.RequireRecalculatePar);
            Assert.False(leaf.RequireRecalculatePar);

            root.RequireRecalculatePar = true;
            root.RecalculateTreePar();
            leaf.SetData(new byte[] { 1, 0 });

            using var output = new MemoryStream();
            root.SaveData(output);
            Assert.Equal(new byte[] { 0x30, 6, 0x30, 4, 2, 2, 1, 0 }, output.ToArray());
        }
    }
}
