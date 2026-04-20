using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Json;
using System.Text.Json;
using BankApi.Models.Enums;

namespace BankApi.Tests;

public class IntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public IntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private record CreateAccountRequest(string OwnerName, string Currency);
    private record UpdateAccountRequest(string? OwnerName, string? Status);
    private record AmountRequest(decimal Amount);
    private record TransferRequest(Guid FromAccountId, Guid ToAccountId, decimal Amount);
    private record LoanSimulationRequest(
        decimal PrincipalAmount,
        int TermValue,
        TermUnit TermUnit,
        decimal? NominalAnnualRate,
        decimal? EffectiveAnnualRate,
        AmortizationMethod AmortizationMethod,
        string Currency);

    [Fact]
    public async Task GetAll_ShouldReturnAccountList()
    {
        var response = await _client.GetAsync("/api/v1/accounts");

        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        Assert.NotNull(content);
    }

    [Fact]
    public async Task Create_ShouldReturnCreated_WhenValidData()
    {
        var request = new CreateAccountRequest("Test User", "USD");

        var response = await _client.PostAsJsonAsync("/api/v1/accounts", request);

        response.EnsureSuccessStatusCode();
        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);

        var account = await response.Content.ReadFromJsonAsync<AccountResponse>();
        Assert.NotNull(account);
        Assert.Equal("Test User", account.OwnerName);
        Assert.Equal("USD", account.Currency);
        Assert.NotEqual(Guid.Empty, account.Id);
        Assert.True(account.CreatedAt != DateTime.MinValue);
    }

    [Fact]
    public async Task Create_ShouldReturnBadRequest_WhenInvalidData()
    {
        var request = new CreateAccountRequest("", "");

        var response = await _client.PostAsJsonAsync("/api/v1/accounts", request);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetById_ShouldReturnAccount_WhenExists()
    {
        var createRequest = new CreateAccountRequest("Jane Doe", "EUR");
        var createResponse = await _client.PostAsJsonAsync("/api/v1/accounts", createRequest);
        var created = await createResponse.Content.ReadFromJsonAsync<AccountResponse>();

        var response = await _client.GetAsync($"/api/v1/accounts/{created!.Id}");

        response.EnsureSuccessStatusCode();
        var account = await response.Content.ReadFromJsonAsync<AccountResponse>();
        Assert.Equal("Jane Doe", account!.OwnerName);
    }

    [Fact]
    public async Task GetById_ShouldReturnNotFound_WhenNotExists()
    {
        var randomId = Guid.NewGuid();

        var response = await _client.GetAsync($"/api/v1/accounts/{randomId}");

        Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_ShouldUpdateAccount_WhenValidData()
    {
        var createRequest = new CreateAccountRequest("Bob Smith", "USD");
        var createResponse = await _client.PostAsJsonAsync("/api/v1/accounts", createRequest);
        var created = await createResponse.Content.ReadFromJsonAsync<AccountResponse>();

        var updateRequest = new UpdateAccountRequest("Robert Smith", "Inactive");
        var response = await _client.PutAsJsonAsync($"/api/v1/accounts/{created!.Id}", updateRequest);

        response.EnsureSuccessStatusCode();
        var updated = await response.Content.ReadFromJsonAsync<AccountResponse>();
        Assert.Equal("Robert Smith", updated!.OwnerName);
        Assert.Equal("Inactive", updated.Status);
        Assert.NotNull(updated.UpdatedAt);
    }

    [Fact]
    public async Task Deposit_ShouldIncreaseBalance_WhenValidAmount()
    {
        var createRequest = new CreateAccountRequest("Test User", "USD");
        var createResponse = await _client.PostAsJsonAsync("/api/v1/accounts", createRequest);
        var created = await createResponse.Content.ReadFromJsonAsync<AccountResponse>();

        var depositRequest = new AmountRequest(100.50m);
        var response = await _client.PostAsJsonAsync($"/api/v1/accounts/{created!.Id}/deposit", depositRequest);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<BalanceResponse>();
        Assert.Equal(100.50m, result!.Balance);
    }

    [Fact]
    public async Task Deposit_ShouldReturnBadRequest_WhenNegativeAmount()
    {
        var createRequest = new CreateAccountRequest("Test User", "USD");
        var createResponse = await _client.PostAsJsonAsync("/api/v1/accounts", createRequest);
        var created = await createResponse.Content.ReadFromJsonAsync<AccountResponse>();

        var depositRequest = new AmountRequest(-50m);
        var response = await _client.PostAsJsonAsync($"/api/v1/accounts/{created!.Id}/deposit", depositRequest);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Withdraw_ShouldDecreaseBalance_WhenSufficientFunds()
    {
        var createRequest = new CreateAccountRequest("Test User", "USD");
        var createResponse = await _client.PostAsJsonAsync("/api/v1/accounts", createRequest);
        var created = await createResponse.Content.ReadFromJsonAsync<AccountResponse>();

        await _client.PostAsJsonAsync($"/api/v1/accounts/{created!.Id}/deposit", new AmountRequest(200m));

        var withdrawRequest = new AmountRequest(50m);
        var response = await _client.PostAsJsonAsync($"/api/v1/accounts/{created!.Id}/withdraw", withdrawRequest);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<BalanceResponse>();
        Assert.Equal(150m, result!.Balance);
    }

    [Fact]
    public async Task Withdraw_ShouldReturnBadRequest_WhenInsufficientFunds()
    {
        var createRequest = new CreateAccountRequest("Test User", "USD");
        var createResponse = await _client.PostAsJsonAsync("/api/v1/accounts", createRequest);
        var created = await createResponse.Content.ReadFromJsonAsync<AccountResponse>();

        var withdrawRequest = new AmountRequest(100m);
        var response = await _client.PostAsJsonAsync($"/api/v1/accounts/{created!.Id}/withdraw", withdrawRequest);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Transfer_ShouldMoveFunds_WhenSufficientFunds()
    {
        var createRequest1 = new CreateAccountRequest("Sender", "USD");
        var createRequest2 = new CreateAccountRequest("Receiver", "USD");
        var account1Response = await _client.PostAsJsonAsync("/api/v1/accounts", createRequest1);
        var account2Response = await _client.PostAsJsonAsync("/api/v1/accounts", createRequest2);
        var account1 = await account1Response.Content.ReadFromJsonAsync<AccountResponse>();
        var account2 = await account2Response.Content.ReadFromJsonAsync<AccountResponse>();

        await _client.PostAsJsonAsync($"/api/v1/accounts/{account1!.Id}/deposit", new AmountRequest(500m));

        var transferRequest = new TransferRequest(account1.Id, account2!.Id, 150m);
        var response = await _client.PostAsJsonAsync("/api/v1/accounts/transfer", transferRequest);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<TransferResponse>();
        Assert.Equal(350m, result!.FromBalance);
        Assert.Equal(150m, result.ToBalance);
    }

    [Fact]
    public async Task Transfer_ShouldReturnBadRequest_WhenInsufficientFunds()
    {
        var createRequest1 = new CreateAccountRequest("Sender", "USD");
        var createRequest2 = new CreateAccountRequest("Receiver", "USD");
        var account1Response = await _client.PostAsJsonAsync("/api/v1/accounts", createRequest1);
        var account2Response = await _client.PostAsJsonAsync("/api/v1/accounts", createRequest2);
        var account1 = await account1Response.Content.ReadFromJsonAsync<AccountResponse>();
        var account2 = await account2Response.Content.ReadFromJsonAsync<AccountResponse>();

        var transferRequest = new TransferRequest(account1!.Id, account2!.Id, 1000m);
        var response = await _client.PostAsJsonAsync("/api/v1/accounts/transfer", transferRequest);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SimulateLoan_ShouldReturnFrenchScheduleAndTotalCost_WhenValidRequest()
    {
        var request = new LoanSimulationRequest(
            PrincipalAmount: 10000m,
            TermValue: 12,
            TermUnit: TermUnit.Months,
            NominalAnnualRate: 12m,
            EffectiveAnnualRate: null,
            AmortizationMethod: AmortizationMethod.French,
            Currency: "USD");

        var response = await _client.PostAsJsonAsync("/api/v1/loans/simulate", request);

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<LoanSimulationResponse>();

        Assert.NotNull(payload);
        Assert.Equal(12, payload!.CreditData.NumberOfPayments);
        Assert.Equal("French", payload.CreditData.AmortizationMethod);
        Assert.Equal("USD", payload.CreditData.Currency);
        Assert.Equal(12, payload.AmortizationTable.Count);
        Assert.Equal(0m, payload.AmortizationTable[^1].RemainingBalance);
        Assert.True(payload.TotalCost.TotalPayment > payload.CreditData.PrincipalAmount);
    }

    [Fact]
    public async Task SimulateLoan_ShouldReturnGermanScheduleWithVariablePayments_WhenValidRequest()
    {
        var request = new LoanSimulationRequest(
            PrincipalAmount: 10000m,
            TermValue: 12,
            TermUnit: TermUnit.Months,
            NominalAnnualRate: 12m,
            EffectiveAnnualRate: null,
            AmortizationMethod: AmortizationMethod.German,
            Currency: "USD");

        var response = await _client.PostAsJsonAsync("/api/v1/loans/simulate", request);

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<LoanSimulationResponse>();

        Assert.NotNull(payload);
        Assert.Equal("German", payload!.CreditData.AmortizationMethod);
        Assert.Equal(12, payload.AmortizationTable.Count);
        Assert.True(payload.AmortizationTable[0].Payment > payload.AmortizationTable[1].Payment);
        Assert.Equal(0m, payload.AmortizationTable[^1].RemainingBalance);
    }

    [Fact]
    public async Task SimulateLoan_ShouldConvertYearsToMonths_WhenTermUnitYears()
    {
        var request = new LoanSimulationRequest(
            PrincipalAmount: 30000m,
            TermValue: 5,
            TermUnit: TermUnit.Years,
            NominalAnnualRate: 10m,
            EffectiveAnnualRate: null,
            AmortizationMethod: AmortizationMethod.French,
            Currency: "USD");

        var response = await _client.PostAsJsonAsync("/api/v1/loans/simulate", request);

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<LoanSimulationResponse>();

        Assert.NotNull(payload);
        Assert.Equal(60, payload!.CreditData.NumberOfPayments);
        Assert.Equal(60, payload.AmortizationTable.Count);
    }

    [Fact]
    public async Task SimulateLoan_ShouldReturnBadRequest_WhenRatesAreInconsistent()
    {
        var request = new LoanSimulationRequest(
            PrincipalAmount: 10000m,
            TermValue: 12,
            TermUnit: TermUnit.Months,
            NominalAnnualRate: 12m,
            EffectiveAnnualRate: 40m,
            AmortizationMethod: AmortizationMethod.French,
            Currency: "USD");

        var response = await _client.PostAsJsonAsync("/api/v1/loans/simulate", request);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("inconsistent", content, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SimulateLoan_ShouldReturnBadRequest_WhenPrincipalOutOfRange()
    {
        var request = new LoanSimulationRequest(
            PrincipalAmount: 50m,
            TermValue: 12,
            TermUnit: TermUnit.Months,
            NominalAnnualRate: 12m,
            EffectiveAnnualRate: null,
            AmortizationMethod: AmortizationMethod.French,
            Currency: "USD");

        var response = await _client.PostAsJsonAsync("/api/v1/loans/simulate", request);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("PrincipalAmount", content, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SimulateLoan_ShouldReturnBadRequest_WhenTermUnitIsInvalid()
    {
        var request = new
        {
            principalAmount = 10000m,
            termValue = 12,
            termUnit = 10,
            nominalAnnualRate = 10m,
            amortizationMethod = 1,
            currency = "USD"
        };

        var response = await _client.PostAsJsonAsync("/api/v1/loans/simulate", request);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("TermUnit is invalid", content, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Account_ShouldHaveAuditFields()
    {
        var createRequest = new CreateAccountRequest("Audit Test", "USD");
        var createResponse = await _client.PostAsJsonAsync("/api/v1/accounts", createRequest);
        var account = await createResponse.Content.ReadFromJsonAsync<AccountResponse>();

        Assert.NotNull(account);
        Assert.True(account.CreatedAt != DateTime.MinValue);
        Assert.Null(account.UpdatedAt);
    }

    [Fact]
    public async Task Update_ShouldSetUpdatedAt()
    {
        var createRequest = new CreateAccountRequest("Update Test", "USD");
        var createResponse = await _client.PostAsJsonAsync("/api/v1/accounts", createRequest);
        var created = await createResponse.Content.ReadFromJsonAsync<AccountResponse>();
        Assert.Null(created!.UpdatedAt);

        var updateRequest = new UpdateAccountRequest("Updated Name", null);
        var updateResponse = await _client.PutAsJsonAsync($"/api/v1/accounts/{created.Id}", updateRequest);
        var updated = await updateResponse.Content.ReadFromJsonAsync<AccountResponse>();

        Assert.NotNull(updated!.UpdatedAt);
    }

    private record AccountResponse(Guid Id, string AccountNumber, string OwnerName, decimal Balance, string Currency, string Status, DateTime CreatedAt, DateTime? UpdatedAt);
    private record BalanceResponse(string Message, decimal Balance);
    private record TransferResponse(string Message, decimal FromBalance, decimal ToBalance);
    private record LoanSimulationResponse(CreditDataResponse CreditData, List<AmortizationRowResponse> AmortizationTable, TotalCostResponse TotalCost);
    private record CreditDataResponse(
        decimal PrincipalAmount,
        int TermValue,
        string TermUnit,
        int NumberOfPayments,
        decimal NominalAnnualRate,
        decimal EffectiveAnnualRate,
        decimal MonthlyRate,
        string AmortizationMethod,
        string Currency,
        DateTime SimulationDateUtc);
    private record AmortizationRowResponse(int Period, decimal Payment, decimal InterestPayment, decimal PrincipalPayment, decimal RemainingBalance);
    private record TotalCostResponse(decimal TotalInterest, decimal TotalPayment);
}