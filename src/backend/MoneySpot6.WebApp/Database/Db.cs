using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System.ComponentModel.DataAnnotations.Schema;

namespace MoneySpot6.WebApp.Database;

public class PostgreSqlDbContext : Db
{
    public PostgreSqlDbContext(DbContextOptions options) : base(options)
    {
    }
}

public class SqliteDbContext : Db
{
    public SqliteDbContext(DbContextOptions options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.IsOwned())
                continue;

            var properties = entityType.ClrType.GetProperties().Where(p => p.PropertyType == typeof(DateTimeOffset)
                                                                           || p.PropertyType == typeof(DateTimeOffset?));
            foreach (var property in properties)
            {
                modelBuilder
                    .Entity(entityType.Name)
                    .Property(property.Name)
                    .HasConversion(new DateTimeOffsetToBinaryConverter());
            }
        }
    }
}

public class Db : DbContext, IDataProtectionKeyContext
{
    public DbSet<DataProtectionKey> DataProtectionKeys { get; init; }
    public DbSet<DbBankConnection> BankConnections { get; init; }
    public DbSet<DbBankAccount> BankAccounts { get; init; }
    public DbSet<DbBankAccountTransaction> BankAccountTransactions{ get; init; }
    public DbSet<DbStock> Stocks { get; init; }
    public DbSet<DbStockPrice> StockPrices { get; init; }
    public DbSet<DbStockTransaction> StockTransactions { get; init; }
    public DbSet<DbCategory> Categories { get; init; }
    public DbSet<DbRule> Rules { get; init; }
    public DbSet<DbGMailIntegration> GMailIntegrations { get; init; }
    public DbSet<DbMonitoredEmailAddress> MonitoredEmailAddresses { get; init; }
    public DbSet<DbEmailSyncStatus> EmailSyncStatuses { get; init; }
    public DbSet<DbEmailSyncJob> EmailSyncJobs { get; init; }
    public DbSet<DbImportedEmail> ImportedEmails { get; init; }
    public DbSet<DbInflationData> InflationData { get; init; }
    public DbSet<DbSimulation> Simulations { get; init; }
    public DbSet<DbSimulationRevision> SimulationRevisions { get; init; }
    public DbSet<DbSimulationLog> SimulationLogs { get; init; }
    public DbSet<DbSimulationTransaction> SimulationTransactions { get; init; }
    public DbSet<DbSimulationDaySummary> SimulationDaySummaries { get; init; }
    public DbSet<DbUpdateLog> UpdateLogs { get; init; }
    public DbSet<DbConfigEntry> ConfigEntries { get; init; }

    public Db(DbContextOptions options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder
            .Entity<DbCategory>()
            .HasOne<DbCategory>()
            .WithMany()
            .HasForeignKey(x => x.ParentId);

        modelBuilder
            .Entity<DbImportedEmail>()
            .OwnsOne(x => x.ProcessedData, builder =>
            {
                builder.OwnsMany(x => x.Items);
            });

        modelBuilder
            .Entity<DbConfigEntry>()
            .HasIndex(x => x.Key)
            .IsUnique();

        base.OnModelCreating(modelBuilder);
    }
}

// ReSharper disable EntityFramework.ModelValidation.UnlimitedStringLength
// ReSharper disable PropertyCanBeMadeInitOnly.Global

[Table("BankConnections")]
public class DbBankConnection
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required BankConnectionType Type { get; set; }
    public required string Settings { get; set; }
    
    public DateTimeOffset? LastSuccessfulSync { get; set; }
}

public enum BankConnectionType
{
    FinTS = 0,
    Demo = 1
}

public class BankConnectionSettingsFinTS
{
    public required string HbciVersion { get; set; }
    public required string BankCode { get; set; }
    public required string CustomerId { get; set; }
    public required string UserId { get; set; }
    public required string Pin { get; set; }
}

[Table("BankAccounts")]
public class DbBankAccount
{
    public int Id { get; set; }
    public required DbBankConnection BankConnection { get; set; }
    public required string Name { get; set; }
    public required string? Name2 { get; set; }
    public required string Country { get; set; }
    public required string Currency { get; set; }
    public required string Bic { get; set; }
    public required string Iban { get; set; }
    public required string BankCode { get; set; }
    public required string AccountNumber { get; set; }
    public required string CustomerId { get; set; }
    public required string AccountType { get; set; }
    public required string Type { get; set; }
    public required decimal Balance { get; set; }

}

[Table("BankAccountTransactions")]
public class DbBankAccountTransaction
{
    public int Id { get; set; }
    public required string Source { get; set; }
    public required DbBankAccount BankAccount { get; set; }
    /// <summary>
    /// Raw data as imported from the bank
    /// </summary>
    public required DbBankAccountTransactionRawData Raw { get; set; }

    /// <summary>
    /// Parsed data from the raw data. This cleans things up like extracting extracting IBAN/BIC/Name from the purpose field
    /// </summary>
    public required DbBankAccountTransactionParsedData Parsed { get; set; }

    /// <summary>
    /// Processed data contains all values set by the rule engine
    /// </summary>
    public required DbBankAccountTransactionProcessedData Processed { get; set; }

    /// <summary>
    /// Overriden values set by the user
    /// </summary>
    public required DbBankAccountTransactionOverrideData Overridden { get; set; }

    /// <summary>
    /// The final data used for displaying and statistics. This is a merge of the Parsed, Processed and Overridden data.
    /// </summary>
    public required DbBankAccountTransactionFinalData Final { get; set; }
    public required string Note { get; set; }
    public required bool IsNew { get; set; }
}

[ComplexType]
public class DbBankAccountTransactionRawData
{
    public required DateOnly Date { get; set; }
    public required CounterpartyAccount Counterparty { get; set; }
    public string? Purpose { get; set; }
    public string? Code { get; set; }
    public decimal Amount { get; set; }
    public decimal? OriginalAmount { get; set; }
    public decimal? ChargeAmount { get; set; }
    public decimal NewBalance { get; set; }
    public bool IsCancelation { get; set; }
    public string? CustomerReference { get; set; }
    public string? InstituteReference { get; set; }
    public string? Additional { get; set; }
    public string? Text { get; set; }
    public string? Primanota { get; set; }
    public string? AddKey { get; set; }
    public bool IsSepa { get; set; }
    public bool IsCamt { get; set; }
    public string? EndToEndId { get; set; }
    public string? PurposeCode { get; set; }
    public string? MandateId { get; set; }
}

[ComplexType]
public class DbBankAccountTransactionParsedData
{
    public required DateOnly Date { get; set; }
    public required string Purpose { get; set; }
    public required string Name { get; set; }
    public required string BankCode { get; set; }
    public required string AccountNumber { get; set; }
    public required string Iban { get; set; }
    public required string Bic { get; set; }
    public required decimal Amount { get; set; }
    public int? CategoryId { get; set; }
    public required string EndToEndReference { get; set; }
    public required string CustomerReference { get; set; }
    public required string MandateReference { get; set; }
    public required string CreditorIdentifier { get; set; }
    public required string OriginatorIdentifier { get; set; }
    public required string AlternateInitiator { get; set; }
    public required string AlternateReceiver { get; set; }
    public required PaymentProcessor PaymentProcessor { get; set; }
    public required TransactionType TransactionType { get; set; }

    public static DbBankAccountTransactionParsedData Default => new()
    {
        AccountNumber = "",
        AlternateInitiator = "",
        Date = default,
        Purpose = "",
        Name = "",
        BankCode = "",
        Iban = "",
        Bic = "",
        Amount = 0,
        EndToEndReference = "",
        CustomerReference = "",
        MandateReference = "",
        CreditorIdentifier = "",
        OriginatorIdentifier = "",
        AlternateReceiver = "",
        PaymentProcessor = PaymentProcessor.None,
        TransactionType = TransactionType.External
    };
}


[ComplexType]
public class DbBankAccountTransactionProcessedData
{
    public DateOnly? Date { get; set; }
    public string? Purpose { get; set; }
    public string? Name { get; set; }
    public string? BankCode { get; set; }
    public string? AccountNumber { get; set; }
    public string? Iban { get; set; }
    public string? Bic { get; set; }
    public decimal? Amount { get; set; }
    public int? CategoryId { get; set; }
    public string? EndToEndReference { get; set; }
    public string? CustomerReference { get; set; }
    public string? MandateReference { get; set; }
    public string? CreditorIdentifier { get; set; }
    public string? OriginatorIdentifier { get; set; }
    public string? AlternateInitiator { get; set; }
    public string? AlternateReceiver { get; set; }
    public PaymentProcessor? PaymentProcessor { get; set; }
    public TransactionType? TransactionType { get; set; }
}

[ComplexType]
public class DbBankAccountTransactionOverrideData
{
    public DateOnly? Date { get; set; }
    public string? Purpose { get; set; }
    public string? Name { get; set; }
    public string? BankCode { get; set; }
    public string? AccountNumber { get; set; }
    public string? Iban { get; set; }
    public string? Bic { get; set; }
    public decimal? Amount { get; set; }
    public int? CategoryId { get; set; }

    /// <summary>
    /// A null CategoryId is a valid override ("no category"), so unlike the other fields
    /// it needs an explicit flag to tell "overridden to none" apart from "not overridden".
    /// </summary>
    public bool CategoryOverridden { get; set; }
    public string? EndToEndReference { get; set; }
    public string? CustomerReference { get; set; }
    public string? MandateReference { get; set; }
    public string? CreditorIdentifier { get; set; }
    public string? OriginatorIdentifier { get; set; }
    public string? AlternateInitiator { get; set; }
    public string? AlternateReceiver { get; set; }
    public PaymentProcessor? PaymentProcessor { get; set; }
    public TransactionType? TransactionType { get; set; }
}

[ComplexType]
public class CounterpartyAccount
{
    public string? Name { get; set; }
    public string? Name2 { get; set; }
    public string? Country { get; set; }
    public string? BankCode { get; set; }
    public string? Number { get; set; }
    public string? Bic { get; set; }
    public string? Iban { get; set; }
}

[ComplexType]
public class DbBankAccountTransactionFinalData
{
    public required DateOnly Date { get; set; }
    public string Purpose { get; set; } = "";
    public string Name { get; set; } = "";
    public string BankCode { get; set; } = "";
    public string AccountNumber { get; set; } = "";
    public string Iban { get; set; } = "";
    public string Bic { get; set; } = "";
    public decimal Amount { get; set; }
    public int? CategoryId { get; set; }
    public string EndToEndReference { get; set; } = "";
    public string CustomerReference { get; set; } = "";
    public string MandateReference { get; set; } = "";
    public string CreditorIdentifier { get; set; } = "";
    public string OriginatorIdentifier { get; set; } = "";
    public string AlternateInitiator { get; set; } = "";
    public string AlternateReceiver { get; set; } = "";
    public PaymentProcessor PaymentProcessor { get; set; } = PaymentProcessor.None;
    public TransactionType TransactionType { get; set; } = TransactionType.External;

    public static DbBankAccountTransactionFinalData Default => new()
    {
        AccountNumber = "",
        AlternateInitiator = "",
        Date = default,
        Purpose = "",
        Name = "",
        BankCode = "",
        Iban = "",
        Bic = "",
        Amount = 0,
        EndToEndReference = "",
        CustomerReference = "",
        MandateReference = "",
        CreditorIdentifier = "",
        OriginatorIdentifier = "",
        AlternateReceiver = "",
        PaymentProcessor = PaymentProcessor.None,
        TransactionType = TransactionType.External
    };
}

public enum PaymentProcessor
{
    None = 0,
    Paypal = 1
}

public enum TransactionType
{
    External = 0,
    Transfer = 1,
    Investment = 2,
    Refund = 3
}

[Table("Stocks")]
public class DbStock
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string? Symbol { get; set; }
    public DateTimeOffset? LastImportDaily { get; set; }
    public string? LastImportErrorDaily { get; set; }
    public DateTimeOffset? LastImport5Min { get; set; }
    public string? LastImportError5Min { get; set; }
}

[Table("StockPrices")]
public class DbStockPrice
{
    public int Id { get; set; }
    public required DbStock Stock { get; set; }
    public required DateTimeOffset Timestamp { get; set; }
    public required StockPriceInterval Interval { get; set; }
    public required decimal Open { get; set; }
    public required decimal Close { get; set; }
    public required decimal High { get; set; }
    public required decimal Low { get; set; }
    public required int Volume { get; set; }
}

[Table("StockTransactions")]
public class DbStockTransaction
{
    public int Id { get; set; }
    public required DbStock Stock { get; set; }
    public required DateOnly Date { get; set; }
    public required decimal Amount { get; set; }
    public required decimal Price { get; set; }
}

[Table("Categories")]
public class DbCategory
{
    public int Id { get; set; }
    public int? ParentId { get; set; }
    public required string Name { get; set; }
}

[Table("Rules")]
public class DbRule
{
    public int Id { get; set; }
    public int SortIndex { get; set; }
    public required string Name { get; set; }
    public required string OriginalCode { get; set; }
    public required string CompiledCode { get; set; }
    public required string SourceMap { get; set; }
    public bool HasSyntaxIssues { get; set; }
    public string? RuntimeError { get; set; }
}

[Table("GMailIntegrations")]
public class DbGMailIntegration
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string AccessToken { get; set; }
    public required string RefreshToken { get; set; }
    public required DateTimeOffset ExpiresAt { get; set; }
}

[Table("MonitoredEmailAddresses")]
public class DbMonitoredEmailAddress
{
    public int Id { get; set; }
    public required string EmailAddress { get; set; }
}

[Table("EmailSyncStatus")]
public class DbEmailSyncStatus
{
    public int Id { get; set; }
    public required DbGMailIntegration GMailAccount { get; set; }
    public required DbMonitoredEmailAddress MonitoredAddress { get; set; }
    public DateTimeOffset LastSyncTimestamp { get; set; }
}

[Table("EmailSyncJobs")]
public class DbEmailSyncJob
{
    public int Id { get; set; }
    public required DbGMailIntegration GMailAccount { get; set; }
    public required DateTimeOffset StartedAt { get; set; }
    public required DateTimeOffset FinishedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public required int ImportedEmailCount { get; set; }
}

[Table("ImportedEmails")]
public class DbImportedEmail
{
    public int Id { get; set; }
    public required DbGMailIntegration GMailAccount { get; set; }
    public required DbMonitoredEmailAddress MonitoredAddress { get; set; }
    public required string MessageId { get; set; }
    public required DateTimeOffset InternalDate { get; set; }
    public required string FromAddress { get; set; }
    public required string Subject { get; set; }
    public required string Body { get; set; }
    public required DateTimeOffset ImportedAt { get; set; }
    public DbExtractedEmailData? ProcessedData { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    public string? ProcessingError { get; set; }
    public int ProcessingAttempts { get; set; }
}

public enum StockPriceInterval
{
    Daily = 1440,
    FiveMinutes = 5
}

public class DbExtractedEmailData
{
    public string? RecipientName { get; set; }
    public string? Merchant { get; set; }
    public DateTimeOffset? TransactionTimestamp { get; set; }
    public string? OrderNumber { get; set; }
    public decimal? Tax { get; set; }
    public decimal? TotalAmount { get; set; }
    public string? PaymentMethod { get; set; }
    public string? AccountNumber { get; set; }
    public string? TransactionCode { get; set; }
    public List<DbExtractedEmailItem> Items { get; set; } = new();
}

public class DbExtractedEmailItem
{
    public int Id { get; set; }
    public string? FullName { get; set; }
    public string? ShortName { get; set; }
    public decimal? SubTotal { get; set; }
}

[Table("InflationData")]
public class DbInflationData
{
    public int Id { get; set; }
    public required int Year { get; set; }
    public required int Month { get; set; }
    public required decimal IndexValue { get; set; }
    public DateTimeOffset? ImportedAt { get; set; }
}

[Table("Simulations")]
public class DbSimulation
{
    public int Id { get; set; }
    public required string Name { get; set; }
}

[Table("SimulationRevisions")]
public class DbSimulationRevision
{
    public int Id { get; set; }
    public required DbSimulation Simulation { get; set; }
    public required DateTimeOffset CreatedAt { get; set; }
    public required string OriginalCode { get; set; }
    public required string CompiledCode { get; set; }
    public required string SourceMap { get; set; }
    public DateTimeOffset? LastRunAt { get; set; }
}

[Table("SimulationLogs")]
public class DbSimulationLog
{
    public int Id { get; set; }
    public required DbSimulationRevision Revision { get; set; }
    public required string Message { get; set; }
    public bool IsError { get; set; }
}

[Table("SimulationTransactions")]
public class DbSimulationTransaction
{
    public int Id { get; set; }
    public required DbSimulationRevision Revision { get; set; }
    public required DateOnly Date { get; set; }
    public required string Title { get; set; }
    public required decimal Balance { get; set; }
    public required decimal Amount { get; set; }
}

[Table("SimulationDaySummaries")]
public class DbSimulationDaySummary
{
    public int Id { get; set; }
    public required DbSimulationRevision Revision { get; set; }
    public required DateOnly Date { get; set; }
    public required decimal Balance { get; set; }
    public required decimal Amount { get; set; }
    public required decimal TotalStockValue { get; set; }
}

[Table("UpdateLogs")]
public class DbUpdateLog
{
    public int Id { get; set; }
    public required DateTimeOffset CreatedAt { get; set; }
    public required string Log { get; set; }
}

[Table("ConfigEntries")]
public class DbConfigEntry
{
    public int Id { get; set; }
    public required string Key { get; set; }
    public required string Value { get; set; }
    public required string Type { get; set; }
}