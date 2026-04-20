using System.Reflection;
using BankApi.Repositories;
using BankApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSingleton<ILoanSimulationService, LoanSimulationService>();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "BankApi",
        Version = "v1",
        Description = "API Bancaria con operaciones de cuentas"
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    c.IncludeXmlComments(xmlPath);
});

builder.Services.AddSingleton<IAccountRepository>(sp =>
{
    var dataPath = Path.Combine(AppContext.BaseDirectory, "Data", "accounts.json");
    Directory.CreateDirectory(Path.GetDirectoryName(dataPath)!);
    return new JsonAccountRepository(dataPath);
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "BankApi v1");
    c.RoutePrefix = "swagger";
});

app.UseHttpsRedirection();

app.MapControllers();

app.Run();

public partial class Program { }