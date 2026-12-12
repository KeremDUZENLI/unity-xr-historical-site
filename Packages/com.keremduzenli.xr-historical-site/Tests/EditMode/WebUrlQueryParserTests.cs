using KeremDuzenli.XrHistoricalSite.Runtime.Web;
using NUnit.Framework;

namespace KeremDuzenli.XrHistoricalSite.Tests
{
    public sealed class WebUrlQueryParserTests
    {
        [Test]
        public void ParseFromUrl_MobileAndStandard_ResolvesBothFlags()
        {
            WebSessionQuery query = WebUrlQueryParser.ParseFromUrl("https://example.org/demo/?device=mobile&type=standard");

            Assert.AreEqual(true, query.IsMobileOverride);
            Assert.AreEqual(false, query.IsLayeredMode);
        }

        [Test]
        public void ParseFromUrl_PcAndLayeredCaseInsensitive_ResolvesBothFlags()
        {
            WebSessionQuery query = WebUrlQueryParser.ParseFromUrl("https://example.org/demo/?PLATFORM=PC&TYPE=LAYERED");

            Assert.AreEqual(false, query.IsMobileOverride);
            Assert.AreEqual(true, query.IsLayeredMode);
        }

        [Test]
        public void ParseFromUrl_InvalidOrEmptyUrl_ReturnsNullOverrides()
        {
            WebSessionQuery emptyQuery = WebUrlQueryParser.ParseFromUrl(string.Empty);
            WebSessionQuery invalidQuery = WebUrlQueryParser.ParseFromUrl("not-a-valid-uri");

            Assert.IsNull(emptyQuery.IsMobileOverride);
            Assert.IsNull(emptyQuery.IsLayeredMode);
            Assert.IsNull(invalidQuery.IsMobileOverride);
            Assert.IsNull(invalidQuery.IsLayeredMode);
        }

        [Test]
        public void ParseRawQuery_UnknownDeviceValue_LeavesDeviceOverrideNull()
        {
            WebSessionQuery query = WebUrlQueryParser.ParseRawQuery("?device=tablet&type=layered");

            Assert.IsNull(query.IsMobileOverride);
            Assert.AreEqual(true, query.IsLayeredMode);
        }
    }
}
