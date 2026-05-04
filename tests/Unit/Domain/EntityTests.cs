using FluentAssertions;
using Shared.Domain.Entities;
using Xunit;

namespace Evently.UnitTests.Domain;

public class EntityTests
{
    [Fact]
    public void Entity_WithSameId_ShouldBeEqual()
    {
        var id = Guid.NewGuid();
        var entity1 = new TestEntity { Id = id };
        var entity2 = new TestEntity { Id = id };

        entity1.Should().Be(entity2);
    }

    [Fact]
    public void Entity_WithDifferentId_ShouldNotBeEqual()
    {
        var entity1 = new TestEntity { Id = Guid.NewGuid() };
        var entity2 = new TestEntity { Id = Guid.NewGuid() };

        entity1.Should().NotBe(entity2);
    }

    [Fact]
    public void EntityAudit_ShouldHaveCreatedAt()
    {
        var entity = new TestEntityAudit();
        entity.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    private class TestEntity : Entity
    {
    }

    private class TestEntityAudit : EntityAudit
    {
    }
}