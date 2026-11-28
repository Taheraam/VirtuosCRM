using System.Runtime.Serialization;
using CoreWCF;

namespace CrmApi.Soap;

[ServiceContract(Namespace = "http://virtuos.lab/crm/soap")]
public interface ICrmSoapService
{
    [OperationContract(Name = "GetContactById")]
    Task<ContactSoapDto?> GetContactByIdAsync(int id);

    [OperationContract(Name = "GetAccountPipelineSummary")]
    Task<AccountPipelineSoapDto?> GetAccountPipelineSummaryAsync(int accountId);

    [OperationContract(Name = "UpsertContact")]
    Task<UpsertContactSoapResponse> UpsertContactAsync(UpsertContactSoapRequest request);
}

[DataContract(Namespace = "http://virtuos.lab/crm/soap")]
public class ContactSoapDto
{
    [DataMember(Order = 1)]
    public int Id { get; set; }

    [DataMember(Order = 2)]
    public string FirstName { get; set; } = string.Empty;

    [DataMember(Order = 3)]
    public string LastName { get; set; } = string.Empty;

    [DataMember(Order = 4)]
    public string Email { get; set; } = string.Empty;

    [DataMember(Order = 5)]
    public string? Phone { get; set; }

    [DataMember(Order = 6)]
    public string? AccountName { get; set; }

    [DataMember(Order = 7)]
    public string Source { get; set; } = string.Empty;
}

[DataContract(Namespace = "http://virtuos.lab/crm/soap")]
public class AccountPipelineSoapDto
{
    [DataMember(Order = 1)]
    public int AccountId { get; set; }

    [DataMember(Order = 2)]
    public string AccountName { get; set; } = string.Empty;

    [DataMember(Order = 3)]
    public int ContactCount { get; set; }

    [DataMember(Order = 4)]
    public int TotalDeals { get; set; }

    [DataMember(Order = 5)]
    public decimal ClosedWonAmount { get; set; }

    [DataMember(Order = 6)]
    public decimal OpenPipelineAmount { get; set; }
}

[DataContract(Namespace = "http://virtuos.lab/crm/soap")]
public class UpsertContactSoapRequest
{
    [DataMember(Order = 1, IsRequired = true)]
    public string FirstName { get; set; } = string.Empty;

    [DataMember(Order = 2, IsRequired = true)]
    public string LastName { get; set; } = string.Empty;

    [DataMember(Order = 3, IsRequired = true)]
    public string Email { get; set; } = string.Empty;

    [DataMember(Order = 4)]
    public string? Phone { get; set; }

    [DataMember(Order = 5)]
    public string? JobTitle { get; set; }

    [DataMember(Order = 6)]
    public string? ExternalId { get; set; }
}

[DataContract(Namespace = "http://virtuos.lab/crm/soap")]
public class UpsertContactSoapResponse
{
    [DataMember(Order = 1)]
    public int ContactId { get; set; }

    [DataMember(Order = 2)]
    public string Status { get; set; } = string.Empty;
}
