using CoreWCF;
using CrmApi.Data;
using CrmApi.Models;
using Microsoft.EntityFrameworkCore;

namespace CrmApi.Soap;

/// <summary>
/// CoreWCF SOAP 1.1 service demonstrating legacy enterprise CRM integration over XML/WSDL.
/// </summary>
[ServiceBehavior(IncludeExceptionDetailInFaults = true)]
public class CrmSoapService : ICrmSoapService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public CrmSoapService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task<ContactSoapDto?> GetContactByIdAsync(int id)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();

        var contact = await db.Contacts
            .AsNoTracking()
            .Include(c => c.Account)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (contact is null)
        {
            return null;
        }

        return new ContactSoapDto
        {
            Id = contact.Id,
            FirstName = contact.FirstName,
            LastName = contact.LastName,
            Email = contact.Email,
            Phone = contact.Phone,
            AccountName = contact.Account?.Name,
            Source = contact.Source
        };
    }

    public async Task<AccountPipelineSoapDto?> GetAccountPipelineSummaryAsync(int accountId)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();

        var account = await db.Accounts
            .AsNoTracking()
            .Include(a => a.Contacts)
            .Include(a => a.Deals)
            .FirstOrDefaultAsync(a => a.Id == accountId);

        if (account is null)
        {
            return null;
        }

        return new AccountPipelineSoapDto
        {
            AccountId = account.Id,
            AccountName = account.Name,
            ContactCount = account.Contacts.Count,
            TotalDeals = account.Deals.Count,
            ClosedWonAmount = account.Deals
                .Where(d => d.Stage == DealStages.ClosedWon)
                .Sum(d => d.Amount),
            OpenPipelineAmount = account.Deals
                .Where(d => d.Stage != DealStages.ClosedWon && d.Stage != DealStages.ClosedLost)
                .Sum(d => d.Amount)
        };
    }

    public async Task<UpsertContactSoapResponse> UpsertContactAsync(UpsertContactSoapRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.FirstName) ||
            string.IsNullOrWhiteSpace(request.LastName))
        {
            throw new FaultException("FirstName, LastName, and Email are required for SOAP UpsertContact.");
        }

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var extId = string.IsNullOrWhiteSpace(request.ExternalId) ? null : request.ExternalId.Trim();

        Contact? existing = null;
        if (extId is not null)
        {
            existing = await db.Contacts.FirstOrDefaultAsync(c => c.ExternalId == extId);
        }

        existing ??= await db.Contacts.FirstOrDefaultAsync(c => c.Email.ToLower() == normalizedEmail);

        var now = DateTime.UtcNow;
        string status;
        if (existing is null)
        {
            existing = new Contact
            {
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
                Email = request.Email.Trim(),
                Phone = request.Phone?.Trim(),
                JobTitle = request.JobTitle?.Trim(),
                Source = "SoapApi",
                ExternalId = extId,
                CreatedAt = now,
                UpdatedAt = now
            };
            db.Contacts.Add(existing);
            status = "Created";
        }
        else
        {
            existing.FirstName = request.FirstName.Trim();
            existing.LastName = request.LastName.Trim();
            existing.Email = request.Email.Trim();
            existing.Phone = request.Phone?.Trim() ?? existing.Phone;
            existing.JobTitle = request.JobTitle?.Trim() ?? existing.JobTitle;
            existing.Source = "SoapApi";
            existing.ExternalId ??= extId;
            existing.UpdatedAt = now;
            status = "Updated";
        }

        await db.SaveChangesAsync();

        return new UpsertContactSoapResponse
        {
            ContactId = existing.Id,
            Status = status
        };
    }
}
