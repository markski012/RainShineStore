using RainShineStoreMobile.Services.Auth;
#if !WINDOWS
using Grpc.Core;
using Grpc.Net.Client;
using RainShineStore.Basket.Api.Grpc;
using RainShineStoreMobile.Configuration;
#endif

namespace RainShineStoreMobile.Services.Basket;

public sealed record BasketItemDto(int ProductId, string ProductName, int Quantity, double UnitPrice, string? PictureUrl);

public interface IBasketApiClient
{
    Task<IReadOnlyList<BasketItemDto>> GetBasketAsync(CancellationToken ct = default);
    Task<IReadOnlyList<BasketItemDto>> UpdateBasketAsync(IEnumerable<BasketItemDto> items, CancellationToken ct = default);
    Task DeleteBasketAsync(CancellationToken ct = default);
}

#if !WINDOWS
/// <summary>
/// Basket.Api only exposes gRPC (see Basket.Api/Program.cs - MapGrpcService&lt;BasketServices&gt;,
/// no REST endpoints, so it isn't proxied by GatewayService.Api's YARP routes).
/// Talks to it directly using the same basket.proto contract as
/// RainShineStore.Web (see Protos/basket.proto), attaching the bearer token as
/// gRPC call credentials since Basket.Api's JWT auth also protects gRPC calls.
///
/// Only compiled for the mobile heads (Android/iOS/MacCatalyst). The Windows
/// (WinUI) head excludes basket.proto codegen due to a Grpc.Tools intermediate-path
/// conflict (see RainShineStoreMobile.csproj) and instead uses
/// <see cref="WindowsUnsupportedBasketApiClient"/> below.
/// </summary>
public sealed class BasketApiClient : IBasketApiClient, IDisposable
{
    private readonly GrpcChannel _channel;
    private readonly RainShineStore.Basket.Api.Grpc.Basket.BasketClient _client;
    private readonly IAuthService _authService;

    public BasketApiClient(IAuthService authService)
    {
        _authService = authService;

        var credentials = CallCredentials.FromInterceptor(async (_, metadata) =>
        {
            var token = await _authService.GetAccessTokenAsync();
            if (!string.IsNullOrEmpty(token))
            {
                metadata.Add("Authorization", $"Bearer {token}");
            }
        });

        _channel = GrpcChannel.ForAddress(AppSettings.BasketGrpcBaseUrl, new GrpcChannelOptions
        {
            Credentials = AppSettings.BasketGrpcBaseUrl.StartsWith("https", StringComparison.OrdinalIgnoreCase)
                ? ChannelCredentials.Create(new SslCredentials(), credentials)
                : ChannelCredentials.Create(ChannelCredentials.Insecure, credentials),
        });

        _client = new RainShineStore.Basket.Api.Grpc.Basket.BasketClient(_channel);
    }

    public async Task<IReadOnlyList<BasketItemDto>> GetBasketAsync(CancellationToken ct = default)
    {
        var response = await _client.GetBasketAsync(new GetBasketRequest(), cancellationToken: ct);
        return Map(response);
    }

    public async Task<IReadOnlyList<BasketItemDto>> UpdateBasketAsync(IEnumerable<BasketItemDto> items, CancellationToken ct = default)
    {
        var request = new UpdateBasketRequest();
        request.Items.AddRange(items.Select(ToProto));

        var response = await _client.UpdateBasketAsync(request, cancellationToken: ct);
        return Map(response);
    }

    public async Task DeleteBasketAsync(CancellationToken ct = default)
    {
        await _client.DeleteBasketAsync(new DeleteBasketRequest(), cancellationToken: ct);
    }

    private static IReadOnlyList<BasketItemDto> Map(CustomerBasketResponse response) =>
        response.Items
            .Select(i => new BasketItemDto(i.ProductId, i.ProductName, i.Quantity, i.UnitPrice, i.PictureUrl))
            .ToList();

    private static BasketItem ToProto(BasketItemDto dto) => new()
    {
        ProductId = dto.ProductId,
        ProductName = dto.ProductName,
        Quantity = dto.Quantity,
        UnitPrice = dto.UnitPrice,
        PictureUrl = dto.PictureUrl ?? string.Empty,
    };

    public void Dispose() => _channel.Dispose();
}
#else
/// <summary>
/// Windows (WinUI) fallback: basket.proto codegen is excluded for this TFM (see
/// RainShineStoreMobile.csproj), so the Basket tab degrades gracefully instead of
/// crashing. Android/iOS/MacCatalyst use the real gRPC-backed <see cref="BasketApiClient"/>.
/// </summary>
public sealed class BasketApiClient : IBasketApiClient
{
    public Task<IReadOnlyList<BasketItemDto>> GetBasketAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<BasketItemDto>>(Array.Empty<BasketItemDto>());

    public Task<IReadOnlyList<BasketItemDto>> UpdateBasketAsync(IEnumerable<BasketItemDto> items, CancellationToken ct = default) =>
        throw new NotSupportedException("Basket is not available on Windows in this build - it requires the mobile (Android/iOS/MacCatalyst) heads.");

    public Task DeleteBasketAsync(CancellationToken ct = default) => Task.CompletedTask;
}
#endif
