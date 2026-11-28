using CrmApi.Models;
using Microsoft.EntityFrameworkCore;

namespace CrmApi.Data;

/// <summary>
/// Seeds baseline CRM Accounts, Contacts, and Deals if the database is empty.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(CrmDbContext db, CancellationToken ct = default)
    {
        if (await db.Accounts.AnyAsync(ct))
        {
            return;
        }

        var now = DateTime.UtcNow;

        var northwind = new Account
        {
            Name = "Northwind Cloud Systems",
            Industry = "SaaS",
            Website = "https://northwind.example.com",
            City = "Seattle",
            ExternalId = "seed-acct-1",
            CreatedAt = now.AddDays(-30)
        };

        var contoso = new Account
        {
            Name = "Contoso FinTech",
            Industry = "Financial Services",
            Website = "https://contoso.example.com",
            City = "New York",
            ExternalId = "seed-acct-2",
            CreatedAt = now.AddDays(-25)
        };

        var apex = new Account
        {
            Name = "Apex Global Logistics",
            Industry = "Supply Chain",
            Website = "https://apexlogistics.example.com",
            City = "Chicago",
            ExternalId = "seed-acct-3",
            CreatedAt = now.AddDays(-18)
        };

        db.Accounts.AddRange(northwind, contoso, apex);
        await db.SaveChangesAsync(ct);

        var contacts = new List<Contact>
        {
            new()
            {
                AccountId = northwind.Id,
                FirstName = "Maya",
                LastName = "Lin",
                Email = "maya.lin@northwind.example.com",
                Phone = "+1-206-555-0141",
                JobTitle = "VP of Engineering",
                Source = "Manual",
                CreatedAt = now.AddDays(-20),
                UpdatedAt = now.AddDays(-20)
            },
            new()
            {
                AccountId = northwind.Id,
                FirstName = "Liam",
                LastName = "Patel",
                Email = "liam.patel@northwind.example.com",
                Phone = "+1-206-555-0188",
                JobTitle = "CRM Platform Lead",
                Source = "Manual",
                CreatedAt = now.AddDays(-18),
                UpdatedAt = now.AddDays(-18)
            },
            new()
            {
                AccountId = contoso.Id,
                FirstName = "Elena",
                LastName = "Rostova",
                Email = "elena.rostova@contoso.example.com",
                Phone = "+1-212-555-0192",
                JobTitle = "Head of Operations",
                Source = "Manual",
                CreatedAt = now.AddDays(-15),
                UpdatedAt = now.AddDays(-15)
            },
            new()
            {
                AccountId = apex.Id,
                FirstName = "Marcus",
                LastName = "Vance",
                Email = "marcus.vance@apexlogistics.example.com",
                Phone = "+1-312-555-0174",
                JobTitle = "IT Director",
                Source = "Manual",
                CreatedAt = now.AddDays(-10),
                UpdatedAt = now.AddDays(-10)
            },
            new()
            {
                AccountId = null,
                FirstName = "Priya",
                LastName = "Nair",
                Email = "priya.nair@independent.example.com",
                Phone = "+1-415-555-0165",
                JobTitle = "Solutions Consultant",
                Source = "Manual",
                CreatedAt = now.AddDays(-5),
                UpdatedAt = now.AddDays(-5)
            }
        };

        db.Contacts.AddRange(contacts);
        await db.SaveChangesAsync(ct);

        var deals = new List<Deal>
        {
            new()
            {
                AccountId = northwind.Id,
                ContactId = contacts[0].Id,
                Title = "Enterprise CRM Migration",
                Amount = 48000m,
                Stage = DealStages.ClosedWon,
                CloseDate = now.AddDays(-14),
                CreatedAt = now.AddDays(-28)
            },
            new()
            {
                AccountId = northwind.Id,
                ContactId = contacts[1].Id,
                Title = "ERP-to-CRM SOAP Connector",
                Amount = 22500m,
                Stage = DealStages.Negotiation,
                CloseDate = now.AddDays(12),
                CreatedAt = now.AddDays(-10)
            },
            new()
            {
                AccountId = northwind.Id,
                ContactId = contacts[1].Id,
                Title = "Support Portal Add-on",
                Amount = 9500m,
                Stage = DealStages.Proposal,
                CloseDate = now.AddDays(25),
                CreatedAt = now.AddDays(-6)
            },
            new()
            {
                AccountId = contoso.Id,
                ContactId = contacts[2].Id,
                Title = "Compliance Audit Integration",
                Amount = 65000m,
                Stage = DealStages.ClosedWon,
                CloseDate = now.AddDays(-7),
                CreatedAt = now.AddDays(-22)
            },
            new()
            {
                AccountId = contoso.Id,
                ContactId = contacts[2].Id,
                Title = "Analytics Warehouse Sync",
                Amount = 31000m,
                Stage = DealStages.Qualified,
                CloseDate = now.AddDays(30),
                CreatedAt = now.AddDays(-8)
            },
            new()
            {
                AccountId = apex.Id,
                ContactId = contacts[3].Id,
                Title = "Fleet Dispatch Webhook Bridge",
                Amount = 18000m,
                Stage = DealStages.ClosedLost,
                CloseDate = now.AddDays(-3),
                CreatedAt = now.AddDays(-16)
            }
        };

        db.Deals.AddRange(deals);
        await db.SaveChangesAsync(ct);
    }
}
