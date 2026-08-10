using Microsoft.AspNetCore.Http.HttpResults;
using RainShineStore.Ordering.Api.Application.Queries;
using RainShineStore.Ordering.Api.Infrastructure.Services;
using Stripe;

namespace RainShineStore.Ordering.Api.Apis
{
    public static class PaymentApi
    {
        public static RouteGroupBuilder MapPaymentApiV1(this IEndpointRouteBuilder app)
        {
            var api = app.MapGroup("api/payment").HasApiVersion(1.0);

            api.MapPost("/create-intent", CreatePaymentIntentAsync).RequireAuthorization();
            api.MapPost("/webhook", HandleWebhookAsync).AllowAnonymous();
            api.MapGet("/config", GetPaymentConfigAsync).AllowAnonymous();

            return api;
        }

        public static async Task<Results<Ok<PaymentIntentResponse>, BadRequest<string>, NotFound, ForbidHttpResult, ProblemHttpResult>> CreatePaymentIntentAsync(
            CreatePaymentIntentRequest request,
            IOrderQueries orderQueries,
            IIdentityService identityService,
            IStripePaymentService stripe,
            IConfiguration configuration,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken)
        {
            var logger = loggerFactory.CreateLogger("PaymentApi");
            var userId = identityService.GetUserIdentity();
            if (string.IsNullOrWhiteSpace(userId))
            {
                return TypedResults.Forbid();
            }

            var order = await orderQueries.GetOrderForPaymentAsync(request.OrderId);
            if (order is null)
            {
                return TypedResults.NotFound();
            }
            if (!string.Equals(order.BuyerId, userId, StringComparison.Ordinal))
            {
                logger.LogWarning("User {UserId} attempted to create a PaymentIntent for order {OrderId}", userId, request.OrderId);
                return TypedResults.Forbid();
            }
            if (order.Status is "Paid" or "Shipped" or "Cancelled")
            {
                return TypedResults.BadRequest($"Order status '{order.Status}' cannot accept payment.");
            }

            try
            {
                var paymentIntent = await stripe.CreatePaymentIntentAsync(
                    order.OrderNumber,
                    order.Total,
                    "php",
                    cancellationToken);
                var response = new PaymentIntentResponse(
                    paymentIntent.Id,
                    paymentIntent.ClientSecret,
                    configuration["Stripe:PublishableKey"] ?? throw new InvalidOperationException(
                        "Stripe:PublishableKey is not configured.")
                );

                logger.LogInformation(
                    "Created or reused PaymentIntent {PaymentIntentId} for order {OrderId}",
                    paymentIntent.Id,
                    request.OrderId);

                return TypedResults.Ok(response);
            }
            catch (ArgumentException ex)
            {
                logger.LogWarning(ex, "Rejected PaymentIntent request for order {OrderId}", request.OrderId);
                return TypedResults.BadRequest(ex.Message);
            }
            catch (StripeException ex)
            {
                logger.LogError(ex, "Stripe failed to create a PaymentIntent for order {OrderId}", request.OrderId);
                return TypedResults.Problem(detail: "The payment provider could not create a payment session.", statusCode: 502);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to create a PaymentIntent for order {OrderId}", request.OrderId);
                return TypedResults.Problem(detail: "Failed to create a payment session.", statusCode: 500);
            }
        }

        public static async Task<Results<Ok, BadRequest<string>, ProblemHttpResult>> HandleWebhookAsync(
            HttpContext httpContext,
            IStripePaymentService stripe,
            ILoggerFactory loggerFactory)
        {
            var logger = loggerFactory.CreateLogger("PaymentApi");
            var signature = httpContext.Request.Headers["Stripe-Signature"].ToString();
            if (string.IsNullOrWhiteSpace(signature))
            {
                return TypedResults.BadRequest("Missing Stripe-Signature header.");
            }

            string payload;
            using (var reader = new StreamReader(httpContext.Request.Body))
            {
                payload = await reader.ReadToEndAsync(httpContext.RequestAborted);
            }

            try
            {
                var stripeEvent = stripe.ConstructWebhookEvent(payload, signature);
                if (stripeEvent.Data.Object is PaymentIntent intent)
                {
                    intent.Metadata.TryGetValue("order_id", out var orderId);
                    logger.LogInformation(
                        "Verified Stripe webhook {StripeEventId} of type {StripeEventType} for PaymentIntent {PaymentIntentId}, order {OrderId}",
                        stripeEvent.Id,
                        stripeEvent.Type,
                        intent.Id,
                        orderId);
                }
                else
                {
                    logger.LogInformation(
                        "Verified Stripe webhook {StripeEventId} of type {StripeEventType}",
                        stripeEvent.Id,
                        stripeEvent.Type);
                }

                return TypedResults.Ok();
            }
            catch (StripeException ex)
            {
                logger.LogWarning(ex, "Rejected Stripe webhook with an invalid signature or payload");
                return TypedResults.BadRequest("Invalid Stripe webhook signature.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to process a verified Stripe webhook");
                return TypedResults.Problem(detail: "Webhook processing failed.", statusCode: 500);
            }
        }

        public static async Task<Ok<PaymentConfig>> GetPaymentConfigAsync(
            IConfiguration configuration)
        {
            var config = new PaymentConfig(
                configuration["Stripe:PublishableKey"] ?? "",
                "php",
                "PH"
            );

            return TypedResults.Ok(config);
        }
    }

    public record CreatePaymentIntentRequest(int OrderId);
    public record PaymentIntentResponse(string PaymentIntentId, string ClientSecret, string PublishableKey);
    public record PaymentConfig(string PublishableKey, string Currency, string Country);
}
