using MediatR;
using Users.API.DTOs;
using Shared.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Users.API.Application.Queries;

public record GetUsersQuery : IRequest<IEnumerable<UserDto>>;

public class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, IEnumerable<UserDto>>
{
    private readonly UsersDbContext _context;

    public GetUsersQueryHandler(UsersDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<UserDto>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        var users = await _context.Users
            .AsNoTracking()
            .Select(u => new UserDto(u.Id, u.Name, u.Email, u.Role))
            .ToListAsync(cancellationToken);

        return users;
    }
}

public record GetUserByIdQuery(Guid Id) : IRequest<UserDto?>;

public class GetUserByIdQueryHandler : IRequestHandler<GetUserByIdQuery, UserDto?>
{
    private readonly UsersDbContext _context;

    public GetUserByIdQueryHandler(UsersDbContext context)
    {
        _context = context;
    }

    public async Task<UserDto?> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FindAsync(new object[] { request.Id }, cancellationToken);

        if (user == null)
            return null;

        return new UserDto(user.Id, user.Name, user.Email, user.Role);
    }
}