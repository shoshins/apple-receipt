using System.Formats.Asn1;
using System.IO;
using Apple.Receipt.Parser.Services.NodesParser;
using Xunit;

namespace Apple.Receipt.Parser.Tests
{
    public class Asn1DepthTests
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void KeepsContentAtDepthLimitOpaque(bool encapsulated)
        {
            var writer = new AsnWriter(AsnEncodingRules.DER);
            writer.WriteInteger(1);
            var content = writer.Encode();
            for (var i = 0; i < 65; i++)
            {
                writer.Reset();
                if (encapsulated)
                {
                    writer.WriteOctetString(content);
                }
                else
                {
                    using (writer.PushSequence())
                    {
                        writer.WriteEncodedValue(content);
                    }
                }
                content = writer.Encode();
            }

            var parser = new Asn1NodesParser(new Asn1ParserUtilitiesService());
            var root = parser.GetNodeFromBytes(content);
            var node = root;
            for (var i = 0; i < 64; i++)
            {
                node = node.GetChildNode(0);
                Assert.NotNull(node);
            }

            Assert.Equal(0, node.ChildNodeCount);
            using var output = new MemoryStream();
            root.SaveData(output);
            Assert.Equal(content, output.ToArray());
        }
    }
}
