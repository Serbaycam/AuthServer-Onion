using System.Data.Common;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AuthServer.Identity.Application.Dtos;
using AuthServer.Identity.Application.Wrappers;
using AuthServer.Identity.Domain.Entities;
using AuthServer.Identity.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AuthServer.Identity.Tests;

public sealed partial class IdentitySecurityTests
{
    [Fact]
    public async Task HealthLiveAndReadyRespondAnonymouslyWithoutLeakingInternals()
    {
        using var live = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        var liveBody = await live.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Healthy", liveBody.GetProperty("status").GetString());

        using var ready = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
        var readyBody = await ready.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Healthy", readyBody.GetProperty("status").GetString());
        Assert.DoesNotContain("Host=", await ready.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UsersPagedSupportsServerPaginationStatusFilterSearchAndPageSizeCap()
    {
        Authorize(await Login());
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>();
            Assert.True((await roles.CreateAsync(new AppRole { Name = "Analyst" })).Succeeded);

            for (var i = 1; i <= 24; i++)
            {
                var account = new AppUser
                {
                    UserName = $"paged-{i:D2}@example.test",
                    Email = $"paged-{i:D2}@example.test",
                    FirstName = $"User{i:D2}",
                    LastName = i % 2 == 0 ? "Even" : "Odd",
                    IsActive = i <= 18
                };
                Assert.True((await users.CreateAsync(account, Password)).Succeeded);
                Assert.True((await users.AddToRoleAsync(account, i == 5 ? "Analyst" : "Basic")).Succeeded);
            }
        }

        // Total = 1 admin + 24 created = 25 users; 19 active, 6 passive.
        var page1 = (await client.GetFromJsonAsync<ServiceResponse<PagedResponse<UserWithRolesDto>>>("/api/usermanagement/users?page=1&pageSize=10"))!.Data;
        Assert.Equal(25, page1.TotalCount);
        Assert.Equal(3, page1.TotalPages);
        Assert.Equal(10, page1.Items.Count);
        Assert.False(page1.HasPreviousPage);
        Assert.True(page1.HasNextPage);

        var page3 = (await client.GetFromJsonAsync<ServiceResponse<PagedResponse<UserWithRolesDto>>>("/api/usermanagement/users?page=3&pageSize=10"))!.Data;
        Assert.Equal(5, page3.Items.Count);
        Assert.True(page3.HasPreviousPage);
        Assert.False(page3.HasNextPage);

        var passive = (await client.GetFromJsonAsync<ServiceResponse<PagedResponse<UserWithRolesDto>>>("/api/usermanagement/users?status=passive&pageSize=20"))!.Data;
        Assert.Equal(6, passive.TotalCount);
        Assert.All(passive.Items, item => Assert.False(item.IsActive));

        var byRole = (await client.GetFromJsonAsync<ServiceResponse<PagedResponse<UserWithRolesDto>>>("/api/usermanagement/users?search=analyst"))!.Data;
        var analyst = Assert.Single(byRole.Items);
        Assert.Equal("paged-05@example.test", analyst.Email);
        Assert.Contains("Analyst", analyst.Roles);

        var capped = (await client.GetFromJsonAsync<ServiceResponse<PagedResponse<UserWithRolesDto>>>("/api/usermanagement/users?page=0&pageSize=500"))!.Data;
        Assert.Equal(1, capped.Page);
        Assert.Equal(100, capped.PageSize);
    }

    [Fact]
    public async Task UsersListAvoidsNPlusOneQueriesWhenManyUsersExist()
    {
        var token = await Login();
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            for (var i = 1; i <= 15; i++)
            {
                var account = new AppUser
                {
                    UserName = $"batch-{i:D2}@example.test",
                    Email = $"batch-{i:D2}@example.test",
                    FirstName = "Batch",
                    LastName = $"User{i:D2}",
                    IsActive = true
                };
                Assert.True((await users.CreateAsync(account, Password)).Succeeded);
                Assert.True((await users.AddToRoleAsync(account, "Basic")).Succeeded);
            }
        }

        var counter = new SqlQueryCounterInterceptor();
        await using var measuredFactory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.AddDbContext<AppDbContext>(options => options.AddInterceptors(counter))));
        using var measuredClient = measuredFactory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        measuredClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);

        var response = await measuredClient.GetFromJsonAsync<ServiceResponse<List<UserWithRolesDto>>>("/api/usermanagement/all-users");
        Assert.NotNull(response);
        Assert.Equal(16, response.Data.Count);
        Assert.All(response.Data, user => Assert.NotEmpty(user.Roles));
        // Previously 1 + 16 = 17+ queries for users alone; batched join keeps total SQL count strictly constant.
        Assert.True(counter.QueryCount <= 6, $"Expected constant batched query count (<=6), observed {counter.QueryCount}.");
    }

    [Fact]
    public async Task ActiveSessionsPagedSupportsPaginationAndSearch()
    {
        var first = await Login();
        var second = await Login();
        var third = await Login();
        Authorize(third);

        var page1 = (await client.GetFromJsonAsync<ServiceResponse<PagedResponse<ActiveSessionDto>>>("/api/sessionmanagement/sessions?page=1&pageSize=2"))!.Data;
        Assert.Equal(3, page1.TotalCount);
        Assert.Equal(2, page1.Items.Count);
        Assert.True(page1.HasNextPage);

        var page2 = (await client.GetFromJsonAsync<ServiceResponse<PagedResponse<ActiveSessionDto>>>("/api/sessionmanagement/sessions?page=2&pageSize=2"))!.Data;
        Assert.Single(page2.Items);
        Assert.True(page2.HasPreviousPage);
        Assert.False(page2.HasNextPage);

        var allTokens = page1.Items.Concat(page2.Items).ToList();
        Assert.Contains(allTokens, s => s.TokenId == SessionId(third) && s.IsCurrentSession);
        Assert.Contains(allTokens, s => s.TokenId == SessionId(first) && !s.IsCurrentSession);
        Assert.Contains(allTokens, s => s.TokenId == SessionId(second) && !s.IsCurrentSession);

        var filtered = (await client.GetFromJsonAsync<ServiceResponse<PagedResponse<ActiveSessionDto>>>("/api/sessionmanagement/sessions?search=no-such-user"))!.Data;
        Assert.Equal(0, filtered.TotalCount);
        Assert.Empty(filtered.Items);
    }

    [Fact]
    public async Task AuditLogsEndpointPaginatesFiltersAndResolvesActorEmails()
    {
        Authorize(await Login());
        (await client.PostAsJsonAsync("/api/rolemanagement/role", new { roleName = "AuditFilterRole" })).EnsureSuccessStatusCode();

        var filtered = (await client.GetFromJsonAsync<ServiceResponse<PagedResponse<AuditLogEntryDto>>>("/api/audit/logs?page=1&pageSize=10&action=CreateRoleCommand"))!.Data;
        var entry = Assert.Single(filtered.Items);
        Assert.Equal("CreateRoleCommand", entry.Action);
        Assert.Equal("admin@example.test", entry.UserEmail);
        Assert.Equal("AppRole", entry.EntityName);

        var searched = (await client.GetFromJsonAsync<ServiceResponse<PagedResponse<AuditLogEntryDto>>>("/api/audit/logs?search=admin@example.test"))!.Data;
        Assert.True(searched.TotalCount >= 2);
    }

    [Fact]
    public async Task NewManagementEndpointsRequireSuperAdminRole()
    {
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var basic = new AppUser { UserName = "basic-paged@example.test", Email = "basic-paged@example.test", FirstName = "Basic", LastName = "Paged", IsActive = true };
            Assert.True((await users.CreateAsync(basic, Password)).Succeeded);
            Assert.True((await users.AddToRoleAsync(basic, "Basic")).Succeeded);
        }
        using var login = await client.PostAsJsonAsync("/api/auth/login", new { email = "basic-paged@example.test", password = Password });
        login.EnsureSuccessStatusCode();
        var basicToken = (await login.Content.ReadFromJsonAsync<ServiceResponse<TokenDto>>())!.Data;

        var paths = new[] { "/api/usermanagement/users", "/api/sessionmanagement/sessions", "/api/audit/logs" };
        foreach (var path in paths)
        {
            client.DefaultRequestHeaders.Authorization = null;
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", basicToken.AccessToken);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(path)).StatusCode);
        }
    }

    [Fact]
    public async Task EmptyGuidCommandsAreRejectedByValidation()
    {
        Authorize(await Login());
        var empty = Guid.Empty;
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync("/api/usermanagement/update-user", new { userId = empty, firstName = "A", lastName = "B", email = "a@example.test" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/usermanagement/change-password", new { userId = empty, newPassword = Password })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/usermanagement/assign-roles", new { userId = empty, roles = new[] { "Basic" } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/usermanagement/update-status", new { userId = empty, isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/usermanagement/revoke-all", new { userId = empty })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/sessionmanagement/kill-session", new { tokenId = empty })).StatusCode);
    }

    [Fact]
    public async Task AssignRolesDeduplicatesAndTrimsAndDeleteRoleBlocksInUseRoles()
    {
        Authorize(await Login());
        (await client.PostAsJsonAsync("/api/rolemanagement/role", new { roleName = "  InUseRole  " })).EnsureSuccessStatusCode();
        var roles = (await client.GetFromJsonAsync<ServiceResponse<List<RoleDto>>>("/api/rolemanagement/roles"))!.Data;
        var inUseRole = Assert.Single(roles, r => r.Name == "InUseRole");

        using var created = await client.PostAsJsonAsync("/api/usermanagement/create-user", new
        {
            email = "role-guard@example.test", firstName = "Guard", lastName = "User", password = Password, roles = new[] { "Basic" }
        });
        created.EnsureSuccessStatusCode();
        var targetId = (await created.Content.ReadFromJsonAsync<ServiceResponse<Guid>>())!.Data;

        // Duplicate/mixed-case/whitespace role input must succeed cleanly.
        using var assign = await client.PostAsJsonAsync("/api/usermanagement/assign-roles", new
        {
            userId = targetId, roles = new[] { " InUseRole ", "inuserole", "", "Basic" }
        });
        assign.EnsureSuccessStatusCode();

        // Deleting a role while assigned to a user must be rejected.
        using var blockedDelete = await client.DeleteAsync($"/api/rolemanagement/role/{inUseRole.Id}");
        Assert.Equal(HttpStatusCode.BadRequest, blockedDelete.StatusCode);

        // Once unassigned, deletion succeeds.
        (await client.PostAsJsonAsync("/api/usermanagement/assign-roles", new { userId = targetId, roles = new[] { "Basic" } })).EnsureSuccessStatusCode();
        (await client.DeleteAsync($"/api/rolemanagement/role/{inUseRole.Id}")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task ReplayWritesSecurityAuditEventWithoutLeakingToken()
    {
        var first = await Login();
        _ = await Rotate(first);
        using var replay = await client.PostAsJsonAsync("/api/auth/refresh-token", new { refreshToken = first.RefreshToken });
        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var audit = await db.AuditLogs.SingleAsync(log => log.Action == "RefreshTokenReplayDetected");
        Assert.Equal(adminId.ToString(), audit.UserId);
        Assert.DoesNotContain(first.RefreshToken, audit.Details);
    }

    [Fact]
    public async Task RateLimitRejectionReturnsRetryAfterHeaderAndJsonBody()
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, 31).Select(_ =>
            client.PostAsJsonAsync("/api/auth/login", new { email = "missing@example.test", password = "wrong-password-123" })));
        try
        {
            var throttled = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.TooManyRequests);
            Assert.True(throttled.Headers.Contains("Retry-After"));
            var payload = await throttled.Content.ReadFromJsonAsync<ServiceResponse<string>>();
            Assert.NotNull(payload);
            Assert.False(payload.Succeeded);
            Assert.False(string.IsNullOrWhiteSpace(payload.Message));
        }
        finally
        {
            foreach (var r in responses) r.Dispose();
        }
    }

    private sealed class SqlQueryCounterInterceptor : DbCommandInterceptor
    {
        private int queryCount;
        public int QueryCount => Volatile.Read(ref queryCount);

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref queryCount);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref queryCount);
            return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
