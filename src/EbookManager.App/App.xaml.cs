using EbookManager.Application.Books;
using EbookManager.Application.Importing;
using EbookManager.Application.Metadata;
using EbookManager.App.Services;
using EbookManager.App.Views;
using EbookManager.Domain.Abstractions;
using EbookManager.Domain.Libraries;
using EbookManager.Infrastructure.Files;
using EbookManager.Infrastructure.Metadata;
using EbookManager.Infrastructure.Persistence;
using EbookManager.Infrastructure.Persistence.Repositories;
using EbookManager.Infrastructure.Settings;
using EbookManager.Libraries;
using EbookManager.Presentation.Abstractions;
using EbookManager.Presentation.Importing;
using EbookManager.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Syncfusion.Licensing;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Reflection;

namespace EbookManager.App;

public partial class App : System.Windows.Application
{
    private ServiceProvider? serviceProvider;

    public App()
    {
    }

    protected override async void OnStartup(System.Windows.StartupEventArgs e)
    {
        base.OnStartup(e);
        Splash? splash = null;

        try
        {
            RegisterSyncfusionLicense();
            serviceProvider = BuildServiceProvider();

            await serviceProvider.GetRequiredService<LocalizationService>()
                .ApplySavedCultureAsync(CancellationToken.None);
            await serviceProvider.GetRequiredService<ThemeService>()
                .ApplySavedThemeAsync(CancellationToken.None);

            var localizationService = serviceProvider.GetRequiredService<LocalizationService>();
            splash = new Splash(
                localizationService.GetString("SplashSubtitle"),
                string.Format(
                    CultureInfo.CurrentCulture,
                    localizationService.GetString("SplashVersionFormat"),
                    GetVersionNumber()),
                localizationService.GetString("SplashStarting"));
            splash.Show();
            await System.Windows.Threading.Dispatcher.Yield();

            var startupService = serviceProvider.GetRequiredService<AppStartupService>();
            var storageMigrationProgress = new Progress<LibraryStorageMigrationProgress>(snapshot =>
                splash.ShowStorageMigrationProgress(
                    localizationService.GetString("StorageMigrationStatus"),
                    snapshot.ProcessedCount,
                    snapshot.TotalCount));
            await startupService.InitializeAsync(storageMigrationProgress, CancellationToken.None);

            var mainWindow = serviceProvider.GetRequiredService<MainWindow>();
            splash.BindLibraryProgress(
                mainWindow.ViewModel,
                localizationService.GetString("LoadingLibrary"));
            await mainWindow.LoadInitialLibraryAsync();

#if SAGA_TEST_RELEASE
            mainWindow.Title += " (Test)";
#endif
            MainWindow = mainWindow;
            MainWindow.Show();
            splash.CloseSplash();
        }
        catch (Exception exception)
        {
            splash?.CloseSplash();
            var localizationService = serviceProvider?.GetService<LocalizationService>();
            var message = exception is LibraryStorageMigrationException migrationException &&
                localizationService is not null
                ? string.Format(
                    CultureInfo.CurrentCulture,
                    localizationService.GetString("StorageMigrationFailedMessage"),
                    migrationException.Path)
                : exception.Message;
            System.Windows.MessageBox.Show(
                message,
                localizationService?.GetString("StartupFailedTitle") ?? "Ebook Manager startup failed",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    protected override void OnExit(System.Windows.ExitEventArgs e)
    {
        serviceProvider?.Dispose();
        serviceProvider = null;
        base.OnExit(e);
    }

    private static ServiceProvider BuildServiceProvider()
    {
        var services = new ServiceCollection();

#if SAGA_TEST_RELEASE
        // The release verifier uses a disposable, isolated Windows profile directory.
        var settings = Guid.TryParseExact(Environment.GetEnvironmentVariable("SAGA_VERIFY_ID"), "N", out var id)
            ? Path.Combine(Path.GetTempPath(), $"Saga-{id:N}")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Saga-Test");
        services.AddSingleton<IAppSettingsStore>(new JsonAppSettingsStore(settings));
#else
        services.AddSingleton<IAppSettingsStore, JsonAppSettingsStore>();
#endif
        services.AddSingleton<CurrentLibrary>();
        services.AddSingleton<LibraryDbContextFactory>();
        services.AddSingleton<ILibraryStorageMigrator, LibraryStorageMigrator>();
        services.AddSingleton<ILibraryDatabaseInitializer, LibraryDatabaseInitializer>();
        services.AddSingleton<LibraryService>();
        services.AddSingleton<AppStartupService>();
        services.AddSingleton<LocalizationService>();
        services.AddSingleton<ThemeService>();
        services.AddSingleton<DeleteConfirmationService>();
        services.AddSingleton<ILibraryPerformanceReporter, LibraryPerformanceReporter>();
        services.AddSingleton<IUserInteractionService, UserInteractionService>();
        services.AddSingleton<DirectoryScanner>();
        services.AddSingleton<IFileHasher, Sha256FileHasher>();
        services.AddSingleton<IMetadataSidecarStore, JsonMetadataSidecarStore>();
        services.AddSingleton<IImportExceptionClassifier, SqliteImportExceptionClassifier>();
        services.AddSingleton<IMetadataAdapter, FallbackMetadataAdapter>();
        services.AddSingleton<IMetadataAdapter, EpubMetadataAdapter>();
        services.AddSingleton<IMetadataAdapter, CbzMetadataAdapter>();
        services.AddSingleton<IMetadataAdapterResolver, MetadataAdapterResolver>();
        services.AddSingleton<CalibreOpfMetadataSidecarStore>();
        services.AddSingleton<IExternalCustomMetadataReader, CalibreCustomMetadataReader>();
        services.AddSingleton<IMetadataSourceResolver, MetadataSourceResolver>();
        services.AddSingleton<BookSearchService>();
        services.AddSingleton<DuplicateCandidateService>();
        services.AddSingleton<DuplicateMergeService>();
        services.AddSingleton<CurrentLibraryFileStore>();
        services.AddSingleton<ILibraryFileStore>(provider => provider.GetRequiredService<CurrentLibraryFileStore>());
        services.AddSingleton<IBookCoverStore>(provider => provider.GetRequiredService<CurrentLibraryFileStore>());
        services.AddSingleton<BookFileExportService>();
        services.AddSingleton<IBookFileInteractionService, BookFileInteractionService>();
        services.AddSingleton<CurrentLibraryBookRepository>();
        services.AddSingleton<IBookRepository>(provider => provider.GetRequiredService<CurrentLibraryBookRepository>());
        services.AddSingleton<IDuplicateExclusionRepository>(provider => provider.GetRequiredService<CurrentLibraryBookRepository>());
        services.AddSingleton<IMetadataQualityExclusionRepository>(provider => provider.GetRequiredService<CurrentLibraryBookRepository>());
        services.AddSingleton<ICustomMetadataRepository, CurrentLibraryCustomMetadataRepository>();
        services.AddSingleton<IImportRepository, CurrentLibraryImportRepository>();
        services.AddTransient<BookService>();
        services.AddTransient<IMetadataQualityAuthorRepairService, MetadataQualityAuthorRepairService>();
        services.AddTransient<IMetadataQualityLanguageRepairService, MetadataQualityLanguageRepairService>();
        services.AddTransient<IMetadataQualitySeriesRepairService, MetadataQualitySeriesRepairService>();
        services.AddTransient<IMetadataQualityTitleAuthorRepairService, MetadataQualityTitleAuthorRepairService>();
        services.AddTransient<IMetadataQualityTagRepairService, MetadataQualityTagRepairService>();
        services.AddSingleton(_ => CreateBookCoverHttpClient());
        services.AddSingleton<IBookCoverImageValidator, WpfBookCoverImageValidator>();
        services.AddSingleton<OpenLibraryBookCoverSearchService>();
        services.AddSingleton<GoogleBooksBookCoverSource>();
        services.AddSingleton<SagaGeneratedBookCoverSource>();
        services.AddSingleton<IBookCoverSearchService>(provider => new CompositeBookCoverSearchService(
            [
                provider.GetRequiredService<GoogleBooksBookCoverSource>(),
                provider.GetRequiredService<OpenLibraryBookCoverSearchService>()
            ],
            provider.GetRequiredService<SagaGeneratedBookCoverSource>()));
        services.AddTransient<IMetadataQualityCoverRepairService, MetadataQualityCoverRepairService>();
        services.AddTransient<IBookCoverUpdateService, BookCoverUpdateService>();
        services.AddSingleton<ImportService>();
        services.AddSingleton<IImportRunner>(provider => provider.GetRequiredService<ImportService>());
        services.AddSingleton<ImportJobViewModel>();
        services.AddSingleton<IImportAgent, ImportAgent>();
        services.AddTransient(provider => new BookDetailsViewModel(
            provider.GetRequiredService<BookService>(),
            provider.GetRequiredService<BookFileExportService>(),
            provider.GetRequiredService<IBookFileInteractionService>(),
            provider.GetRequiredService<ICustomMetadataRepository>(),
            provider.GetRequiredService<IBookCoverSearchService>(),
            provider.GetRequiredService<IUserInteractionService>().ShowMetadataQualityCoverSearchAsync,
            provider.GetRequiredService<IBookCoverUpdateService>(),
            provider.GetRequiredService<LocalizationService>().GetString));
        services.AddTransient(provider => new LibraryViewModel(
            provider.GetRequiredService<IBookRepository>(),
            provider.GetRequiredService<BookSearchService>(),
            provider.GetRequiredService<BookDetailsViewModel>(),
            provider.GetRequiredService<IUserInteractionService>(),
            provider.GetRequiredService<DuplicateCandidateService>(),
            provider.GetRequiredService<DuplicateMergeService>(),
            provider.GetRequiredService<BookService>(),
            provider.GetService<ImportService>(),
            provider.GetService<IImportAgent>(),
            provider.GetService<IImportRepository>(),
            provider.GetRequiredService<ICustomMetadataRepository>(),
            provider.GetRequiredService<IDuplicateExclusionRepository>(),
            provider.GetRequiredService<IMetadataQualityExclusionRepository>(),
            provider.GetRequiredService<IMetadataQualityAuthorRepairService>(),
            provider.GetRequiredService<IMetadataQualityLanguageRepairService>(),
            provider.GetRequiredService<IMetadataQualitySeriesRepairService>(),
            provider.GetRequiredService<IMetadataQualityTitleAuthorRepairService>(),
            provider.GetService<LibraryService>(),
            provider.GetService<CurrentLibrary>(),
            provider.GetService<ILibraryDatabaseInitializer>(),
            provider.GetService<DirectoryScanner>(),
            provider.GetRequiredService<IAppSettingsStore>(),
            provider.GetRequiredService<ILibraryPerformanceReporter>(),
            provider.GetRequiredService<LocalizationService>().GetString,
            provider.GetRequiredService<IBookCoverSearchService>(),
            provider.GetRequiredService<IMetadataQualityCoverRepairService>(),
            metadataQualityTagRepairService: provider.GetRequiredService<IMetadataQualityTagRepairService>()));
        services.AddTransient<SettingsViewModel>();
        services.AddSingleton<MainWindow>();

        return services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateOnBuild = true,
                ValidateScopes = true
            });
    }

    private static HttpClient CreateBookCoverHttpClient()
    {
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = false,
            AutomaticDecompression = System.Net.DecompressionMethods.GZip |
                System.Net.DecompressionMethods.Deflate
        };
        return new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(15)
        };
    }

    private static void RegisterSyncfusionLicense()
    {
#if SAGA_TEST_RELEASE
        using var resource = typeof(App).Assembly.GetManifestResourceStream("Saga.Registration")
            ?? throw new InvalidOperationException("Missing Syncfusion registration.");
        using var reader = new StreamReader(resource);
        SyncfusionLicenseProvider.RegisterLicense(reader.ReadToEnd().Trim());
        if (!SyncfusionLicenseProvider.ValidateLicense(Syncfusion.Licensing.Platform.WPF, out _))
            throw new InvalidOperationException("Invalid Syncfusion registration.");
#else
        var licenseKey = SyncfusionLicenseKeyResolver.ResolveFromEnvironmentAndLocalFiles();
        if (string.IsNullOrWhiteSpace(licenseKey))
        {
            return;
        }

        SyncfusionLicenseProvider.RegisterLicense(licenseKey);
#endif
    }

    private static string GetVersionNumber()
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        return version?.ToString() ?? "-";
    }
}
