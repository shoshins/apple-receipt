using System;
using Apple.Receipt.Models;
using Apple.Receipt.Parser.Asn1;
using Apple.Receipt.Parser.Services.NodesParser;
using Apple.Receipt.Parser.Services.NodesParser.Apple;
using Xunit;

namespace Apple.Receipt.Parser.Tests
{
    public class PurchaseTraversalTests
    {
        [Fact]
        public void VisitingUnrelatedNodesDoesNotAllocatePerPurchase()
        {
            var utilities = new Asn1ParserUtilitiesService();
            var parser = new AppleAsn1NodesParser(new Asn1NodesParser(utilities), utilities);
            var root = new Asn1Node();
            root.AddChild(new Asn1Node());
            var receipt = new AppleAppReceipt();

            long Visit()
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                parser.GetAppleReceiptFromNode(root, receipt);
                return GC.GetAllocatedBytesForCurrentThread() - before;
            }

            Visit();
            var empty = Visit();
            for (var i = 0; i < 100; i++)
            {
                receipt.PurchaseReceipts.Add(new AppleInAppPurchaseReceipt { ProductId = $"product-{i}" });
            }

            Assert.Equal(empty, Visit());
            Assert.Equal(100, receipt.PurchaseReceipts.Count);
        }
    }
}
