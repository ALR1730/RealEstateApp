using System.Reflection;
using FluentAssertions;
using RealEstateApp.Core.Application;
using Xunit;

namespace RealEstateApp.UnitTests.Architecture;

public class CleanArchitectureDtoBoundariesTests
{
    private const string SolutionFileName = "RealEstateApp.slnx";
    private const string ForbiddenNamespaceFragment = ".ViewModels";
    private const string ForbiddenTypeSuffix = "ViewModel";

    [Fact]
    public void ApplicationAssembly_NoDebeContenerTiposEnNamespaceViewModels_CuandoSeInspeccionaPorReflexion()
    {
        // Arrange
        Assembly applicationAssembly = typeof(ServiceRegistration).Assembly;

        // Act
        List<string> violatingTypes = applicationAssembly
            .GetTypes()
            .Where(type => type.Namespace is not null
                           && type.Namespace.Contains(ForbiddenNamespaceFragment, StringComparison.OrdinalIgnoreCase))
            .Select(type => type.FullName ?? type.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        // Assert
        violatingTypes.Should().BeEmpty(
            "Core.Application no debe contener tipos cuyo Namespace incluya '.ViewModels' según la frontera limpia BETA");
    }

    [Fact]
    public void ApplicationAssembly_NoDebeContenerTiposConSufijoViewModel_CuandoSeInspeccionaPorReflexion()
    {
        // Arrange
        Assembly applicationAssembly = typeof(ServiceRegistration).Assembly;

        // Act
        List<string> violatingTypes = applicationAssembly
            .GetTypes()
            .Where(type => type.Name.EndsWith(ForbiddenTypeSuffix, StringComparison.OrdinalIgnoreCase))
            .Select(type => type.FullName ?? type.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        // Assert
        violatingTypes.Should().BeEmpty(
            "Core.Application no debe contener tipos cuyo Name termine en 'ViewModel' según la frontera limpia BETA");
    }

    [Fact]
    public void CoreApplicationDirectory_NoDebeExistirCarpetaViewModels_CuandoSeVerificaEstructuraDelRepositorio()
    {
        // Arrange
        string repositoryRoot = ResolveRepositoryRoot();
        string forbiddenViewModelsDirectory = Path.Combine(
            repositoryRoot,
            "src",
            "Core",
            "RealEstateApp.Core.Application",
            "ViewModels");

        // Act
        bool directoryExists = Directory.Exists(forbiddenViewModelsDirectory);

        // Assert
        directoryExists.Should().BeFalse(
            $"el directorio '{forbiddenViewModelsDirectory}' debe haberse eliminado de Core.Application");
    }

    private static string ResolveRepositoryRoot()
    {
        DirectoryInfo? currentDirectory = new(AppContext.BaseDirectory);

        while (currentDirectory is not null)
        {
            string candidateSolutionPath = Path.Combine(currentDirectory.FullName, SolutionFileName);
            if (File.Exists(candidateSolutionPath))
            {
                return currentDirectory.FullName;
            }

            currentDirectory = currentDirectory.Parent;
        }

        throw new InvalidOperationException(
            $"No se encontró '{SolutionFileName}' ascendiendo desde '{AppContext.BaseDirectory}'.");
    }
}
