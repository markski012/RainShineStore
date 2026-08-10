using MediatR;
using RainShineStore.Ordering.Api.Application.Queries;
using RainShineStore.Ordering.Api.Infrastructure.Services;
using Stripe;

namespace RainShineStore.Ordering.Api.Apis
{
    public class OrderServices(
    IMediator mediator,
    IOrderQueries queries,
    IIdentityService identityService,
    ILogger<OrderServices> logger,
    RecaptchaService recaptcha)
    {
        public IMediator Mediator { get; set; } = mediator;
        public ILogger<OrderServices> Logger { get; } = logger;
        public IOrderQueries Queries { get; } = queries;
        public IIdentityService IdentityService { get; } = identityService;
        public RecaptchaService Recaptcha { get; } = recaptcha;
    }
}
