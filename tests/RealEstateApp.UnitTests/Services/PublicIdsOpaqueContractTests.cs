using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using RealEstateApp.Core.Application.DTOs.Property;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.ViewModels.Agent;
using RealEstateApp.Core.Application.ViewModels.Appointment;
using RealEstateApp.Core.Application.ViewModels.Commission;
using RealEstateApp.Core.Application.ViewModels.Document;
using RealEstateApp.Core.Application.ViewModels.Favorite;
using RealEstateApp.Core.Application.ViewModels.LeadPipeline;
using RealEstateApp.Core.Application.ViewModels.Offer;
using RealEstateApp.Core.Application.ViewModels.Property;
using RealEstateApp.Core.Application.ViewModels.Subscription;
using RealEstateApp.Core.Domain.Common;
using RealEstateApp.Core.Domain.Constants;
using RealEstateApp.Core.Domain.Entities;
using RealEstateApp.Infrastructure.Persistence.Contexts;
using RealEstateApp.Infrastructure.Persistence.Migrations;
using RealEstateApp.Infrastructure.Persistence.Services;
using RealEstateApp.Presentation.WebApi.Controllers.v1;
using Xunit;

namespace RealEstateApp.UnitTests.Services
{
    /// <summary>
    /// Pruebas TDD (Fase Red) para Fase 2.2: Identificadores Públicos Opacos (UUIDv7).
    /// Cubre IHasPublicId en las 8 entidades de dominio, persistencia en ApplicationDbContext/PostgreSQL,
    /// IPublicIdResolver/PublicIdResolver, rutas REST con :guid y serialización JSON sin exponer IDs enteros.
    /// </summary>
    public class PublicIdsOpaqueContractTests : IDisposable
    {
        private static readonly Type[] OpaqueEntityTypes =
        {
            typeof(Property),
            typeof(Offer),
            typeof(PropertyAppointment),
            typeof(PropertyDocument),
            typeof(Commission),
            typeof(AgentVerification),
            typeof(LeadPipeline),
            typeof(SubscriptionPlan)
        };

        private static readonly JsonSerializerOptions CamelCaseJsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly ApplicationDbContext _dbContext;

        public PublicIdsOpaqueContractTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _dbContext = new ApplicationDbContext(options);
        }

        public void Dispose()
        {
            _dbContext.Dispose();
        }

        private static IHasPublicId[] CreateAllOpaqueEntities(Guid? overridePublicId = null)
        {
            var entities = new IHasPublicId[]
            {
                new Property
                {
                    Name = "Villa Opaque",
                    Code = "OPQ001",
                    Price = 5_000_000m,
                    PriceInDOP = 5_000_000m,
                    Currency = CurrencyConstants.DOP,
                    AgentId = "agent-1"
                },
                new Offer
                {
                    PropertyId = 1,
                    ClienteId = "client-1",
                    MontoOfertado = 4_500_000m,
                    FechaOferta = DateTime.UtcNow
                },
                new PropertyAppointment
                {
                    PropertyId = 1,
                    ClienteId = "client-1",
                    AgentId = "agent-1",
                    AppointmentDate = DateTime.UtcNow.AddDays(2),
                    Notes = "Visita técnica"
                },
                new PropertyDocument
                {
                    PropertyId = 1,
                    DocumentType = DocumentTypeConstants.ContratoVenta,
                    UploadedBy = "agent-1",
                    OriginalFileName = "contrato.pdf",
                    FileUrl = "property-documents/contrato.pdf"
                },
                new Commission
                {
                    AgentId = "agent-1",
                    PropertyId = 1,
                    OfferId = 1,
                    Rate = 5m,
                    Amount = 225_000m
                },
                new AgentVerification
                {
                    AgentId = "agent-1",
                    Cedula = "402-0000000-1"
                },
                new LeadPipeline
                {
                    AgentId = "agent-1",
                    LeadName = "Laura Gómez",
                    LeadEmail = "laura@example.com",
                    LeadPhone = "809-555-0199",
                    Priority = "High",
                    EstimatedBudget = 4_000_000m
                },
                new SubscriptionPlan
                {
                    Name = "Plan Pro",
                    Description = "Plan profesional",
                    MonthlyPrice = 49.99m,
                    MaxActiveProperties = 15,
                    MaxFeaturedProperties = 3,
                    CommissionPercentage = 4m,
                    IsActive = true
                }
            };

            if (overridePublicId.HasValue)
            {
                foreach (var entity in entities)
                {
                    entity.PublicId = overridePublicId.Value;
                }
            }

            return entities;
        }

        // ==================== a) Dominio (IHasPublicId y UUIDv7) ====================

        [Fact]
        public void DomainEntities_ShouldImplementIHasPublicIdAndGenerateUuidV7_WhenInstantiated()
        {
            // Arrange & Act
            var entities = CreateAllOpaqueEntities();

            // Assert
            entities.Should().HaveCount(8);
            foreach (var entityType in OpaqueEntityTypes)
            {
                entityType.Should().Implement<IHasPublicId>();
            }

            foreach (var entity in entities)
            {
                entity.PublicId.Should().NotBe(Guid.Empty);
                entity.PublicId.Version.Should().Be(7);
            }
        }

        [Fact]
        public void DomainEntities_ShouldGenerateUniquePublicIds_WhenInstantiatedConsecutively()
        {
            // Arrange & Act
            var firstBatch = CreateAllOpaqueEntities();
            var secondBatch = CreateAllOpaqueEntities();

            // Assert
            for (var i = 0; i < firstBatch.Length; i++)
            {
                firstBatch[i].PublicId.Should().NotBe(secondBatch[i].PublicId);
            }
        }

        // ==================== b) Persistencia (ApplicationDbContext + EF Model + PostgresSchemaSynchronizer) ====================

        [Fact]
        public async Task SaveChangesAsync_ShouldAssignUuidV7Automatically_WhenEntitiesHaveEmptyPublicId()
        {
            // Arrange
            var entities = CreateAllOpaqueEntities(overridePublicId: Guid.Empty);
            foreach (var entity in entities)
            {
                _dbContext.Add(entity);
            }

            // Act
            await _dbContext.SaveChangesAsync();

            // Assert
            foreach (var entity in entities)
            {
                entity.PublicId.Should().NotBe(Guid.Empty);
                entity.PublicId.Version.Should().Be(7);
            }
        }

        [Fact]
        public async Task SaveChangesAsync_ShouldPreserveExistingPublicId_WhenEntityAlreadyHasValidUuidV7()
        {
            // Arrange
            var expectedPublicId = Guid.CreateVersion7();
            var property = new Property
            {
                PublicId = expectedPublicId,
                Name = "Penthouse Naco",
                Code = "PHN001",
                Price = 12_000_000m,
                PriceInDOP = 12_000_000m,
                Currency = CurrencyConstants.DOP,
                AgentId = "agent-1"
            };
            await _dbContext.Properties.AddAsync(property);

            // Act
            await _dbContext.SaveChangesAsync();

            // Assert
            property.PublicId.Should().Be(expectedPublicId);
        }

        [Fact]
        public void ApplicationDbContextModel_ShouldDefineNonNullableUniquePublicId_ForAllEightEntities()
        {
            // Arrange
            var npgsqlOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql("Host=localhost;Database=ModelCheckOnly;Username=test;Password=test")
                .Options;
            using var npgsqlContext = new ApplicationDbContext(npgsqlOptions);

            // Act & Assert
            foreach (var context in new[] { _dbContext, npgsqlContext })
            {
                foreach (var entityType in OpaqueEntityTypes)
                {
                    var efEntityType = context.Model.FindEntityType(entityType);
                    efEntityType.Should().NotBeNull($"la entidad {entityType.Name} debe estar registrada en el modelo");

                    var publicIdProperty = efEntityType!.FindProperty(nameof(IHasPublicId.PublicId));
                    publicIdProperty.Should().NotBeNull($"la entidad {entityType.Name} debe mapear PublicId");
                    publicIdProperty!.ClrType.Should().Be(typeof(Guid));
                    publicIdProperty.IsNullable.Should().BeFalse($"PublicId en {entityType.Name} debe ser NOT NULL");

                    var uniqueIndex = efEntityType.GetIndexes()
                        .FirstOrDefault(i => i.IsUnique && i.Properties.Any(p => p.Name == nameof(IHasPublicId.PublicId)));
                    uniqueIndex.Should().NotBeNull($"PublicId en {entityType.Name} debe tener un índice único");
                }
            }
        }

        [Fact]
        public async Task PostgresSchemaSynchronizer_EnsurePhase2SchemaAsync_ShouldExistAndRunIdempotentlyWithoutPostgres()
        {
            // Arrange
            var method = typeof(PostgresSchemaSynchronizer).GetMethod(
                nameof(PostgresSchemaSynchronizer.EnsurePhase2SchemaAsync),
                BindingFlags.Public | BindingFlags.Static);

            // Assert contract
            method.Should().NotBeNull();
            method!.ReturnType.Should().Be(typeof(Task));
            var parameters = method.GetParameters();
            parameters.Should().HaveCount(2);
            parameters[0].ParameterType.Should().Be(typeof(ApplicationDbContext));
            parameters[1].ParameterType.Should().Be(typeof(CancellationToken));

            // Act
            Func<Task> act = () => PostgresSchemaSynchronizer.EnsurePhase2SchemaAsync(_dbContext);

            // Assert
            await act.Should().NotThrowAsync();
        }

        // ==================== c) IPublicIdResolver / PublicIdResolver ====================

        [Fact]
        public void PublicIdResolver_ShouldImplementExpectedInterfaceSignature()
        {
            // Arrange & Act
            typeof(PublicIdResolver).Should().Implement<IPublicIdResolver>();
            var method = typeof(IPublicIdResolver).GetMethod(nameof(IPublicIdResolver.ResolveIdAsync));

            // Assert
            method.Should().NotBeNull();
            method!.IsGenericMethodDefinition.Should().BeTrue();
            var genericArguments = method.GetGenericArguments();
            genericArguments.Should().HaveCount(1);
            var constraints = genericArguments[0].GetGenericParameterConstraints();
            constraints.Should().Contain(typeof(AuditableBaseEntity));
            constraints.Should().Contain(typeof(IHasPublicId));

            var parameters = method.GetParameters();
            parameters.Should().HaveCount(2);
            parameters[0].ParameterType.Should().Be(typeof(Guid));
            parameters[1].ParameterType.Should().Be(typeof(CancellationToken));
            method.ReturnType.Should().Be(typeof(Task<int?>));
        }

        [Fact]
        public async Task ResolveIdAsync_ShouldReturnNull_WhenPublicIdIsEmpty()
        {
            // Arrange
            var property = new Property
            {
                Name = "Casa Vacía",
                Code = "CSV001",
                Price = 2_000_000m,
                PriceInDOP = 2_000_000m,
                Currency = CurrencyConstants.DOP,
                AgentId = "agent-1"
            };
            await _dbContext.Properties.AddAsync(property);
            await _dbContext.SaveChangesAsync();

            IPublicIdResolver resolver = new PublicIdResolver(_dbContext);

            // Act
            var resolvedId = await resolver.ResolveIdAsync<Property>(Guid.Empty);

            // Assert
            resolvedId.Should().BeNull();
        }

        [Fact]
        public async Task ResolveIdAsync_ShouldReturnNull_WhenPublicIdDoesNotExist()
        {
            // Arrange
            IPublicIdResolver resolver = new PublicIdResolver(_dbContext);
            var nonExistentPublicId = Guid.CreateVersion7();

            // Act
            var resolvedId = await resolver.ResolveIdAsync<Property>(nonExistentPublicId);

            // Assert
            resolvedId.Should().BeNull();
        }

        [Fact]
        public async Task ResolveIdAsync_ShouldReturnExactInternalId_WhenEntityWithPublicIdExists()
        {
            // Arrange
            var property = new Property
            {
                Name = "Torre Azul",
                Code = "TAZ001",
                Price = 7_500_000m,
                PriceInDOP = 7_500_000m,
                Currency = CurrencyConstants.DOP,
                AgentId = "agent-1"
            };
            await _dbContext.Properties.AddAsync(property);
            await _dbContext.SaveChangesAsync();

            var offer = new Offer
            {
                PropertyId = property.Id,
                ClienteId = "client-1",
                MontoOfertado = 7_000_000m,
                FechaOferta = DateTime.UtcNow
            };
            var document = new PropertyDocument
            {
                PropertyId = property.Id,
                DocumentType = DocumentTypeConstants.Titulo,
                UploadedBy = "agent-1",
                OriginalFileName = "titulo.pdf",
                FileUrl = "property-documents/titulo.pdf"
            };
            var plan = new SubscriptionPlan
            {
                Name = "Enterprise",
                Description = "Plan Empresarial",
                MonthlyPrice = 149.99m,
                MaxActiveProperties = 100,
                MaxFeaturedProperties = 20,
                CommissionPercentage = 3m,
                IsActive = true
            };

            await _dbContext.Offers.AddAsync(offer);
            await _dbContext.PropertyDocuments.AddAsync(document);
            await _dbContext.SubscriptionPlans.AddAsync(plan);
            await _dbContext.SaveChangesAsync();

            IPublicIdResolver resolver = new PublicIdResolver(_dbContext);

            // Act
            var resolvedPropertyId = await resolver.ResolveIdAsync<Property>(property.PublicId);
            var resolvedOfferId = await resolver.ResolveIdAsync<Offer>(offer.PublicId);
            var resolvedDocumentId = await resolver.ResolveIdAsync<PropertyDocument>(document.PublicId);
            var resolvedPlanId = await resolver.ResolveIdAsync<SubscriptionPlan>(plan.PublicId);
            var crossEntityLookup = await resolver.ResolveIdAsync<Offer>(property.PublicId);

            // Assert
            resolvedPropertyId.Should().Be(property.Id);
            resolvedOfferId.Should().Be(offer.Id);
            resolvedDocumentId.Should().Be(document.Id);
            resolvedPlanId.Should().Be(plan.Id);
            crossEntityLookup.Should().BeNull();
        }

        // ==================== d) Rutas REST Públicas (sin :int ni IDs secuenciales) ====================

        [Fact]
        public void PublicRestControllers_ShouldUseGuidPublicIdRoutesAndNeverExposeSequentialIntRoutes()
        {
            // Arrange
            var targetControllers = new[]
            {
                typeof(PropertiesController),
                typeof(DocumentsController),
                typeof(OffersController),
                typeof(AppointmentsController),
                typeof(CommissionsController),
                typeof(VerificationsController),
                typeof(LeadsController),
                typeof(SubscriptionsController),
                typeof(OwnersController),
                typeof(FavoritesController),
                typeof(ValuationController)
            };

            var forbiddenIntPlaceholderRegex = new Regex(
                @"\{(?:id|documentId|commissionId|planId|propertyId|offerId|appointmentId|verificationId|leadId)(?::(?!guid\b)[^}]*)?\}",
                RegexOptions.IgnoreCase | RegexOptions.Compiled);

            var validPublicIdGuidRegex = new Regex(
                @"\{[a-zA-Z]*publicId:guid\}",
                RegexOptions.IgnoreCase | RegexOptions.Compiled);

            // Act & Assert
            foreach (var controller in targetControllers)
            {
                var actionMethods = controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                var templates = actionMethods
                    .SelectMany(m => m.GetCustomAttributes<HttpMethodAttribute>(inherit: true)
                        .Select(a => a.Template)
                        .Concat(m.GetCustomAttributes<RouteAttribute>(inherit: true).Select(r => r.Template)))
                    .Where(t => !string.IsNullOrWhiteSpace(t))
                    .Select(t => t!)
                    .ToList();

                foreach (var template in templates)
                {
                    template.Should().NotContainEquivalentOf(
                        ":int}",
                        $"el controlador {controller.Name} no debe exponer rutas con :int}} ({template})");

                    forbiddenIntPlaceholderRegex.IsMatch(template).Should().BeFalse(
                        $"el controlador {controller.Name} no debe exponer placeholders secuenciales sin :guid ({template})");
                }

                templates.Should().Contain(
                    t => validPublicIdGuidRegex.IsMatch(t),
                    $"el controlador {controller.Name} debe definir rutas con {{publicId:guid}} o {{*PublicId:guid}}");
            }
        }

        // ==================== e) Serialización JSON sin exponer "id" entero ====================

        [Fact]
        public void PublicContracts_ShouldSerializePublicIdAndNeverExposeInternalIntIds()
        {
            // Arrange
            var expectedPublicId = Guid.CreateVersion7();
            var expectedPropertyPublicId = Guid.CreateVersion7();
            var expectedOfferPublicId = Guid.CreateVersion7();

            var payloads = new object[]
            {
                new PropertyDto
                {
                    Id = 101,
                    PublicId = expectedPublicId,
                    Name = "Residencia Bella Vista",
                    Code = "RBV001",
                    Price = 9_500_000m
                },
                new PropertyViewModel
                {
                    Id = 102,
                    PublicId = expectedPublicId,
                    Name = "Apartamento Evaristo Morales",
                    Code = "AEM002",
                    Price = 6_200_000m
                },
                new PropertyDocumentViewModel
                {
                    Id = 103,
                    PublicId = expectedPublicId,
                    PropertyId = 102,
                    PropertyPublicId = expectedPropertyPublicId,
                    OriginalFileName = "deslinde.pdf"
                },
                new OfferViewModel
                {
                    Id = 104,
                    PublicId = expectedPublicId,
                    PropertyId = 102,
                    PropertyPublicId = expectedPropertyPublicId,
                    MontoOfertado = 6_000_000m
                },
                new AppointmentViewModel
                {
                    Id = 105,
                    PublicId = expectedPublicId,
                    PropertyId = 102,
                    PropertyPublicId = expectedPropertyPublicId
                },
                new CommissionViewModel
                {
                    Id = 106,
                    PublicId = expectedPublicId,
                    PropertyId = 102,
                    PropertyPublicId = expectedPropertyPublicId,
                    OfferId = 104,
                    OfferPublicId = expectedOfferPublicId,
                    Amount = 300_000m
                },
                new AgentVerificationViewModel
                {
                    Id = 107,
                    PublicId = expectedPublicId,
                    AgentId = "agent-1",
                    Cedula = "402-0000000-1"
                },
                new LeadPipelineDto
                {
                    Id = 108,
                    PublicId = expectedPublicId,
                    PropertyId = 102,
                    PropertyPublicId = expectedPropertyPublicId,
                    LeadName = "Pedro Martínez"
                },
                new SubscriptionPlanViewModel
                {
                    Id = 109,
                    PublicId = expectedPublicId,
                    Name = "Plan Élite",
                    MonthlyPrice = 99.99m
                },
                new FavoriteViewModel
                {
                    Id = 110,
                    PublicId = expectedPublicId,
                    PropertyId = 102,
                    PropertyPublicId = expectedPropertyPublicId,
                    ClienteId = "client-1"
                }
            };

            // Act & Assert
            foreach (var payload in payloads)
            {
                var typeName = payload.GetType().Name;
                var json = JsonSerializer.Serialize(payload, CamelCaseJsonOptions);
                using var document = JsonDocument.Parse(json);
                var root = document.RootElement;

                root.TryGetProperty("publicId", out var publicIdJson).Should().BeTrue(
                    $"{typeName} debe serializar la propiedad 'publicId'");
                publicIdJson.GetGuid().Should().Be(expectedPublicId);

                root.TryGetProperty("id", out _).Should().BeFalse(
                    $"{typeName} no debe serializar el entero interno 'id'");
                root.TryGetProperty("propertyId", out _).Should().BeFalse(
                    $"{typeName} no debe serializar el entero interno 'propertyId'");
                root.TryGetProperty("offerId", out _).Should().BeFalse(
                    $"{typeName} no debe serializar el entero interno 'offerId'");
            }
        }
    }
}
