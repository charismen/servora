using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Servora.Api.Features.Customers;
using Servora.Api.Features.Finance;
using Servora.Api.Features.ServiceTickets;
using Servora.Api.Infrastructure.Data;
using Xunit;

namespace Servora.Api.IntegrationTests.Features.ServiceTickets;

[CollectionDefinition(nameof(TicketSyncAndDeletionTests), DisableParallelization = true)]
public sealed class TicketSyncAndDeletionTestCollection;

[Collection(nameof(TicketSyncAndDeletionTests))]
public class TicketSyncAndDeletionTests : IClassFixture<IntegrationTestWebAppFactory>
{
    private readonly IntegrationTestWebAppFactory _factory;
    private readonly HttpClient _client;

    public TicketSyncAndDeletionTests(IntegrationTestWebAppFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private sealed record CreatedIdDto(int Id);

    private async Task<(int TicketId, int CustomerId)> CreateTicketWithCustomerAsync(string name, string phone)
    {
        var customerRes = await _client.PostAsJsonAsync("/api/v1/customers", new
        {
            fullName = name,
            phoneNumber = phone
        });
        customerRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var customer = await customerRes.Content.ReadFromJsonAsync<CreatedIdDto>();

        var ticketRes = await _client.PostAsJsonAsync("/api/v1/service-tickets", new
        {
            customerId = customer!.Id,
            newDevice = new { deviceType = "Laptop", brand = "Apple", model = "MacBook Air M3", serialNumber = $"SN-{Guid.NewGuid():N}" },
            complaint = "Battery drain test",
            priority = "Normal"
        });
        ticketRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var ticket = await ticketRes.Content.ReadFromJsonAsync<CreatedIdDto>();
        return (ticket!.Id, customer.Id);
    }

    private async Task<int> GetDefaultPocketIdAsync()
    {
        var pockets = await _client.GetFromJsonAsync<List<FinanceEndpoints.PocketLookupDto>>("/api/v1/finance/pockets");
        pockets.Should().NotBeNull();
        return pockets!.First().Id;
    }

    [Fact]
    public async Task UpdateCustomer_ShouldSyncTicketSnapshotsAndReceipt()
    {
        var (ticketId, customerId) = await CreateTicketWithCustomerAsync("Original Name", "+6281234560001");

        var updateRes = await _client.PutAsJsonAsync($"/api/v1/customers/{customerId}", new
        {
            fullName = "Updated Customer Name",
            phoneNumber = "+6281234569999"
        });
        updateRes.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var ticket = await db.ServiceTickets.AsNoTracking().FirstAsync(t => t.Id == ticketId);
        ticket.CustomerNameSnapshot.Should().Be("Updated Customer Name");
        ticket.CustomerPhoneSnapshot.Should().Be("+6281234569999");

        using var receiptRes = await _client.GetAsync($"/api/v1/service-tickets/{ticketId}/receipt");
        receiptRes.StatusCode.Should().Be(HttpStatusCode.OK);
        using var receiptJson = await JsonDocument.ParseAsync(await receiptRes.Content.ReadAsStreamAsync());
        receiptJson.RootElement.GetProperty("customerName").GetString().Should().Be("Updated Customer Name");
        receiptJson.RootElement.GetProperty("customerPhone").GetString().Should().Be("+6281234569999");
    }

    [Fact]
    public async Task TicketLinkUnlinkDeletionPreviewAndVoidPaymentsUnlinkManual_ShouldWork()
    {
        var (ticketId, _) = await CreateTicketWithCustomerAsync("Link Test Customer", "+6281200011122");
        var pocketId = await GetDefaultPocketIdAsync();

        // Set ticket total and record payment
        var billingRes = await _client.PutAsJsonAsync($"/api/v1/service-tickets/{ticketId}/billing", new
        {
            discountAmount = 0m,
            manualTotalAmount = 200000m,
            clearManualOverride = false,
            isWaived = false
        });
        billingRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var payRes = await _client.PostAsJsonAsync($"/api/v1/service-tickets/{ticketId}/payment/transactions", new
        {
            entryType = "Payment",
            amount = 100000m,
            method = "Cash",
            pocketId
        });
        payRes.StatusCode.Should().Be(HttpStatusCode.OK);

        // Create a manual standalone sale (unlinked)
        var saleRes = await _client.PostAsJsonAsync("/api/v1/finance/sales", new
        {
            pocketId,
            customerName = "Accessory Buyer",
            discountAmount = 0m,
            items = new[] { new { description = "USB-C Cable", quantity = 1m, unitPrice = 50000m } }
        });
        saleRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var sale = await saleRes.Content.ReadFromJsonAsync<CreatedIdDto>();
        sale.Should().NotBeNull();

        // Link manual sale to ticket
        var linkRes = await _client.PostAsJsonAsync($"/api/v1/service-tickets/{ticketId}/transactions/link", new
        {
            transactionIds = new[] { sale!.Id }
        });
        linkRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var linked = await _client.GetFromJsonAsync<List<ServiceTicketEndpoints.TicketLinkedTransactionDto>>($"/api/v1/service-tickets/{ticketId}/transactions");
        linked.Should().NotBeNull();
        linked!.Should().Contain(t => t.Id == sale.Id && !t.IsTicketPayment);
        linked.Should().Contain(t => t.IsTicketPayment && !t.IsVoided);

        // Deletion preview reports both payment and manual transaction
        var preview = await _client.GetFromJsonAsync<ServiceTicketEndpoints.TicketDeletionPreviewDto>($"/api/v1/service-tickets/{ticketId}/deletion-preview");
        preview.Should().NotBeNull();
        preview!.HasActiveLinkedTransactions.Should().BeTrue();
        preview.HasTicketPayments.Should().BeTrue();
        preview.HasManualTransactions.Should().BeTrue();
        preview.CanUnlinkManual.Should().BeTrue();

        // Bare delete returns 409 conflict requiring verification
        var conflictRes = await _client.DeleteAsync($"/api/v1/service-tickets/{ticketId}");
        conflictRes.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Delete with void_payments_unlink_manual succeeds and unlinks the manual sale
        var deleteRes = await _client.DeleteAsync($"/api/v1/service-tickets/{ticketId}?linkedTransactionMode=void_payments_unlink_manual&voidReason=Test%20cleanup");
        deleteRes.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var manualAfter = await db.FinancialTransactions.AsNoTracking().FirstAsync(t => t.Id == sale.Id);
        manualAfter.IsVoided.Should().BeFalse();
        manualAfter.ServiceTicketId.Should().BeNull();
    }

    [Fact]
    public async Task VoidTicketPaymentFromFinance_ShouldRequireConfirmTicketSyncAndUpdateTicket()
    {
        var (ticketId, _) = await CreateTicketWithCustomerAsync("Void Sync Customer", "+6281299988877");
        var pocketId = await GetDefaultPocketIdAsync();

        await _client.PutAsJsonAsync($"/api/v1/service-tickets/{ticketId}/billing", new
        {
            discountAmount = 0m,
            manualTotalAmount = 150000m,
            clearManualOverride = false,
            isWaived = false
        });

        var payRes = await _client.PostAsJsonAsync($"/api/v1/service-tickets/{ticketId}/payment/transactions", new
        {
            entryType = "Payment",
            amount = 150000m,
            method = "Transfer",
            pocketId
        });
        payRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var linked = await _client.GetFromJsonAsync<List<ServiceTicketEndpoints.TicketLinkedTransactionDto>>($"/api/v1/service-tickets/{ticketId}/transactions");
        var paymentTx = linked!.Single(t => t.IsTicketPayment);

        // Without confirmTicketSync -> 400
        var rejected = await _client.PostAsJsonAsync($"/api/v1/finance/{paymentTx.Id}/void", new
        {
            reason = "Duplicate entry",
            confirmTicketSync = false
        });
        rejected.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // With confirmTicketSync -> 200 and ticket payment becomes Unpaid
        var approved = await _client.PostAsJsonAsync($"/api/v1/finance/{paymentTx.Id}/void", new
        {
            reason = "Duplicate entry",
            confirmTicketSync = true
        });
        approved.StatusCode.Should().Be(HttpStatusCode.OK);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var ticketAfter = await db.ServiceTickets.AsNoTracking().FirstAsync(t => t.Id == ticketId);
        ticketAfter.AmountPaid.Should().Be(0m);
        ticketAfter.PaymentStatus.Should().Be(PaymentStatus.Unpaid);
    }
}
