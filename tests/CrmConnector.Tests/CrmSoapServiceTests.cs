using System.Net;
using System.Text;
using System.Xml.Linq;

namespace CrmConnector.Tests;

public class CrmSoapServiceTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public CrmSoapServiceTests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetWsdl_ReturnsValidSoapServiceMetadata()
    {
        var resp = await _client.GetAsync("/soap/CrmService.svc?wsdl");
        var wsdl = await resp.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Contains("ICrmSoapService", wsdl);
        Assert.Contains("GetContactById", wsdl);
    }

    [Fact]
    public async Task SoapEnvelope_GetContactById_ReturnsSeededContactXml()
    {
        const string soapBody = """
            <?xml version="1.0" encoding="utf-8"?>
            <soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/"
                              xmlns:crm="http://virtuos.lab/crm/soap">
              <soapenv:Header/>
              <soapenv:Body>
                <crm:GetContactById>
                  <crm:id>1</crm:id>
                </crm:GetContactById>
              </soapenv:Body>
            </soapenv:Envelope>
            """;

        using var req = new HttpRequestMessage(HttpMethod.Post, "/soap/CrmService.svc");
        req.Headers.Add("SOAPAction", "\"http://virtuos.lab/crm/soap/ICrmSoapService/GetContactById\"");
        req.Content = new StringContent(soapBody, Encoding.UTF8, "text/xml");

        var resp = await _client.SendAsync(req);
        var xml = await resp.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var doc = XDocument.Parse(xml);
        var email = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Email")?.Value;
        Assert.Equal("maya.lin@northwind.example.com", email);
    }

    [Fact]
    public async Task SoapEnvelope_UpsertContact_CreatesThenUpdatesContact()
    {
        var extId = $"soap-ext-{Guid.NewGuid():N}";
        var email = $"soap.user.{Guid.NewGuid():N}@example.com";

        string BuildEnvelope(string jobTitle) => $"""
            <?xml version="1.0" encoding="utf-8"?>
            <soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/"
                              xmlns:crm="http://virtuos.lab/crm/soap">
              <soapenv:Header/>
              <soapenv:Body>
                <crm:UpsertContact>
                  <crm:request>
                    <crm:FirstName>Linus</crm:FirstName>
                    <crm:LastName>Torvalds</crm:LastName>
                    <crm:Email>{email}</crm:Email>
                    <crm:Phone>+1-555-0177</crm:Phone>
                    <crm:JobTitle>{jobTitle}</crm:JobTitle>
                    <crm:ExternalId>{extId}</crm:ExternalId>
                  </crm:request>
                </crm:UpsertContact>
              </soapenv:Body>
            </soapenv:Envelope>
            """;

        using var req1 = new HttpRequestMessage(HttpMethod.Post, "/soap/CrmService.svc");
        req1.Headers.Add("SOAPAction", "\"http://virtuos.lab/crm/soap/ICrmSoapService/UpsertContact\"");
        req1.Content = new StringContent(BuildEnvelope("Kernel Architect"), Encoding.UTF8, "text/xml");
        var resp1 = await _client.SendAsync(req1);
        var doc1 = XDocument.Parse(await resp1.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, resp1.StatusCode);
        Assert.Equal("Created", doc1.Descendants().First(e => e.Name.LocalName == "Status").Value);

        using var req2 = new HttpRequestMessage(HttpMethod.Post, "/soap/CrmService.svc");
        req2.Headers.Add("SOAPAction", "\"http://virtuos.lab/crm/soap/ICrmSoapService/UpsertContact\"");
        req2.Content = new StringContent(BuildEnvelope("Maintainer"), Encoding.UTF8, "text/xml");
        var resp2 = await _client.SendAsync(req2);
        var doc2 = XDocument.Parse(await resp2.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, resp2.StatusCode);
        Assert.Equal("Updated", doc2.Descendants().First(e => e.Name.LocalName == "Status").Value);
    }

    [Fact]
    public async Task SoapEnvelope_GetAccountPipelineSummary_ReturnsTotals()
    {
        const string soapBody = """
            <?xml version="1.0" encoding="utf-8"?>
            <soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/"
                              xmlns:crm="http://virtuos.lab/crm/soap">
              <soapenv:Header/>
              <soapenv:Body>
                <crm:GetAccountPipelineSummary>
                  <crm:accountId>1</crm:accountId>
                </crm:GetAccountPipelineSummary>
              </soapenv:Body>
            </soapenv:Envelope>
            """;

        using var req = new HttpRequestMessage(HttpMethod.Post, "/soap/CrmService.svc");
        req.Headers.Add("SOAPAction", "\"http://virtuos.lab/crm/soap/ICrmSoapService/GetAccountPipelineSummary\"");
        req.Content = new StringContent(soapBody, Encoding.UTF8, "text/xml");

        var resp = await _client.SendAsync(req);
        var xml = await resp.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var doc = XDocument.Parse(xml);
        Assert.Equal("Northwind Cloud Systems", doc.Descendants().First(e => e.Name.LocalName == "AccountName").Value);
        Assert.Equal("48000", doc.Descendants().First(e => e.Name.LocalName == "ClosedWonAmount").Value);
    }
}
