using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RainShineStore.EventBus.Extensions;
using OrderQueryResult = RainShineStore.Ordering.Api.Application.Queries.Order;
using RainShineStore.Ordering.Api.Application.Commands;
using RainShineStore.Ordering.Api.Application.Models;
using RainShineStore.Ordering.Api.Application.Queries;
using RainShineStore.Ordering.Domain.AggregatesModel.OrderAggregate;

namespace RainShineStore.Ordering.Api.Apis
{
    public static class OrdersApi
    {
        public static RouteGroupBuilder MapOrdersApiV1(this IEndpointRouteBuilder app)
        {
            var api = app.MapGroup("api/orders").HasApiVersion(1.0);

            api.MapPut("/cancel", CancelOrderAsync);
            api.MapPut("/ship", ShipOrderAsync);
            api.MapGet("{orderId:int}", GetOrderAsync);
            api.MapGet("/", GetOrdersByUserAsync);
            api.MapGet("/user/{userId}", GetOrdersByUserIdAsync); // NEW: Get orders by userId
            api.MapGet("/cardtypes", GetCardTypesAsync);
            api.MapPost("/draft", CreateOrderDraftAsync);
            api.MapPost("/", CreateOrderAsync);

            // Admin endpoints
            api.MapGet("/admin/all", GetAllOrdersForAdminAsync);
            api.MapGet("/admin/stats", GetOrderStatsForAdminAsync);
            api.MapGet("/admin/recent", GetRecentOrdersForAdminAsync);
            api.MapPut("/admin/set-status", AdminSetOrderStatusAsync);

            return api;
        }

        public static async Task<Results<Ok, BadRequest<string>, ProblemHttpResult>> CancelOrderAsync(
            [FromHeader(Name = "x-requestid")] Guid requestId,
            CancelOrderCommand command,
            [AsParameters] OrderServices services)
        {
            if (requestId == Guid.Empty)
            {
                return TypedResults.BadRequest("Empty GUID is not valid for request ID");
            }

            var requestCancelOrder = new IdentifiedCommand<CancelOrderCommand, bool>(command, requestId);

            services.Logger.LogInformation(
                "Sending command: {CommandName} - {IdProperty}: {CommandId} ({@Command})",
                requestCancelOrder.GetGenericTypeName(),
                nameof(requestCancelOrder.Command.OrderNumber),
                requestCancelOrder.Command.OrderNumber,
                requestCancelOrder);

            var commandResult = await services.Mediator.Send(requestCancelOrder);

            if (!commandResult)
            {
                return TypedResults.Problem(detail: "Cancel order failed to process.", statusCode: 500);
            }

            return TypedResults.Ok();
        }

        public static async Task<Results<Ok, BadRequest<string>, ProblemHttpResult>> ShipOrderAsync(
            [FromHeader(Name = "x-requestid")] Guid requestId,
            ShipOrderCommand command,
            [AsParameters] OrderServices services)
        {
            if (requestId == Guid.Empty)
            {
                return TypedResults.BadRequest("Empty GUID is not valid for request ID");
            }

            var requestShipOrder = new IdentifiedCommand<ShipOrderCommand, bool>(command, requestId);

            services.Logger.LogInformation(
                "Sending command: {CommandName} - {IdProperty}: {CommandId} ({@Command})",
                requestShipOrder.GetGenericTypeName(),
                nameof(requestShipOrder.Command.OrderNumber),
                requestShipOrder.Command.OrderNumber,
                requestShipOrder);

            var commandResult = await services.Mediator.Send(requestShipOrder);

            if (!commandResult)
            {
                return TypedResults.Problem(detail: "Ship order failed to process.", statusCode: 500);
            }

            return TypedResults.Ok();
        }

        public static async Task<Results<Ok<OrderQueryResult>, NotFound>> GetOrderAsync(int orderId, [AsParameters] OrderServices services)
        {
            try
            {
                var order = await services.Queries.GetOrderAsync(orderId);
                return TypedResults.Ok(order);
            }
            catch
            {
                return TypedResults.NotFound();
            }
        }

        public static async Task<Ok<IEnumerable<OrderSummary>>> GetOrdersByUserAsync([AsParameters] OrderServices services)
        {
            var userId = services.IdentityService.GetUserIdentity();
            var orders = await services.Queries.GetOrdersFromUserAsync(userId);
            return TypedResults.Ok(orders);
        }

        public static async Task<Ok<IEnumerable<CardType>>> GetCardTypesAsync(IOrderQueries orderQueries)
        {
            var cardTypes = await orderQueries.GetCardTypesAsync();
            return TypedResults.Ok(cardTypes);
        }

        public static async Task<OrderDraftDTO> CreateOrderDraftAsync(CreateOrderDraftCommand command, [AsParameters] OrderServices services)
        {
            services.Logger.LogInformation(
                "Sending command: {CommandName} - {IdProperty}: {CommandId} ({@Command})",
                command.GetGenericTypeName(),
                nameof(command.BuyerId),
                command.BuyerId,
                command);

            return await services.Mediator.Send(command);
        }

        public static async Task<Results<Ok<int>, BadRequest<string>>> CreateOrderAsync(
            [FromHeader(Name = "x-requestid")] Guid requestId,
            [FromHeader(Name = "x-recaptcha-token")] string? recaptchaToken,
            CreateOrderRequest request,
            [AsParameters] OrderServices services)
        {
            // Verify reCAPTCHA v3 token before processing
            if (!await services.Recaptcha.VerifyAsync(recaptchaToken ?? "", "checkout"))
            {
                services.Logger.LogWarning("Order rejected: reCAPTCHA verification failed for user {UserId}", request.UserId);
                return TypedResults.BadRequest("Bot verification failed. Please refresh the page and try again.");
            }

            //mask the credit card number

            services.Logger.LogInformation(
                "Sending command: {CommandName} - {IdProperty}: {CommandId}",
                request.GetGenericTypeName(),
                nameof(request.UserId),
                request.UserId); //don't log the request as it has CC number

            if (requestId == Guid.Empty)
            {
                services.Logger.LogWarning("Invalid IntegrationEvent - RequestId is missing - {@IntegrationEvent}", request);
                return TypedResults.BadRequest("RequestId is missing.");
            }

            using (services.Logger.BeginScope(new List<KeyValuePair<string, object>> { new("IdentifiedCommandId", requestId) }))
            {
                // Log order items to debug pricing issue
                services.Logger.LogInformation("Order items received: {ItemCount} items", request.Items.Count);
                foreach (var item in request.Items)
                {
                    services.Logger.LogInformation("Item: ProductId={ProductId}, ProductName={ProductName}, UnitPrice={UnitPrice}, Quantity={Quantity}, PictureUrl={PictureUrl}",
                        item.ProductId, item.ProductName, item.UnitPrice, item.Quantity, item.PictureUrl);
                }

                var maskedCCNumber = request.CardNumber.Substring(request.CardNumber.Length - 4).PadLeft(request.CardNumber.Length, 'X');
                var createOrderCommand = new CreateOrderCommand(request.Items, request.UserId, request.UserName, request.City, request.Street,
                    request.State, request.Country, request.ZipCode,
                    maskedCCNumber, request.CardHolderName, request.CardExpiration,
                    request.CardSecurityNumber, request.CardTypeId);

                var requestCreateOrder = new IdentifiedCommand<CreateOrderCommand, int>(createOrderCommand, requestId);

                services.Logger.LogInformation(
                    "Sending command: {CommandName} - {IdProperty}: {CommandId} ({@Command})",
                    requestCreateOrder.GetGenericTypeName(),
                    nameof(requestCreateOrder.Id),
                    requestCreateOrder.Id,
                    requestCreateOrder);

                var result = await services.Mediator.Send(requestCreateOrder);

                if (result > 0)
                {
                    services.Logger.LogInformation("CreateOrderCommand succeeded - RequestId: {RequestId}, OrderId: {OrderId}", requestId, result);
                    return TypedResults.Ok(result);
                }
                else
                {
                    services.Logger.LogError("CreateOrderCommand failed - RequestId: {RequestId}", requestId);
                    return TypedResults.BadRequest("Failed to create order. Please try again.");
                }
            }
        }

        // Admin endpoint handlers
        public static async Task<Ok<IEnumerable<OrderSummary>>> GetAllOrdersForAdminAsync(
            [FromServices] IOrderQueries orderQueries,
            int pageIndex = 0,
            int pageSize = 10,
            string? status = null)
        {
            var orders = await orderQueries.GetAllOrdersAsync(pageIndex, pageSize, status);
            return TypedResults.Ok(orders);
        }

        public static async Task<Ok<OrderStats>> GetOrderStatsForAdminAsync(IOrderQueries orderQueries)
        {
            var stats = await orderQueries.GetOrderStatsAsync();
            return TypedResults.Ok(stats);
        }

        public static async Task<Ok<IEnumerable<OrderSummary>>> GetRecentOrdersForAdminAsync(
            [FromServices] IOrderQueries orderQueries,
            int count = 10)
        {
            var orders = await orderQueries.GetRecentOrdersAsync(count);
            return TypedResults.Ok(orders);
        }

        // NEW: Get orders by userId (no authentication required)
        public static async Task<Ok<IEnumerable<OrderSummary>>> GetOrdersByUserIdAsync(
            string userId,
            IOrderQueries orderQueries)
        {
            var orders = await orderQueries.GetOrdersFromUserAsync(userId);
            return TypedResults.Ok(orders);
        }

        // Admin: directly set order status (bypasses event bus, no delay)
        public static async Task<Results<Ok, BadRequest<string>, NotFound>> AdminSetOrderStatusAsync(
            AdminSetStatusRequest request,
            IOrderRepository orderRepository,
            RainShineStore.Ordering.Infrastructure.OrderingContext orderingContext,
            ILogger<IOrderRepository> logger)
        {
            var order = await orderRepository.GetAsync(request.OrderNumber);
            if (order == null) return TypedResults.NotFound();

            try
            {
                if (!Enum.TryParse<RainShineStore.Ordering.Domain.AggregatesModel.OrderAggregate.OrderStatus>(
                    request.TargetStatus, out var targetStatus))
                {
                    return TypedResults.BadRequest($"Unknown status: {request.TargetStatus}");
                }
                order.AdminSetStatus(targetStatus);
            }
            catch (Exception ex)
            {
                return TypedResults.BadRequest(ex.Message);
            }

            var strategy = orderingContext.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                await orderRepository.UnitOfWork.SaveEntitiesAsync();
            });

            logger.LogInformation("Admin set order {OrderNumber} status to {Status}", request.OrderNumber, request.TargetStatus);
            return TypedResults.Ok();
        }
    }

    public record CreateOrderRequest(
        string UserId,
        string UserName,
        string City,
        string Street,
        string State,
        string Country,
        string ZipCode,
        string CardNumber,
        string CardHolderName,
        DateTime CardExpiration,
        string CardSecurityNumber,
        int CardTypeId,
        string Buyer,
        List<BasketItem> Items);

    public record AdminSetStatusRequest(int OrderNumber, string TargetStatus);
}
