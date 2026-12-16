using KeremDuzenli.XrHistoricalSite.Runtime.Panorama;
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
            Assert.IsNull(query.EngineFilter);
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
            Assert.IsNull(emptyQuery.EngineFilter);
            Assert.IsNull(invalidQuery.IsMobileOverride);
            Assert.IsNull(invalidQuery.IsLayeredMode);
            Assert.IsNull(invalidQuery.EngineFilter);
        }

        [Test]
        public void ParseRawQuery_UnknownDeviceValue_LeavesDeviceOverrideNull()
        {
            WebSessionQuery query = WebUrlQueryParser.ParseRawQuery("?device=tablet&type=layered");

            Assert.IsNull(query.IsMobileOverride);
            Assert.AreEqual(true, query.IsLayeredMode);
        }

        [Test]
        public void ParseFromUrl_PanoramaPrimaryEngine_ResolvesPrimaryOnly()
        {
            WebSessionQuery query = WebUrlQueryParser.ParseFromUrl("https://example.org/pano/?device=mobile&engine=primary");

            Assert.AreEqual(true, query.IsMobileOverride);
            Assert.AreEqual(PanoramaEngineFilter.PrimaryOnly, query.EngineFilter);
        }

        [Test]
        public void ParseFromUrl_PanoramaSecondaryEngine_ResolvesSecondaryOnly()
        {
            WebSessionQuery query = WebUrlQueryParser.ParseFromUrl("https://example.org/pano/?device=pc&engine=secondary");

            Assert.AreEqual(false, query.IsMobileOverride);
            Assert.AreEqual(PanoramaEngineFilter.SecondaryOnly, query.EngineFilter);
        }

        [Test]
        public void ParseRawQuery_PanoramaBothEngine_ResolvesBoth()
        {
            WebSessionQuery query = WebUrlQueryParser.ParseRawQuery("?engine=both");

            Assert.AreEqual(PanoramaEngineFilter.Both, query.EngineFilter);
        }
    }
}
