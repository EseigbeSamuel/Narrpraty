using Narrpraty.ViewModels;

namespace Narrpraty.Services;

/// <summary>
/// AOT-safe composition root for services and ViewModels.
/// </summary>
public sealed class ServiceContainer
{
    public JsonPersistenceService PersistenceService { get; }
    public InMemoryPropertyRepository Repository { get; }
    public NavigationService NavigationService { get; }

    public ServiceContainer()
    {
        PersistenceService = new JsonPersistenceService();
        Repository = new InMemoryPropertyRepository(PersistenceService);
        NavigationService = new NavigationService();
    }

    public MainViewModel CreateMainViewModel() => new(Repository, NavigationService);
}
