using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using SportConnect.Application.DTOs.Admin;
using SportConnect.Core.Entities;
using SportConnect.Infrastructure.Persistence.Context;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Admin;
using SportConnect.Application.Services.Users;

namespace SportConnect.UnitTests.Wave2;

public class SportCategoryServiceTests
{
    [Fact]
    public async Task SportCategoryService_UsesIKeyedRepositoryWithIntKey_AcrossAllCrudOperations()
    {
        var cat1 = new SportCategory { Id = 1, Name = "Cầu lông", Color = "#111", Icon = "B", Status = true };
        var cat7 = new SportCategory { Id = 7, Name = "Pickleball", Color = "#00FFAA", Icon = "P", Status = true };
        SportCategory? addedEntity = null;

        var keyedRepoMock = new Mock<IKeyedRepository<SportCategory, int>>();
        keyedRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new[] { cat1, cat7 });
        keyedRepoMock.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(cat7);
        keyedRepoMock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((SportCategory?)null);
        keyedRepoMock.Setup(r => r.AddAsync(It.IsAny<SportCategory>()))
            .Callback<SportCategory>(c =>
            {
                c.Id = 10;
                addedEntity = c;
            })
            .Returns(Task.CompletedTask);

        var uowMock = new Mock<IUnitOfWork>();
        uowMock.Setup(u => u.KeyedRepository<SportCategory, int>()).Returns(keyedRepoMock.Object);
        uowMock.Setup(u => u.CompleteAsync()).ReturnsAsync(1);

        var service = new SportCategoryService(uowMock.Object);

        var all = (await service.GetAllAsync()).ToList();
        all.Should().HaveCount(2);

        var created = await service.CreateAsync(new CreateSportCategoryDto
        {
            Name = "Tennis",
            Color = "#FF0",
            Icon = "T",
            Status = true
        });
        created.Id.Should().Be(10);
        created.Name.Should().Be("Tennis");
        addedEntity.Should().NotBeNull();

        var dto = await service.GetByIdAsync(7);
        dto.Should().NotBeNull();
        dto!.Id.Should().Be(7);
        dto.Name.Should().Be("Pickleball");

        (await service.GetByIdAsync(99)).Should().BeNull();
        (await service.UpdateAsync(99, new CreateSportCategoryDto { Name = "Missing" })).Should().BeFalse();
        (await service.DeleteAsync(99)).Should().BeFalse();

        (await service.UpdateAsync(7, new CreateSportCategoryDto { Name = "Updated", Color = "#111", Icon = "U", Status = false })).Should().BeTrue();
        cat7.Name.Should().Be("Updated");
        keyedRepoMock.Verify(r => r.Update(cat7), Times.Once);

        (await service.DeleteAsync(7)).Should().BeTrue();
        keyedRepoMock.Verify(r => r.Remove(cat7), Times.Once);
        keyedRepoMock.Verify(r => r.GetByIdAsync(7), Times.Exactly(3));

        // When SaveChanges saves 0 rows -> false
        uowMock.Setup(u => u.CompleteAsync()).ReturnsAsync(0);
        (await service.UpdateAsync(7, new CreateSportCategoryDto { Name = "NoChange" })).Should().BeFalse();
        (await service.DeleteAsync(7)).Should().BeFalse();
    }

    [Fact]
    public void UnitOfWork_And_DIContainer_KeepKeylessReposSeparateFromGuidKeyedRepos()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        using var uow = new UnitOfWork(db);

        var guidRepo = uow.Repository<Booking>();
        var keyedGuidRepo = uow.KeyedRepository<Booking, Guid>();
        var intKeyedRepo = uow.KeyedRepository<SportCategory, int>();
        var readRepo = uow.ReadRepository<FavoriteVenue>();
        var writeRepo = uow.WriteRepository<FavoriteVenue>();

        guidRepo.Should().BeAssignableTo<IKeyedRepository<Booking, Guid>>();
        keyedGuidRepo.Should().BeSameAs(guidRepo);
        intKeyedRepo.Should().BeAssignableTo<IReadRepository<SportCategory>>();
        intKeyedRepo.Should().BeAssignableTo<IWriteRepository<SportCategory>>();
        readRepo.Should().BeOfType<ReadOnlyRepository<FavoriteVenue>>();
        writeRepo.Should().BeOfType<ReadWriteRepository<FavoriteVenue>>();
        readRepo.Should().NotBeAssignableTo<IWriteRepository<FavoriteVenue>>();
        readRepo.Should().NotBeAssignableTo<IGenericRepository<FavoriteVenue>>();

        // Verify DI open-generic and T4 service resolution with validateScopes: true
        var services = new ServiceCollection();
        services.AddDbContext<MyDbContext>(opt => opt.UseInMemoryDatabase(Guid.NewGuid().ToString("N")));
        services.AddScoped(typeof(IReadRepository<>), typeof(ReadOnlyRepository<>));
        services.AddScoped(typeof(IWriteRepository<>), typeof(ReadWriteRepository<>));
        services.AddScoped(typeof(IKeyedRepository<,>), typeof(GenericRepository<,>));
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IFavoriteVenueRepository, FavoriteVenueRepository>();
        services.AddScoped(_ => Mock.Of<INotificationPublisher>());
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IFavoriteVenueService, FavoriteVenueService>();
        services.AddScoped<ISportCategoryService, SportCategoryService>();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IReadRepository<FavoriteVenue>>().Should().NotBeAssignableTo<IGenericRepository<FavoriteVenue>>();
        scope.ServiceProvider.GetRequiredService<IWriteRepository<FavoriteVenue>>().Should().BeOfType<ReadWriteRepository<FavoriteVenue>>();
        scope.ServiceProvider.GetRequiredService<IKeyedRepository<SportCategory, int>>().Should().BeOfType<GenericRepository<SportCategory, int>>();
        scope.ServiceProvider.GetRequiredService<IGenericRepository<Booking>>().Should().BeOfType<GenericRepository<Booking>>();
        scope.ServiceProvider.GetRequiredService<INotificationService>().Should().BeOfType<NotificationService>();
        scope.ServiceProvider.GetRequiredService<IFavoriteVenueService>().Should().BeOfType<FavoriteVenueService>();
        scope.ServiceProvider.GetRequiredService<ISportCategoryService>().Should().BeOfType<SportCategoryService>();
    }
}
